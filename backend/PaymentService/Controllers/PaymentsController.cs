using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using PaymentService.Configuration;
using PaymentService.Contracts;
using PaymentService.Services;

namespace PaymentService.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController(
    IIdentityClient identityClient,
    IPaymentService paymentService,
    IOptions<PaymentOptions> paymentOptions,
    ILogger<PaymentsController> logger) : ControllerBase
{
    private readonly PaymentOptions _options = paymentOptions.Value;

    /// <summary>Creates a hosted checkout using the booking's authoritative price snapshot.</summary>
    [HttpPost("checkout")]
    [ProducesResponseType<CheckoutResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CheckoutResponse>> CreateCheckout(
        [FromBody] CreateCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        var authorization = Request.Headers.Authorization.ToString();
        var (userId, _) = await identityClient.GetUserAsync(authorization, cancellationToken);
        var checkout = await paymentService.CreateCheckoutAsync(
            userId,
            authorization,
            request,
            cancellationToken);
        return Created(checkout.CheckoutUrl, checkout);
    }

    /// <summary>Lists payment attempts and allocations for a booking owned by the caller.</summary>
    [HttpGet("booking/{bookingId:guid}")]
    [ProducesResponseType<IReadOnlyList<PaymentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PaymentResponse>>> GetBookingPayments(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var authorization = Request.Headers.Authorization.ToString();
        var (userId, _) = await identityClient.GetUserAsync(authorization, cancellationToken);
        return Ok(await paymentService.GetBookingPaymentsAsync(
            userId,
            authorization,
            bookingId,
            cancellationToken));
    }

    /// <summary>Checks whether the remaining two-stage rental balance is payable.</summary>
    [HttpGet("booking/{bookingId:guid}/balance")]
    [ProducesResponseType<BalanceCheckoutResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BalanceCheckoutResponse>> GetBalanceCheckout(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var authorization = Request.Headers.Authorization.ToString();
        var (userId, _) = await identityClient.GetUserAsync(authorization, cancellationToken);
        return Ok(await paymentService.GetBalanceCheckoutAsync(
            userId,
            authorization,
            bookingId,
            cancellationToken));
    }

    /// <summary>Starts payment of the remaining balance for a two-stage booking at return.</summary>
    [HttpPost("booking/{bookingId:guid}/balance")]
    [ProducesResponseType<CheckoutResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CheckoutResponse>> CreateBalanceCheckout(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var authorization = Request.Headers.Authorization.ToString();
        var (userId, _) = await identityClient.GetUserAsync(authorization, cancellationToken);
        var checkout = await paymentService.CreateBalanceCheckoutAsync(
            userId,
            authorization,
            bookingId,
            cancellationToken);
        return Created(checkout.CheckoutUrl, checkout);
    }

    /// <summary>Processes a signed gateway webhook; browser redirects are never payment proof.</summary>
    [HttpPost("webhook")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Webhook(CancellationToken cancellationToken)
    {
        if (Encoding.UTF8.GetByteCount(_options.WebhookSecret) < 32)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Payment webhook verification is not configured." });
        }

        await using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, cancellationToken);
        var body = buffer.ToArray();
        if (!IsValidSignature(body, Request.Headers["X-Payment-Signature"]))
        {
            logger.LogWarning("Rejected payment webhook with an invalid signature.");
            return Unauthorized(new { message = "Invalid payment webhook signature." });
        }

        PaymentWebhookRequest? webhook;
        try
        {
            webhook = JsonSerializer.Deserialize<PaymentWebhookRequest>(
                body,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Rejected malformed payment webhook JSON.");
            return BadRequest(new { message = "Invalid payment webhook payload." });
        }

        if (webhook == null)
        {
            return BadRequest(new { message = "Invalid payment webhook payload." });
        }

        await paymentService.ProcessWebhookAsync(webhook, cancellationToken);
        return Ok(new { received = true });
    }

    /// <summary>Creates an audited refund for a captured non-deposit charge.</summary>
    [HttpPost("refunds")]
    [ProducesResponseType<RefundResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RefundResponse>> Refund(
        [FromBody] RefundRequest request,
        CancellationToken cancellationToken)
    {
        var (userId, roles) = await identityClient.GetUserAsync(
            Request.Headers.Authorization.ToString(),
            cancellationToken);
        EnsureAdmin(roles);
        return Ok(await paymentService.RefundAsync(userId, request, cancellationToken));
    }

    /// <summary>Settles and refunds or retains a held per-item security deposit.</summary>
    [HttpPost("deposits/settle")]
    [ProducesResponseType<DepositSettlementResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DepositSettlementResponse>> SettleDeposit(
        [FromBody] SettleDepositRequest request,
        CancellationToken cancellationToken)
    {
        var (userId, roles) = await identityClient.GetUserAsync(
            Request.Headers.Authorization.ToString(),
            cancellationToken);
        EnsureAdmin(roles);
        return Ok(await paymentService.SettleDepositAsync(userId, request, cancellationToken));
    }

    /// <summary>Displays the development-only sandbox checkout page.</summary>
    [HttpGet("sandbox/checkout/{paymentId:guid}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Produces("text/html")]
    public async Task<IActionResult> SandboxCheckout(
        Guid paymentId,
        [FromQuery] string token,
        CancellationToken cancellationToken)
    {
        return Content(
            await paymentService.GetSandboxCheckoutPageAsync(paymentId, token, cancellationToken),
            "text/html",
            Encoding.UTF8);
    }

    /// <summary>Completes a development sandbox attempt and returns to the booking UI.</summary>
    [HttpPost("sandbox/checkout/{paymentId:guid}/complete")]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<IActionResult> CompleteSandboxCheckout(
        Guid paymentId,
        [FromForm] SandboxCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        var bookingId = await paymentService.CompleteSandboxCheckoutAsync(
            paymentId,
            request.Token,
            request.Status,
            cancellationToken);
        var returnUrl = QueryHelpers.AddQueryString(
            _options.ReturnUrl,
            new Dictionary<string, string?>
            {
                ["paymentId"] = paymentId.ToString(),
                ["bookingId"] = bookingId.ToString()
            });
        return Redirect(returnUrl);
    }

    private bool IsValidSignature(byte[] body, string? signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(signatureHeader))
        {
            return false;
        }

        var signature = signatureHeader.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase)
            ? signatureHeader["sha256=".Length..]
            : signatureHeader;
        byte[] provided;
        try
        {
            provided = Convert.FromHexString(signature);
        }
        catch (FormatException)
        {
            return false;
        }

        var secret = Encoding.UTF8.GetBytes(_options.WebhookSecret);
        var expected = HMACSHA256.HashData(secret, body);
        return provided.Length == expected.Length &&
               CryptographicOperations.FixedTimeEquals(provided, expected);
    }

    private static void EnsureAdmin(IReadOnlyList<string> roles)
    {
        if (!roles.Contains("Admin", StringComparer.OrdinalIgnoreCase))
        {
            throw new PaymentServiceException(StatusCodes.Status403Forbidden, "Financial administrator access is required.");
        }
    }
}
