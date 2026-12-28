using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PaymentService.Configuration;
using PaymentService.Contracts;
using PaymentService.Data;
using PaymentService.Gateways;
using PaymentService.Messaging;
using PaymentService.Models;

namespace PaymentService.Services;

public sealed class PaymentService(
    PaymentDbContext db,
    IBookingClient bookingClient,
    IPaymentGateway paymentGateway,
    IOptions<PaymentOptions> paymentOptions,
    IHostEnvironment environment,
    ILogger<PaymentService> logger) : IPaymentService
{
    private readonly PaymentOptions _options = paymentOptions.Value;

    public async Task<CheckoutResponse> CreateCheckoutAsync(
        Guid userId,
        string authorizationHeader,
        CreateCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        EnsureSandboxIsAvailable();
        if (request.BookingId == Guid.Empty)
        {
            throw new PaymentServiceException(StatusCodes.Status400BadRequest, "A booking ID is required.");
        }

        var booking = await bookingClient.GetBookingAsync(
            authorizationHeader,
            request.BookingId,
            cancellationToken);
        if (booking.CustomerUserId != userId)
        {
            throw new PaymentServiceException(StatusCodes.Status403Forbidden, "You cannot pay for this booking.");
        }

        if (request.Plan is not { } selectedPlan || !Enum.IsDefined(selectedPlan))
        {
            throw new PaymentServiceException(StatusCodes.Status400BadRequest, "The payment plan is invalid.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var purpose = selectedPlan == PaymentPlan.OneStage
            ? PaymentPurpose.FullBooking
            : PaymentPurpose.Advance;

        var alreadySettled = await db.Payments.AnyAsync(
            entry => entry.BookingId == booking.BookingId &&
                     entry.CustomerUserId == userId &&
                     (entry.PaymentPurpose == PaymentPurpose.FullBooking ||
                      entry.PaymentPurpose == PaymentPurpose.Advance) &&
                     (entry.Status == PaymentStatus.Succeeded ||
                      entry.Status == PaymentStatus.PartiallyRefunded ||
                      entry.Status == PaymentStatus.Refunded),
            cancellationToken);
        if (alreadySettled)
        {
            throw new PaymentServiceException(
                StatusCodes.Status409Conflict,
                "This booking charge has already been paid.");
        }

        var (amount, allocations) = CalculateCharge(booking, purpose);
        if (amount <= 0)
        {
            throw new PaymentServiceException(StatusCodes.Status409Conflict, "There is no amount due for this payment.");
        }

        if (purpose == PaymentPurpose.Advance)
        {
            if (amount != booking.TotalDue)
            {
                throw new PaymentServiceException(
                    StatusCodes.Status409Conflict,
                    "The booking's advance price snapshot is inconsistent.");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var paymentId = Guid.NewGuid();
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var payment = new Payment
        {
            PaymentId = paymentId,
            BookingId = booking.BookingId,
            CustomerUserId = userId,
            PaymentPlan = selectedPlan,
            PaymentPurpose = purpose,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            Currency = NormalizeCurrency(booking.Currency),
            Status = PaymentStatus.Pending,
            Provider = paymentGateway.ProviderName,
            ProviderReference = $"sandbox-checkout-{paymentId:N}",
            CheckoutTokenHash = HashToken(token),
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(15),
            Allocations = allocations.Select(allocation => new PaymentAllocation
            {
                AllocationId = Guid.NewGuid(),
                BookingItemId = allocation.BookingItemId,
                AllocationType = allocation.Type,
                Amount = decimal.Round(allocation.Amount, 2, MidpointRounding.AwayFromZero)
            }).ToList()
        };

        if (_options.CollectDepositsAtBooking)
        {
            foreach (var item in booking.Items.Where(item => item.DepositAmount > 0))
            {
                var deposit = await db.SecurityDeposits
                    .SingleOrDefaultAsync(
                        entry => entry.BookingItemId == item.BookingItemId,
                        cancellationToken);
                if (deposit == null)
                {
                    deposit = new SecurityDeposit
                    {
                        DepositId = Guid.NewGuid(),
                        BookingId = booking.BookingId,
                        BookingItemId = item.BookingItemId,
                        AmountRequired = item.DepositAmount,
                        Status = "PendingCollection",
                        CreatedAtUtc = now,
                        UpdatedAtUtc = now
                    };
                    db.SecurityDeposits.Add(deposit);
                }
                else if (deposit.AmountRequired != item.DepositAmount)
                {
                    throw new PaymentServiceException(
                        StatusCodes.Status409Conflict,
                        "The security deposit snapshot no longer matches this booking.");
                }
            }
        }

        var existingPending = await db.Payments
            .Where(entry =>
                entry.BookingId == booking.BookingId &&
                entry.CustomerUserId == userId &&
                (entry.PaymentPurpose == PaymentPurpose.FullBooking ||
                 entry.PaymentPurpose == PaymentPurpose.Advance) &&
                entry.Status == PaymentStatus.Pending)
            .ToListAsync(cancellationToken);
        foreach (var previous in existingPending)
        {
            previous.Status = PaymentStatus.Cancelled;
            previous.UpdatedAtUtc = now;
            previous.CheckoutTokenHash = string.Empty;
        }

        db.Payments.Add(payment);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is Microsoft.Data.SqlClient.SqlException
            {
                Number: 2601 or 2627
            })
        {
            throw new PaymentServiceException(
                StatusCodes.Status409Conflict,
                "A payment for this booking charge is already pending or settled.");
        }
        await transaction.CommitAsync(cancellationToken);

        var checkoutUrl = paymentGateway.CreateCheckoutUrl(
            payment.PaymentId,
            token,
            payment.Amount,
            payment.Currency);
        return new CheckoutResponse(
            payment.PaymentId,
            payment.BookingId,
            payment.Amount,
            payment.Currency,
            payment.Status,
            payment.Provider,
            checkoutUrl,
            payment.ExpiresAtUtc);
    }

    public async Task<IReadOnlyList<PaymentResponse>> GetBookingPaymentsAsync(
        Guid userId,
        string authorizationHeader,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await bookingClient.GetBookingAsync(
            authorizationHeader,
            bookingId,
            cancellationToken);
        if (booking.CustomerUserId != userId)
        {
            throw new PaymentServiceException(StatusCodes.Status403Forbidden, "You cannot view this booking's payments.");
        }

        var payments = await db.Payments
            .AsNoTracking()
            .Include(payment => payment.Allocations)
            .Include(payment => payment.Refunds)
            .Where(payment => payment.BookingId == bookingId && payment.CustomerUserId == userId)
            .OrderByDescending(payment => payment.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return payments.Select(ToResponse).ToList();
    }

    public async Task<BalanceCheckoutResponse> GetBalanceCheckoutAsync(
        Guid userId,
        string authorizationHeader,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await bookingClient.GetBookingAsync(authorizationHeader, bookingId, cancellationToken);
        if (booking.CustomerUserId != userId)
        {
            throw new PaymentServiceException(StatusCodes.Status403Forbidden, "You cannot view this booking's balance.");
        }

        var initialPayment = await db.Payments
            .AsNoTracking()
            .Where(payment =>
                payment.BookingId == bookingId &&
                payment.CustomerUserId == userId &&
                payment.PaymentPurpose == PaymentPurpose.Advance &&
                payment.Status == PaymentStatus.Succeeded)
            .OrderByDescending(payment => payment.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var amountDue = Math.Max(0, booking.RentalSubtotal - booking.Discount - booking.AdvanceAmount);
        if (initialPayment == null || initialPayment.PaymentPlan != PaymentPlan.TwoStage)
        {
            return new BalanceCheckoutResponse(
                bookingId,
                initialPayment?.PaymentPlan,
                0,
                NormalizeCurrency(booking.Currency),
                false,
                "This booking does not have a two-stage payment plan.");
        }

        if (amountDue <= 0)
        {
            return new BalanceCheckoutResponse(
                bookingId,
                PaymentPlan.TwoStage,
                0,
                NormalizeCurrency(booking.Currency),
                false,
                "There is no rental balance due.");
        }

        var balancePaid = await db.Payments.AnyAsync(
            payment =>
                payment.BookingId == bookingId &&
                payment.CustomerUserId == userId &&
                payment.PaymentPurpose == PaymentPurpose.RentalBalance &&
                (payment.Status == PaymentStatus.Succeeded ||
                 payment.Status == PaymentStatus.PartiallyRefunded ||
                 payment.Status == PaymentStatus.Refunded),
            cancellationToken);
        if (balancePaid)
        {
            return new BalanceCheckoutResponse(
                bookingId,
                PaymentPlan.TwoStage,
                0,
                NormalizeCurrency(booking.Currency),
                false,
                "The rental balance has already been paid.");
        }

        var eligibleStatus =
            string.Equals(booking.Status, "ReturnPending", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(booking.Status, "Completed", StringComparison.OrdinalIgnoreCase);
        return new BalanceCheckoutResponse(
            bookingId,
            PaymentPlan.TwoStage,
            amountDue,
            NormalizeCurrency(booking.Currency),
            eligibleStatus,
            eligibleStatus
                ? "The rental balance is ready to pay."
                : "The remaining balance can be paid when the equipment is returned.");
    }

    public async Task<CheckoutResponse> CreateBalanceCheckoutAsync(
        Guid userId,
        string authorizationHeader,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        EnsureSandboxIsAvailable();
        var balance = await GetBalanceCheckoutAsync(
            userId,
            authorizationHeader,
            bookingId,
            cancellationToken);
        if (!balance.CanPay)
        {
            throw new PaymentServiceException(StatusCodes.Status409Conflict, balance.Message);
        }

        var now = DateTimeOffset.UtcNow;
        var paymentId = Guid.NewGuid();
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var payment = new Payment
        {
            PaymentId = paymentId,
            BookingId = bookingId,
            CustomerUserId = userId,
            PaymentPlan = PaymentPlan.TwoStage,
            PaymentPurpose = PaymentPurpose.RentalBalance,
            Amount = balance.AmountDue,
            Currency = balance.Currency,
            Status = PaymentStatus.Pending,
            Provider = paymentGateway.ProviderName,
            ProviderReference = $"sandbox-checkout-{paymentId:N}",
            CheckoutTokenHash = HashToken(token),
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(15),
            Allocations =
            [
                new PaymentAllocation
                {
                    AllocationId = Guid.NewGuid(),
                    AllocationType = PaymentAllocationType.RentalBalance,
                    Amount = balance.AmountDue
                }
            ]
        };

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);
        var balanceAlreadyPaid = await db.Payments.AnyAsync(
            entry =>
                entry.BookingId == bookingId &&
                entry.CustomerUserId == userId &&
                entry.PaymentPurpose == PaymentPurpose.RentalBalance &&
                (entry.Status == PaymentStatus.Succeeded ||
                 entry.Status == PaymentStatus.PartiallyRefunded ||
                 entry.Status == PaymentStatus.Refunded),
            cancellationToken);
        if (balanceAlreadyPaid)
        {
            throw new PaymentServiceException(
                StatusCodes.Status409Conflict,
                "The rental balance has already been paid.");
        }

        var pendingPayments = await db.Payments
            .Where(entry =>
                entry.BookingId == bookingId &&
                entry.CustomerUserId == userId &&
                entry.PaymentPurpose == PaymentPurpose.RentalBalance &&
                entry.Status == PaymentStatus.Pending)
            .ToListAsync(cancellationToken);
        foreach (var pendingPayment in pendingPayments)
        {
            pendingPayment.Status = PaymentStatus.Cancelled;
            pendingPayment.CheckoutTokenHash = string.Empty;
            pendingPayment.UpdatedAtUtc = now;
        }

        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var checkoutUrl = paymentGateway.CreateCheckoutUrl(
            payment.PaymentId,
            token,
            payment.Amount,
            payment.Currency);
        return new CheckoutResponse(
            payment.PaymentId,
            payment.BookingId,
            payment.Amount,
            payment.Currency,
            payment.Status,
            payment.Provider,
            checkoutUrl,
            payment.ExpiresAtUtc);
    }

    public async Task ProcessWebhookAsync(
        PaymentWebhookRequest request,
        CancellationToken cancellationToken)
    {
        if (Encoding.UTF8.GetByteCount(_options.WebhookSecret) < 32)
        {
            throw new PaymentServiceException(
                StatusCodes.Status503ServiceUnavailable,
                "Payment webhook verification is not configured.");
        }

        if (request.EventId == Guid.Empty ||
            request.PaymentId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.ProviderReference) ||
            string.IsNullOrWhiteSpace(request.Status) ||
            request.Amount <= 0 ||
            string.IsNullOrWhiteSpace(request.Currency))
        {
            throw new PaymentServiceException(StatusCodes.Status400BadRequest, "The payment event is incomplete.");
        }

        var normalizedStatus = request.Status.Trim();
        if (normalizedStatus is not ("Succeeded" or "Failed" or "Cancelled"))
        {
            throw new PaymentServiceException(StatusCodes.Status400BadRequest, "The payment event status is invalid.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var existingEvent = await db.GatewayTransactions
            .AnyAsync(
                entry => entry.Provider == paymentGateway.ProviderName &&
                         entry.ProviderEventId == request.EventId,
                cancellationToken);
        if (existingEvent)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var payment = await db.Payments
            .Include(entry => entry.Allocations)
            .FirstOrDefaultAsync(entry => entry.PaymentId == request.PaymentId, cancellationToken);
        if (payment == null)
        {
            throw new PaymentServiceException(StatusCodes.Status404NotFound, "Payment not found.");
        }

        if (payment.Provider != paymentGateway.ProviderName ||
            !string.Equals(payment.ProviderReference, request.ProviderReference, StringComparison.Ordinal))
        {
            throw new PaymentServiceException(StatusCodes.Status400BadRequest, "The provider reference is invalid.");
        }

        if (payment.Amount != request.Amount ||
            !string.Equals(payment.Currency, NormalizeCurrency(request.Currency), StringComparison.Ordinal))
        {
            logger.LogWarning(
                "Payment provider amount or currency mismatch for payment {PaymentId}.",
                payment.PaymentId);
            throw new PaymentServiceException(StatusCodes.Status400BadRequest, "The payment amount or currency does not match.");
        }

        if (payment.Status is PaymentStatus.Succeeded or PaymentStatus.Failed or PaymentStatus.Cancelled)
        {
            if (payment.Status.ToString() == normalizedStatus)
            {
                db.GatewayTransactions.Add(CreateGatewayTransaction(request));
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            throw new PaymentServiceException(
                StatusCodes.Status409Conflict,
                "The payment already has a different final status.");
        }

        if (payment.Status != PaymentStatus.Pending || payment.ExpiresAtUtc < DateTimeOffset.UtcNow)
        {
            throw new PaymentServiceException(StatusCodes.Status409Conflict, "This checkout is no longer active.");
        }

        var now = DateTimeOffset.UtcNow;
        payment.Status = Enum.Parse<PaymentStatus>(normalizedStatus);
        payment.UpdatedAtUtc = now;
        db.GatewayTransactions.Add(CreateGatewayTransaction(request));

        if (payment.Status == PaymentStatus.Succeeded)
        {
            await MarkDepositsHeldAsync(payment, now, cancellationToken);
            AddOutboxMessage(
                nameof(PaymentSucceededIntegrationEvent),
                new PaymentSucceededIntegrationEvent(
                    Guid.NewGuid(),
                    payment.BookingId,
                    payment.PaymentId,
                    payment.Amount),
                now);
        }
        else
        {
            var reason = string.IsNullOrWhiteSpace(request.FailureReason)
                ? normalizedStatus
                : request.FailureReason.Trim()[..Math.Min(request.FailureReason.Trim().Length, 500)];
            AddOutboxMessage(
                nameof(PaymentFailedIntegrationEvent),
                new PaymentFailedIntegrationEvent(Guid.NewGuid(), payment.BookingId, reason),
                now);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<string> GetSandboxCheckoutPageAsync(
        Guid paymentId,
        string token,
        CancellationToken cancellationToken)
    {
        EnsureSandboxIsAvailable();
        var payment = await db.Payments
            .AsNoTracking()
            .FirstOrDefaultAsync(entry => entry.PaymentId == paymentId, cancellationToken);
        if (payment == null || payment.Status != PaymentStatus.Pending ||
            payment.ExpiresAtUtc < DateTimeOffset.UtcNow ||
            !TokenMatches(payment.CheckoutTokenHash, token))
        {
            throw new PaymentServiceException(StatusCodes.Status404NotFound, "This sandbox checkout is invalid or expired.");
        }

        var encodedToken = HtmlEncoder.Default.Encode(token);
        var amount = HtmlEncoder.Default.Encode(
            $"{payment.Amount:0.00} {payment.Currency}");
        return $$"""
            <!doctype html>
            <html lang="en">
              <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>SwiftTrack sandbox checkout</title>
                <style>
                  body{font:16px system-ui,sans-serif;background:#f1f5f9;color:#0f172a;margin:0;padding:2rem}
                  main{max-width:30rem;margin:8vh auto;background:white;border-radius:1rem;padding:2rem;box-shadow:0 16px 40px #0f172a18}
                  h1{font-size:1.4rem;margin-top:0}p{color:#475569}.amount{font-size:1.5rem;font-weight:700;color:#0f172a}
                  form{display:grid;gap:.75rem;margin-top:1.5rem}button{border:0;border-radius:.6rem;padding:.9rem;font:inherit;font-weight:700;cursor:pointer}
                  .success{background:#0f766e;color:white}.fail{background:#e2e8f0;color:#0f172a}
                  small{display:block;margin-top:1.5rem;color:#64748b}
                </style>
              </head>
              <body>
                <main>
                  <h1>SwiftTrack development checkout</h1>
                  <p>This is a local test screen. No card details are collected.</p>
                  <p class="amount">{{amount}}</p>
                  <form method="post" action="/api/payments/sandbox/checkout/{{paymentId}}/complete">
                    <input type="hidden" name="token" value="{{encodedToken}}">
                    <button class="success" name="status" value="Succeeded">Simulate successful payment</button>
                    <button class="fail" name="status" value="Failed">Simulate failed payment</button>
                    <button class="fail" name="status" value="Cancelled">Cancel checkout</button>
                  </form>
                  <small>Development sandbox only — not a real payment provider.</small>
                </main>
              </body>
            </html>
            """;
    }

    public async Task<Guid> CompleteSandboxCheckoutAsync(
        Guid paymentId,
        string token,
        string status,
        CancellationToken cancellationToken)
    {
        EnsureSandboxIsAvailable();
        var payment = await db.Payments
            .AsNoTracking()
            .FirstOrDefaultAsync(entry => entry.PaymentId == paymentId, cancellationToken);
        if (payment == null || payment.Status != PaymentStatus.Pending ||
            payment.ExpiresAtUtc < DateTimeOffset.UtcNow ||
            !TokenMatches(payment.CheckoutTokenHash, token))
        {
            throw new PaymentServiceException(StatusCodes.Status404NotFound, "This sandbox checkout is invalid or expired.");
        }

        if (status is not ("Succeeded" or "Failed" or "Cancelled"))
        {
            throw new PaymentServiceException(StatusCodes.Status400BadRequest, "The sandbox result is invalid.");
        }

        await ProcessWebhookAsync(
            new PaymentWebhookRequest
            {
                EventId = Guid.NewGuid(),
                PaymentId = paymentId,
                ProviderReference = payment.ProviderReference,
                Status = status,
                Amount = payment.Amount,
                Currency = payment.Currency,
                FailureReason = status == "Failed" ? "Sandbox payment failed." : null,
                OccurredAtUtc = DateTimeOffset.UtcNow
            },
            cancellationToken);
        return payment.BookingId;
    }

    public async Task<RefundResponse> RefundAsync(
        Guid adminUserId,
        RefundRequest request,
        CancellationToken cancellationToken)
    {
        EnsureSandboxIsAvailable();
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);
        var payment = await db.Payments
            .Include(entry => entry.Allocations)
            .Include(entry => entry.Refunds)
            .Include(entry => entry.GatewayTransactions)
            .FirstOrDefaultAsync(entry => entry.PaymentId == request.PaymentId, cancellationToken);
        if (payment == null || payment.Status is not (PaymentStatus.Succeeded or PaymentStatus.PartiallyRefunded))
        {
            throw new PaymentServiceException(StatusCodes.Status404NotFound, "A captured payment was not found.");
        }

        var depositAmount = payment.Allocations
            .Where(allocation => allocation.AllocationType == PaymentAllocationType.SecurityDeposit)
            .Sum(allocation => allocation.Amount);
        var refundedAmount = payment.Refunds
            .Where(refund => refund.Status == "Succeeded" && refund.BookingItemId == null)
            .Sum(refund => refund.Amount);
        var nonDepositAmount = payment.Amount - depositAmount;
        if (request.Amount <= 0 || request.Amount > nonDepositAmount - refundedAmount)
        {
            throw new PaymentServiceException(
                StatusCodes.Status400BadRequest,
                "The refund exceeds the refundable non-deposit amount.");
        }

        var providerReference = payment.GatewayTransactions
            .OrderByDescending(entry => entry.VerifiedAtUtc)
            .FirstOrDefault()?.ProviderReference;
        if (string.IsNullOrWhiteSpace(providerReference))
        {
            throw new PaymentServiceException(StatusCodes.Status409Conflict, "The captured payment reference is unavailable.");
        }

        var refund = new Refund
        {
            RefundId = Guid.NewGuid(),
            PaymentId = payment.PaymentId,
            RequestedByUserId = adminUserId,
            Amount = request.Amount,
            Reason = request.Reason.Trim(),
            Status = "Pending",
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        db.Refunds.Add(refund);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            refund.ProviderReference = await paymentGateway.RefundAsync(
                refund.RefundId,
                providerReference,
                refund.Amount,
                payment.Currency,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            refund.Status = "Failed";
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            logger.LogError(
                exception,
                "Payment provider failed to process refund {RefundId} for payment {PaymentId}.",
                refund.RefundId,
                payment.PaymentId);
            throw new PaymentServiceException(
                StatusCodes.Status502BadGateway,
                "The payment provider could not process the refund.");
        }

        refund.Status = "Succeeded";
        UpdatePaymentRefundStatus(
            payment,
            payment.Refunds
                .Where(entry => entry.RefundId != refund.RefundId && entry.Status == "Succeeded")
                .Sum(entry => entry.Amount) +
            refund.Amount);
        var now = DateTimeOffset.UtcNow;
        AddOutboxMessage(
            nameof(PaymentRefundedIntegrationEvent),
            new PaymentRefundedIntegrationEvent(
                Guid.NewGuid(),
                payment.BookingId,
                payment.PaymentId,
                refund.RefundId,
                refund.Amount),
            now);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new RefundResponse(
            refund.RefundId,
            refund.PaymentId,
            refund.Amount,
            payment.Currency,
            refund.Status,
            refund.ProviderReference,
            refund.CreatedAtUtc);
    }

    public async Task<DepositSettlementResponse> SettleDepositAsync(
        Guid adminUserId,
        SettleDepositRequest request,
        CancellationToken cancellationToken)
    {
        EnsureSandboxIsAvailable();
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);
        var deposit = await db.SecurityDeposits
            .FirstOrDefaultAsync(
                entry => entry.BookingId == request.BookingId &&
                         entry.BookingItemId == request.BookingItemId,
                cancellationToken);
        if (deposit == null || deposit.Status != "Held")
        {
            throw new PaymentServiceException(StatusCodes.Status404NotFound, "A held item deposit was not found.");
        }

        var remaining = deposit.AmountHeld - deposit.AmountRefunded - deposit.AmountRetained;
        if (request.AmountRetained < 0 || request.AmountRetained > remaining)
        {
            throw new PaymentServiceException(
                StatusCodes.Status400BadRequest,
                "The retained amount exceeds the remaining deposit.");
        }

        var amountToRefund = remaining - request.AmountRetained;
        Refund? refund = null;
        Payment? payment = null;
        if (amountToRefund > 0)
        {
            var allocation = await db.PaymentAllocations
                .Include(entry => entry.Payment)
                .Where(entry =>
                    entry.BookingItemId == request.BookingItemId &&
                    entry.AllocationType == PaymentAllocationType.SecurityDeposit &&
                    entry.Payment != null &&
                    entry.Payment.BookingId == request.BookingId &&
                    (entry.Payment.Status == PaymentStatus.Succeeded ||
                     entry.Payment.Status == PaymentStatus.PartiallyRefunded))
                .OrderByDescending(entry => entry.Payment!.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);
            payment = allocation?.Payment;
            if (payment == null)
            {
                throw new PaymentServiceException(
                    StatusCodes.Status409Conflict,
                    "The captured security deposit payment is unavailable for refund.");
            }

            var providerReference = await db.GatewayTransactions
                .Where(entry => entry.PaymentId == payment.PaymentId)
                .OrderByDescending(entry => entry.VerifiedAtUtc)
                .Select(entry => entry.ProviderReference)
                .FirstOrDefaultAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(providerReference))
            {
                throw new PaymentServiceException(
                    StatusCodes.Status409Conflict,
                    "The captured security deposit reference is unavailable.");
            }

            refund = new Refund
            {
                RefundId = Guid.NewGuid(),
                PaymentId = payment.PaymentId,
                RequestedByUserId = adminUserId,
                BookingItemId = request.BookingItemId,
                Amount = amountToRefund,
                Reason = request.Reason.Trim(),
                Status = "Pending",
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            db.Refunds.Add(refund);
            await db.SaveChangesAsync(cancellationToken);

            try
            {
                refund.ProviderReference = await paymentGateway.RefundAsync(
                    refund.RefundId,
                    providerReference,
                    amountToRefund,
                    payment.Currency,
                    cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                refund.Status = "Failed";
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                logger.LogError(
                    exception,
                    "Payment provider failed to refund security deposit for booking {BookingId}, item {BookingItemId}.",
                    request.BookingId,
                    request.BookingItemId);
                throw new PaymentServiceException(
                    StatusCodes.Status502BadGateway,
                    "The payment provider could not process the security deposit refund.");
            }

            refund.Status = "Succeeded";
        }

        var now = DateTimeOffset.UtcNow;
        deposit.AmountRetained += request.AmountRetained;
        deposit.AmountRefunded += amountToRefund;
        deposit.Status = "Settled";
        deposit.UpdatedAtUtc = now;
        deposit.SettledByUserId = adminUserId;
        deposit.SettlementReason = request.Reason.Trim();
        deposit.SettledAtUtc = now;
        if (payment != null)
        {
            var totalRefunded = await db.Refunds
                .Where(entry => entry.PaymentId == payment.PaymentId && entry.Status == "Succeeded")
                .SumAsync(entry => (decimal?)entry.Amount, cancellationToken) ?? 0;
            totalRefunded += refund!.Amount;
            UpdatePaymentRefundStatus(payment, totalRefunded);
            AddOutboxMessage(
                nameof(PaymentRefundedIntegrationEvent),
                new PaymentRefundedIntegrationEvent(
                    Guid.NewGuid(),
                    request.BookingId,
                    payment.PaymentId,
                    refund!.RefundId,
                    refund.Amount),
                now);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new DepositSettlementResponse(
            deposit.BookingId,
            deposit.BookingItemId,
            deposit.AmountHeld,
            deposit.AmountRefunded,
            deposit.AmountRetained,
            deposit.Status);
    }

    private static (decimal Amount, List<PendingAllocation> Allocations) CalculateCharge(
        BookingSnapshot booking,
        PaymentPurpose purpose)
    {
        if (purpose == PaymentPurpose.FullBooking)
        {
            if (!string.Equals(booking.Status, "PendingPayment", StringComparison.OrdinalIgnoreCase))
            {
                throw new PaymentServiceException(
                    StatusCodes.Status409Conflict,
                    "A full booking payment is only available while the booking awaits payment.");
            }

            var rentalCharge = Math.Max(0, booking.RentalSubtotal - booking.Discount);
            var allocations = new List<PendingAllocation>();
            if (rentalCharge > 0)
            {
                allocations.Add(new PendingAllocation(null, PaymentAllocationType.RentalCharge, rentalCharge));
            }

            allocations.AddRange(booking.Items
                .Where(item => item.DepositAmount > 0)
                .Select(item => new PendingAllocation(
                    item.BookingItemId,
                    PaymentAllocationType.SecurityDeposit,
                    item.DepositAmount)));
            if (booking.DeliveryFee > 0)
            {
                allocations.Add(new PendingAllocation(null, PaymentAllocationType.DeliveryFee, booking.DeliveryFee));
            }

            return (allocations.Sum(allocation => allocation.Amount), allocations);
        }

        if (purpose == PaymentPurpose.Advance)
        {
            if (!string.Equals(booking.Status, "PendingPayment", StringComparison.OrdinalIgnoreCase))
            {
                throw new PaymentServiceException(
                    StatusCodes.Status409Conflict,
                    "An advance can only be paid for a booking awaiting payment.");
            }

            var allocations = new List<PendingAllocation>();
            if (booking.AdvanceAmount > 0)
            {
                allocations.Add(new PendingAllocation(null, PaymentAllocationType.Advance, booking.AdvanceAmount));
            }

            if (booking.DeliveryFee > 0)
            {
                allocations.Add(new PendingAllocation(null, PaymentAllocationType.DeliveryFee, booking.DeliveryFee));
            }

            if (booking.DepositTotal > 0)
            {
                foreach (var item in booking.Items.Where(item => item.DepositAmount > 0))
                {
                    allocations.Add(new PendingAllocation(
                        item.BookingItemId,
                        PaymentAllocationType.SecurityDeposit,
                        item.DepositAmount));
                }
            }

            return (allocations.Sum(allocation => allocation.Amount), allocations);
        }

        if (purpose == PaymentPurpose.RentalBalance)
        {
            if (!string.Equals(booking.Status, "Confirmed", StringComparison.OrdinalIgnoreCase))
            {
                throw new PaymentServiceException(
                    StatusCodes.Status409Conflict,
                    "The rental balance is payable after the booking is confirmed.");
            }

            var amount = Math.Max(0, booking.RentalSubtotal - booking.Discount - booking.AdvanceAmount);
            return (amount, amount > 0
                ? [new PendingAllocation(null, PaymentAllocationType.RentalBalance, amount)]
                : []);
        }

        if (!string.Equals(booking.Status, "Confirmed", StringComparison.OrdinalIgnoreCase))
        {
            throw new PaymentServiceException(
                StatusCodes.Status409Conflict,
                "Security deposits can only be paid for a confirmed booking.");
        }

        var depositAllocations = booking.Items
            .Where(item => item.DepositAmount > 0)
            .Select(item => new PendingAllocation(
                item.BookingItemId,
                PaymentAllocationType.SecurityDeposit,
                item.DepositAmount))
            .ToList();
        return (depositAllocations.Sum(allocation => allocation.Amount), depositAllocations);
    }

    private async Task MarkDepositsHeldAsync(
        Payment payment,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        foreach (var allocation in payment.Allocations
                     .Where(entry => entry.AllocationType == PaymentAllocationType.SecurityDeposit))
        {
            if (allocation.BookingItemId == null)
            {
                continue;
            }

            var deposit = await db.SecurityDeposits
                .SingleOrDefaultAsync(
                    entry => entry.BookingItemId == allocation.BookingItemId,
                    cancellationToken);
            if (deposit == null)
            {
                deposit = new SecurityDeposit
                {
                    DepositId = Guid.NewGuid(),
                    BookingId = payment.BookingId,
                    BookingItemId = allocation.BookingItemId.Value,
                    AmountRequired = allocation.Amount,
                    CreatedAtUtc = now
                };
                db.SecurityDeposits.Add(deposit);
            }

            deposit.AmountHeld += allocation.Amount;
            deposit.Status = "Held";
            deposit.UpdatedAtUtc = now;
        }
    }

    private static GatewayTransaction CreateGatewayTransaction(PaymentWebhookRequest request) => new()
    {
        TransactionId = Guid.NewGuid(),
        PaymentId = request.PaymentId,
        Provider = "Sandbox",
        ProviderEventId = request.EventId,
        ProviderReference = request.ProviderReference,
        VerifiedAtUtc = DateTimeOffset.UtcNow,
        RawResultReference = request.EventId.ToString("N")
    };

    private void AddOutboxMessage<TEvent>(string eventType, TEvent paymentEvent, DateTimeOffset now)
    {
        db.OutboxMessages.Add(new Models.PaymentOutboxMessage
        {
            OutboxMessageId = Guid.NewGuid(),
            EventType = eventType,
            Payload = JsonSerializer.Serialize(paymentEvent),
            CreatedAtUtc = now
        });
    }

    private static PaymentResponse ToResponse(Payment payment) => new(
        payment.PaymentId,
        payment.BookingId,
        payment.PaymentPlan,
        payment.PaymentPurpose,
        payment.Amount,
        payment.Refunds.Where(refund => refund.Status == "Succeeded").Sum(refund => refund.Amount),
        payment.Currency,
        payment.Status,
        payment.Provider,
        payment.CreatedAtUtc,
        payment.Allocations.Select(allocation => new PaymentAllocationResponse(
            allocation.BookingItemId,
            allocation.AllocationType,
            allocation.Amount)).ToList());

    private static void UpdatePaymentRefundStatus(Payment payment, decimal totalRefunded)
    {
        payment.Status = totalRefunded >= payment.Amount
            ? PaymentStatus.Refunded
            : PaymentStatus.PartiallyRefunded;
        payment.UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    private static string NormalizeCurrency(string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new PaymentServiceException(StatusCodes.Status400BadRequest, "Currency is required.");
        }

        var normalized = currency.Trim().ToUpperInvariant();
        if (normalized.Length != 3 || normalized.Any(character => character is < 'A' or > 'Z'))
        {
            throw new PaymentServiceException(StatusCodes.Status400BadRequest, "Currency must be a three-letter ISO code.");
        }

        return normalized;
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static bool TokenMatches(string expectedHash, string token)
    {
        if (string.IsNullOrEmpty(expectedHash) || string.IsNullOrEmpty(token))
        {
            return false;
        }

        var actualHash = Convert.FromHexString(HashToken(token));
        var expected = Convert.FromHexString(expectedHash);
        return actualHash.Length == expected.Length &&
               CryptographicOperations.FixedTimeEquals(actualHash, expected);
    }

    private void EnsureSandboxIsAvailable()
    {
        if (!environment.IsDevelopment() || !_options.SandboxEnabled)
        {
            throw new PaymentServiceException(
                StatusCodes.Status404NotFound,
                "The development payment sandbox is not enabled.");
        }
    }

    private sealed record PendingAllocation(
        Guid? BookingItemId,
        PaymentAllocationType Type,
        decimal Amount);
}
