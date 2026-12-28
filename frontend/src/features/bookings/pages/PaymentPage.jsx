import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import LogoMark from "../../../shared/components/LogoMark";
import {
  createBalanceCheckout,
  createPaymentCheckout,
  getBookingPayments,
  getBalanceCheckout,
  getMyBookings,
} from "../services/bookingService";
import "./PaymentPage.css";

const money = new Intl.NumberFormat("en-LK", {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

function formatAmount(amount, currency = "LKR") {
  return `${currency} ${money.format(Number(amount) || 0)}`;
}

function formatDate(value) {
  if (!value) return "Date unavailable";
  const date = new Date(value);
  return Number.isNaN(date.getTime())
    ? "Date unavailable"
    : new Intl.DateTimeFormat("en-LK", {
        dateStyle: "medium",
        timeStyle: "short",
      }).format(date);
}

function statusClass(status) {
  return String(status ?? "unknown").toLowerCase().replace(/[^a-z0-9-]/g, "-");
}

function PaymentPage() {
  const [records, setRecords] = useState([]);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState("");
  const [refreshKey, setRefreshKey] = useState(0);
  const [checkoutId, setCheckoutId] = useState("");
  const [checkoutError, setCheckoutError] = useState("");

  useEffect(() => {
    let isCurrent = true;

    async function loadPayments() {
      try {
        const bookings = await getMyBookings();
        const results = await Promise.all(
          bookings.map(async (booking) => {
            const [paymentsResult, balanceResult] = await Promise.allSettled([
              getBookingPayments(booking.bookingId),
              ["ReturnPending", "Completed"].includes(booking.status)
                ? getBalanceCheckout(booking.bookingId)
                : Promise.resolve(null),
            ]);

            return {
              booking,
              payments:
                paymentsResult.status === "fulfilled"
                  ? paymentsResult.value
                  : [],
              paymentsError:
                paymentsResult.status === "rejected"
                  ? paymentsResult.reason.message
                  : "",
              balance:
                balanceResult.status === "fulfilled"
                  ? balanceResult.value
                  : null,
              balanceError:
                balanceResult.status === "rejected"
                  ? balanceResult.reason.message
                  : "",
            };
          }),
        );

        if (isCurrent) {
          setLoadError("");
          setRecords(
            results.sort(
              (left, right) =>
                new Date(right.booking.startTime) -
                new Date(left.booking.startTime),
            ),
          );
        }
      } catch (error) {
        if (isCurrent) {
          setLoadError(error.message);
          setRecords([]);
        }
      } finally {
        if (isCurrent) setIsLoading(false);
      }
    }

    loadPayments();
    return () => {
      isCurrent = false;
    };
  }, [refreshKey]);

  function refreshPayments() {
    setIsLoading(true);
    setLoadError("");
    setRefreshKey((current) => current + 1);
  }

  const summary = useMemo(() => {
    let paymentCount = 0;
    let totalPaid = 0;
    let balanceDue = 0;

    for (const record of records) {
      paymentCount += record.payments.length;
      for (const payment of record.payments) {
        if (["Succeeded", "PartiallyRefunded"].includes(payment.status)) {
          totalPaid += Number(payment.amount) - Number(payment.amountRefunded ?? 0);
        }
      }
      if (record.balance?.canPay) {
        balanceDue += Number(record.balance.amountDue);
      }
    }

    return { paymentCount, totalPaid, balanceDue };
  }, [records]);

  async function openCheckout(bookingId, payment) {
    setCheckoutError("");
    setCheckoutId(payment.paymentId);
    try {
      const checkout =
        payment.purpose === "RentalBalance"
          ? await createBalanceCheckout(bookingId)
          : await createPaymentCheckout(bookingId, payment.plan);
      window.location.assign(checkout.checkoutUrl);
    } catch (error) {
      setCheckoutError(error.message);
    } finally {
      setCheckoutId("");
    }
  }

  async function payBalance(bookingId) {
    setCheckoutError("");
    setCheckoutId(bookingId);
    try {
      const checkout = await createBalanceCheckout(bookingId);
      window.location.assign(checkout.checkoutUrl);
    } catch (error) {
      setCheckoutError(error.message);
    } finally {
      setCheckoutId("");
    }
  }

  return (
    <div className="service-shell payment-shell">
      <header className="service-header">
        <Link className="service-brand" to="/dashboard" aria-label="SwiftTrack home">
          <LogoMark />
          <span>
            Swift<span>Track</span>
          </span>
        </Link>
        <nav className="service-nav" aria-label="Main navigation">
          <Link to="/dashboard">Dashboard</Link>
          <Link to="/bookings">Book equipment</Link>
          <Link className="current" to="/payments" aria-current="page">
            Payments
          </Link>
        </nav>
        <Link className="service-account" to="/dashboard">
          <span className="service-account-avatar">S</span>
          <span>My account</span>
          <span aria-hidden="true">⌄</span>
        </Link>
      </header>

      <main className="service-content payment-content">
        <section className="payment-hero">
          <div>
            <p className="service-overline">YOUR SWIFTTRACK ACCOUNT</p>
            <h1>Payments, all in one place.</h1>
            <p>
              Review your booking charges, check payment progress, and pick up
              where you left off.
            </p>
          </div>
          <div className="payment-hero-mark" aria-hidden="true">
            <span>↗</span>
            <strong>Secure checkout</strong>
            <small>Payment details are handled by our checkout provider.</small>
          </div>
        </section>

        {loadError && (
          <div className="payment-alert" role="alert">
            <div>
              <strong>We couldn’t load your payments.</strong>
              <span>{loadError}</span>
            </div>
            <button type="button" onClick={loadPayments}>
              Try again
            </button>
          </div>
        )}
        {checkoutError && (
          <div className="payment-alert" role="alert">
            <div>
              <strong>Checkout couldn’t be opened.</strong>
              <span>{checkoutError}</span>
            </div>
            <button type="button" onClick={() => setCheckoutError("")}>
              Dismiss
            </button>
          </div>
        )}

        <section className="payment-summary" aria-label="Payment summary">
          <article>
            <span>Payment attempts</span>
            <strong>{summary.paymentCount}</strong>
            <small>Across your bookings</small>
          </article>
          <article>
            <span>Paid</span>
            <strong>{formatAmount(summary.totalPaid)}</strong>
            <small>Net of recorded refunds</small>
          </article>
          <article>
            <span>Balance ready to pay</span>
            <strong>{formatAmount(summary.balanceDue)}</strong>
            <small>For returned two-stage bookings</small>
          </article>
        </section>

        <section className="payment-history" aria-labelledby="payment-history-title">
          <div className="payment-section-heading">
            <div>
              <p className="service-overline">BOOKING ACTIVITY</p>
              <h2 id="payment-history-title">Payment history</h2>
            </div>
            <button
              className="payment-refresh"
              type="button"
              onClick={refreshPayments}
              disabled={isLoading}
            >
              {isLoading ? "Refreshing…" : "Refresh"}
            </button>
          </div>

          {isLoading ? (
            <div className="payment-empty" role="status">
              Loading your payment history…
            </div>
          ) : loadError ? null : records.length === 0 ? (
            <div className="payment-empty">
              <strong>No bookings yet</strong>
              <span>Your booking payments will appear here.</span>
              <Link to="/bookings">Browse equipment <span aria-hidden="true">→</span></Link>
            </div>
          ) : (
            <div className="payment-booking-list">
              {records.map((record) => (
                <article className="payment-booking-card" key={record.booking.bookingId}>
                  <div className="payment-booking-heading">
                    <div>
                      <span className="payment-booking-label">BOOKING</span>
                      <h3>{record.booking.bookingId}</h3>
                    </div>
                    <span className={`payment-booking-status ${statusClass(record.booking.status)}`}>
                      {record.booking.status}
                    </span>
                  </div>
                  <p className="payment-booking-dates">
                    {formatDate(record.booking.startTime)} <span>→</span>{" "}
                    {formatDate(record.booking.endTime)}
                  </p>

                  {record.paymentsError ? (
                    <p className="payment-inline-error" role="alert">
                      Payment details unavailable: {record.paymentsError}
                    </p>
                  ) : record.payments.length === 0 ? (
                    <p className="payment-no-attempts">
                      No payment attempts are recorded for this booking yet.
                      <Link to="/bookings">View booking options</Link>
                    </p>
                  ) : (
                    <div className="payment-attempt-list">
                      {record.payments.map((payment) => {
                        const canRetry = ["Failed", "Cancelled"].includes(payment.status);
                        return (
                          <div className="payment-attempt" key={payment.paymentId}>
                            <div className="payment-attempt-main">
                              <span className={`payment-status ${statusClass(payment.status)}`}>
                                {payment.status}
                              </span>
                              <span className="payment-purpose">
                                {String(payment.purpose).replace(/([a-z])([A-Z])/g, "$1 $2")}
                                {payment.plan ? ` · ${payment.plan === "OneStage" ? "Pay in full" : "Two-stage plan"}` : ""}
                              </span>
                              <small>{formatDate(payment.createdAtUtc)}</small>
                              {payment.allocations?.length > 0 && (
                                <span className="payment-allocation-note">
                                  {payment.allocations.length} charge allocation
                                  {payment.allocations.length === 1 ? "" : "s"}
                                </span>
                              )}
                            </div>
                            <div className="payment-attempt-amount">
                              <strong>{formatAmount(payment.amount, payment.currency)}</strong>
                              {Number(payment.amountRefunded) > 0 && (
                                <small>
                                  {formatAmount(payment.amountRefunded, payment.currency)} refunded
                                </small>
                              )}
                              {canRetry && (
                                <button
                                  type="button"
                                  disabled={!!checkoutId}
                                  onClick={() => openCheckout(record.booking.bookingId, payment)}
                                >
                                  {checkoutId === payment.paymentId ? "Opening…" : "Try again"}
                                </button>
                              )}
                            </div>
                          </div>
                        );
                      })}
                    </div>
                  )}

                  {record.balanceError && (
                    <p className="payment-inline-error" role="alert">
                      Remaining balance unavailable: {record.balanceError}
                    </p>
                  )}
                  {record.balance?.canPay && (
                    <div className="payment-balance-row">
                      <div>
                        <strong>Remaining rental balance</strong>
                        <span>{record.balance.message}</span>
                      </div>
                      <strong>
                        {formatAmount(record.balance.amountDue, record.balance.currency)}
                      </strong>
                      <button
                        type="button"
                        disabled={!!checkoutId}
                        onClick={() => payBalance(record.booking.bookingId)}
                      >
                        {checkoutId === record.booking.bookingId ? "Opening…" : "Pay balance"}
                      </button>
                    </div>
                  )}
                </article>
              ))}
            </div>
          )}
        </section>

        <footer className="service-footer payment-footer">
          <span>Good gear. Good days.</span>
          <span>
            Have a question? <a href="mailto:hello@swifttrack.lk">We’re here to help.</a>
          </span>
        </footer>
      </main>
    </div>
  );
}

export default PaymentPage;
