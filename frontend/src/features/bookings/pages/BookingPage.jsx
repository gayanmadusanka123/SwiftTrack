import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import LogoMark from "../../../shared/components/LogoMark";
import {
  createBooking,
  createPaymentCheckout,
  getAvailableInventory,
  getBookingPayments,
} from "../services/bookingService";
import "./BookingPage.css";

const currency = new Intl.NumberFormat("en-LK", {
  maximumFractionDigits: 0,
});
const millisecondsPerDay = 86_400_000;
const gearColors = ["rose", "blue", "sand", "mint"];

function getGearIcon(category) {
  const normalizedCategory = category.toLowerCase();
  if (normalizedCategory.includes("lens")) return "lens";
  if (normalizedCategory.includes("drone")) return "drone";
  if (normalizedCategory.includes("audio") || normalizedCategory.includes("sound")) return "audio";
  return "camera";
}

function toLocalDateValue(date) {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

function addOneDay(dateValue) {
  const date = new Date(`${dateValue}T00:00:00Z`);
  date.setUTCDate(date.getUTCDate() + 1);
  return date.toISOString().slice(0, 10);
}

const minimumDate = toLocalDateValue(new Date());

function GearIcon({ name }) {
  const iconPaths = {
    camera: (
      <>
        <path d="M4 8.5h3l1.6-2h6.8l1.6 2h3A1.5 1.5 0 0 1 21.5 10v8a1.5 1.5 0 0 1-1.5 1.5H4A1.5 1.5 0 0 1 2.5 18v-8A1.5 1.5 0 0 1 4 8.5Z" />
        <circle cx="12" cy="13.5" r="3.5" />
        <path d="M17.5 11h.01" />
      </>
    ),
    drone: (
      <>
        <path d="M12 10v4m-2-2h4" />
        <path d="M8.5 10.5 5 7m10.5 3.5L19 7M8.5 13.5 5 17m10.5-3.5L19 17" />
        <circle cx="4" cy="6" r="2.2" />
        <circle cx="20" cy="6" r="2.2" />
        <circle cx="4" cy="18" r="2.2" />
        <circle cx="20" cy="18" r="2.2" />
        <rect x="9" y="9" width="6" height="6" rx="2" />
      </>
    ),
    lens: (
      <>
        <circle cx="12" cy="12" r="9" />
        <circle cx="12" cy="12" r="5.7" />
        <circle cx="12" cy="12" r="2.5" />
        <path d="M8.4 3.8 10 6m6-2.2L14.5 6m5.7 5H18m-2 7.2-1.5-2.2m-6 2.2L10 18m-5.7-6H6" />
      </>
    ),
    audio: (
      <>
        <rect x="8" y="3" width="8" height="18" rx="4" />
        <path d="M11 7h2m-2 4h2m-2 4h2m-7-3a6 6 0 0 0 12 0" />
      </>
    ),
  };

  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.45"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      {iconPaths[name]}
    </svg>
  );
}

function BookingPage() {
  const [category, setCategory] = useState("All gear");
  const [inventory, setInventory] = useState([]);
  const [inventoryError, setInventoryError] = useState("");
  const [isInventoryLoading, setIsInventoryLoading] = useState(true);
  const [search, setSearch] = useState("");
  const [selectedGear, setSelectedGear] = useState([]);
  const [startDate, setStartDate] = useState("");
  const [endDate, setEndDate] = useState("");
  const [handover, setHandover] = useState("ShopDelivery");
  const [returnMethod, setReturnMethod] = useState("ShopPickup");
  const [paymentPlan, setPaymentPlan] = useState("TwoStage");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isPaying, setIsPaying] = useState(false);
  const [bookingError, setBookingError] = useState("");
  const [paymentError, setPaymentError] = useState("");
  const [paymentStatus, setPaymentStatus] = useState("");
  const [createdBooking, setCreatedBooking] = useState(null);
  const [balanceBookings, setBalanceBookings] = useState([]);
  const [balanceError, setBalanceError] = useState("");
  const [payingBalanceId, setPayingBalanceId] = useState("");

  useEffect(() => {
    let isCurrent = true;

    getAvailableInventory()
      .then((units) => {
        if (!Array.isArray(units)) {
          throw new Error("The inventory endpoint returned an unexpected response.");
        }

        if (isCurrent) {
          setInventory(units.map((unit, index) => {
            const categoryName = unit.categoryName || "Equipment";
            return {
              id: unit.id,
              name: unit.name,
              detail: `${unit.brand || ""}${unit.assetTag ? ` · ${unit.assetTag}` : ""}`,
              category: categoryName,
              price: Number(unit.dailyRentalPrice),
              deposit: Number(unit.depositAmount),
              icon: getGearIcon(categoryName),
              color: gearColors[index % gearColors.length],
              tag: "",
            };
          }));
          setInventoryError("");
        }
      })
      .catch((error) => {
        if (isCurrent) setInventoryError(error.message);
      })
      .finally(() => {
        if (isCurrent) setIsInventoryLoading(false);
      });

    return () => {
      isCurrent = false;
    };
  }, []);

  useEffect(() => {
    const query = new URLSearchParams(window.location.search);
    const bookingId = query.get("bookingId");
    const paymentId = query.get("paymentId");
    let isCurrent = true;

    async function loadReturnBalances() {
      try {
        const bookings = await getMyBookings();
        const eligibleBookings = bookings.filter((booking) =>
          ["ReturnPending", "Completed"].includes(booking.status),
        );
        const balances = await Promise.all(
          eligibleBookings.map(async (booking) => ({
            booking,
            balance: await getBalanceCheckout(booking.bookingId),
          })),
        );
        if (isCurrent) {
          setBalanceBookings(balances.filter(({ balance }) => balance.plan === "TwoStage"));
        }
      } catch (error) {
        if (isCurrent) setBalanceError(error.message);
      }
    }

    if (bookingId && paymentId) {
      getBookingPayments(bookingId)
        .then((payments) => {
          const payment = payments.find((entry) => entry.paymentId === paymentId);
          if (isCurrent) {
            const plan = payment?.plan ?? "TwoStage";
            setPaymentStatus(payment?.status ?? "Unknown");
            setPaymentPlan(plan);
            setCreatedBooking({
              bookingId,
              plan,
              purpose: payment?.purpose,
              status: "Payment status checked",
            });
            if (payment?.status === "Failed" || payment?.status === "Cancelled") {
              setPaymentError("This payment did not complete. You can safely retry checkout.");
            } else if (!payment) {
              setPaymentError("The payment could not be matched to this booking.");
            }
          }
        })
        .catch((error) => {
          if (isCurrent) {
            setCreatedBooking({
              bookingId,
              plan: "TwoStage",
              purpose: "Advance",
              status: "Payment status could not be verified",
            });
            setPaymentError(error.message);
          }
        });
    }

    loadReturnBalances();

    return () => {
      isCurrent = false;
    };
  }, []);

  const visibleGear = useMemo(() => {
    const query = search.trim().toLowerCase();
    return inventory.filter((item) => {
      const matchesCategory = category === "All gear" || item.category === category;
      const matchesSearch =
        !query ||
        `${item.name} ${item.detail} ${item.category}`
          .toLowerCase()
          .includes(query);
      return matchesCategory && matchesSearch;
    });
  }, [category, inventory, search]);
  const categories = useMemo(
    () => ["All gear", ...new Set(inventory.map((item) => item.category))],
    [inventory],
  );

  const rentalDays = useMemo(() => {
    if (!startDate || !endDate) return 1;
    const start = new Date(`${startDate}T00:00:00Z`);
    const end = new Date(`${endDate}T00:00:00Z`);
    const days = Math.ceil((end - start) / millisecondsPerDay);
    return days > 0 ? days : 1;
  }, [startDate, endDate]);

  const total = selectedGear.reduce(
    (sum, item) => sum + item.price * rentalDays,
    0,
  );
  const deposit = selectedGear.reduce((sum, item) => sum + item.deposit, 0);
  const deliveryFee =
    selectedGear.length === 0
      ? 0
      : (handover === "ShopDelivery" ? 1500 : 0) +
        (returnMethod === "ShopPickup" ? 1500 : 0);
  const advanceAmount = Math.round(total * 0.5 * 100) / 100;
  const amountDue =
    (paymentPlan === "OneStage" ? total : advanceAmount) +
    deposit +
    deliveryFee;
  const balanceDue = Math.max(0, total - advanceAmount);

  function toggleGear(item) {
    setBookingError("");
    setPaymentError("");
    setCreatedBooking(null);
    setSelectedGear((current) =>
      current.some((selected) => selected.id === item.id)
        ? current.filter((selected) => selected.id !== item.id)
        : [...current, item],
    );
  }

  async function submitRequest(event) {
    event.preventDefault();
    setBookingError("");
    setCreatedBooking(null);
    setIsSubmitting(true);

    try {
      const result = await createBooking({
        startTime: new Date(`${startDate}T10:00:00`).toISOString(),
        endTime: new Date(`${endDate}T10:00:00`).toISOString(),
        handOverMethod: handover === "ShopDelivery" ? 0 : 1,
        returnMethod: returnMethod === "ShopPickup" ? 0 : 1,
        discountAmount: 0,
        items: selectedGear.map((item) => ({
          equipmentUnitId: item.id,
          dailyRentalRates: item.price,
          depositAmount: item.deposit,
        })),
      });
      setCreatedBooking({
        ...result,
        plan: paymentPlan,
        totalDue: amountDue,
      });
      if (result?.success && result.bookingId) {
        await startCheckout(result.bookingId);
      } else {
        throw new Error(result?.errorMessage || "The booking could not be created.");
      }
    } catch (error) {
      setBookingError(error.message);
    } finally {
      setIsSubmitting(false);
    }
  }

  async function startCheckout(bookingId) {
    setPaymentError("");
    setIsPaying(true);
    try {
      const checkout = await createPaymentCheckout(
        bookingId,
        createdBooking?.plan ?? paymentPlan,
      );
      window.location.assign(checkout.checkoutUrl);
    } catch (error) {
      setPaymentError(error.message);
    } finally {
      setIsPaying(false);
    }
  }

  async function startBalanceCheckout(bookingId) {
    setBalanceError("");
    setPayingBalanceId(bookingId);
    try {
      const checkout = await createBalanceCheckout(bookingId);
      window.location.assign(checkout.checkoutUrl);
    } catch (error) {
      setBalanceError(error.message);
    } finally {
      setPayingBalanceId("");
    }
  }

  return (
    <div className="service-shell">
      <header className="service-header">
        <Link className="service-brand" to="/dashboard" aria-label="SwiftTrack home">
          <LogoMark />
          <span>
            Swift<span>Track</span>
          </span>
        </Link>
        <nav className="service-nav" aria-label="Main navigation">
          <Link to="/dashboard">Dashboard</Link>
          <Link className="current" to="/bookings" aria-current="page">
            Book equipment
          </Link>
          <Link to="/payments">Payments</Link>
        </nav>
        <Link className="service-account" to="/dashboard">
          <span className="service-account-avatar">S</span>
          <span>My account</span>
          <span aria-hidden="true">⌄</span>
        </Link>
      </header>

      <main className="service-content">
        <section className="service-hero">
          <div className="service-hero-copy">
            <p className="service-eyebrow">
              <span className="service-eyebrow-dot" />
              THE GEAR FOR WHAT’S NEXT
            </p>
            <h1>
              Your next great
              <br />
              idea starts <em>here.</em>
            </h1>
            <p className="service-hero-description">
              Get the gear you need, for exactly as long as you need it.
              Choose your kit and we’ll take it from here.
            </p>
            <a className="service-hero-link" href="#browse-gear">
              Explore the collection <span aria-hidden="true">↓</span>
            </a>
          </div>
          <div className="service-hero-art" aria-hidden="true">
            <div className="hero-orbit hero-orbit-one" />
            <div className="hero-orbit hero-orbit-two" />
            <div className="hero-camera">
              <div className="hero-camera-top" />
              <div className="hero-camera-body">
                <div className="hero-camera-viewfinder" />
                <div className="hero-camera-lens">
                  <span />
                </div>
                <div className="hero-camera-grip" />
              </div>
            </div>
            <div className="hero-spark hero-spark-one">✳</div>
            <div className="hero-spark hero-spark-two">✦</div>
            <div className="hero-art-caption">MAKE SOMETHING AMAZING</div>
          </div>
          <div className="service-hero-index">
            <span>01</span>
            <span />
            <span>03</span>
          </div>
        </section>

        <div className="service-workspace">
          <section className="gear-browser" id="browse-gear">
            <div className="section-heading">
              <div>
                <p className="service-overline">CURATED FOR CREATORS</p>
                <h2>Find your gear</h2>
                <p>Thoughtfully selected kit, ready for your next project.</p>
              </div>
              <span className="catalog-count">{visibleGear.length} items</span>
            </div>

            <div className="gear-toolbar">
              <div className="category-tabs" aria-label="Filter by category">
                {categories.map((item) => (
                  <button
                    className={category === item ? "selected" : ""}
                    key={item}
                    onClick={() => setCategory(item)}
                    type="button"
                    aria-pressed={category === item}
                  >
                    {item}
                  </button>
                ))}
              </div>
              <label className="gear-search">
                <svg
                  aria-hidden="true"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  strokeWidth="1.8"
                >
                  <circle cx="11" cy="11" r="7" />
                  <path d="m16 16 4 4" />
                </svg>
                <input
                  type="search"
                  value={search}
                  onChange={(event) => setSearch(event.target.value)}
                  placeholder="Search gear"
                  aria-label="Search equipment"
                />
                <kbd>/</kbd>
              </label>
            </div>
            {isInventoryLoading && (
              <p className="gear-empty" role="status">Loading available equipment…</p>
            )}
            {inventoryError && (
              <div className="request-notice request-notice-error" role="alert">
                <strong>Inventory could not be loaded</strong>
                <span>{inventoryError}</span>
              </div>
            )}
            <div className="gear-grid">
              {visibleGear.map((item, index) => {
                const isSelected = selectedGear.some(
                  (selected) => selected.id === item.id,
                );
                return (
                  <article
                    className={`gear-card ${isSelected ? "gear-card-selected" : ""}`}
                    key={item.id}
                  >
                    <div className={`gear-art gear-art-${item.color}`}>
                      {item.tag && (
                        <span className="gear-tag">
                          {index === 0 ? <span aria-hidden="true">✦</span> : null}
                          {item.tag}
                        </span>
                      )}
                      <div className="gear-art-shape">
                        <GearIcon name={item.icon} />
                      </div>
                      <span className="gear-art-index">
                        {String(index + 1).padStart(2, "0")}
                      </span>
                    </div>
                    <div className="gear-card-info">
                      <div className="gear-card-copy">
                        <span>{item.category}</span>
                        <h3>{item.name}</h3>
                        <p>{item.detail}</p>
                      </div>
                      <div className="gear-card-bottom">
                        <p>
                          <strong>LKR {currency.format(item.price)}</strong>
                          <span> / day</span>
                        </p>
                        <button
                          type="button"
                          className={`gear-add ${isSelected ? "added" : ""}`}
                          onClick={() => toggleGear(item)}
                          aria-label={`${isSelected ? "Remove" : "Add"} ${item.name} ${
                            isSelected ? "from" : "to"
                          } booking`}
                          aria-pressed={isSelected}
                        >
                          {isSelected ? "Added" : "Add to booking"}
                          <span aria-hidden="true">{isSelected ? "✓" : "+"}</span>
                        </button>
                      </div>
                    </div>
                  </article>
                );
              })}
              {visibleGear.length === 0 && (
                <div className="gear-empty">
                  <span aria-hidden="true">⌕</span>
                  <strong>No gear found</strong>
                  <p>Try another search or category.</p>
                </div>
              )}
            </div>
            <p className="catalog-disclaimer">
              Equipment, rental rates, and deposits are loaded from current WMS inventory.
            </p>
          </section>

          <aside className="request-panel" aria-labelledby="request-title">
            <div className="request-panel-heading">
              <div>
                <p className="service-overline">YOUR SELECTION</p>
                <h2 id="request-title">Booking details</h2>
              </div>
              <span className="selection-count">
                {String(selectedGear.length).padStart(2, "0")}
              </span>
            </div>

            <form className="request-form" onSubmit={submitRequest}>
              <div className="rental-dates">
                <label>
                  <span>Pick-up date</span>
                  <input
                    type="date"
                    min={minimumDate}
                    value={startDate}
                    onChange={(event) => {
                      const nextStartDate = event.target.value;
                      setStartDate(nextStartDate);
                      if (endDate && endDate <= nextStartDate) {
                        setEndDate("");
                      }
                      setBookingError("");
                      setCreatedBooking(null);
                    }}
                    required
                  />
                </label>
                <span className="date-arrow" aria-hidden="true">
                  →
                </span>
                <label>
                  <span>Return date</span>
                  <input
                    type="date"
                    min={startDate ? addOneDay(startDate) : minimumDate}
                    value={endDate}
                    onChange={(event) => {
                      setEndDate(event.target.value);
                      setBookingError("");
                      setCreatedBooking(null);
                    }}
                    required
                  />
                </label>
              </div>

              <div className="method-field">
                <label htmlFor="handover-method">How would you like your gear?</label>
                <select
                  id="handover-method"
                  value={handover}
                  onChange={(event) => {
                    setHandover(event.target.value);
                    setBookingError("");
                    setCreatedBooking(null);
                  }}
                >
                  <option value="ShopDelivery">Deliver to my address</option>
                  <option value="CustomerCollection">I’ll collect in store</option>
                </select>
              </div>

              <div className="method-field">
                <label htmlFor="return-method">And when you’re done?</label>
                <select
                  id="return-method"
                  value={returnMethod}
                  onChange={(event) => {
                    setReturnMethod(event.target.value);
                    setBookingError("");
                    setCreatedBooking(null);
                  }}
                >
                  <option value="ShopPickup">Arrange a collection</option>
                  <option value="CustomerReturn">I’ll return it in store</option>
                </select>
              </div>

              <fieldset
                className="payment-plan-field"
                disabled={!!createdBooking || isSubmitting || isPaying}
              >
                <legend>Choose how you’d like to pay</legend>
                <label className={`payment-plan-option ${paymentPlan === "OneStage" ? "selected" : ""}`}>
                  <input
                    type="radio"
                    name="payment-plan"
                    value="OneStage"
                    checked={paymentPlan === "OneStage"}
                    onChange={() => setPaymentPlan("OneStage")}
                  />
                  <span>
                    <strong>Pay in full</strong>
                    <small>Pay all rental charges at booking.</small>
                  </span>
                </label>
                <label className={`payment-plan-option ${paymentPlan === "TwoStage" ? "selected" : ""}`}>
                  <input
                    type="radio"
                    name="payment-plan"
                    value="TwoStage"
                    checked={paymentPlan === "TwoStage"}
                    onChange={() => setPaymentPlan("TwoStage")}
                  />
                  <span>
                    <strong>Split into two payments</strong>
                    <small>
                      Pay a 50% rental advance now and the remaining rental
                      balance at return. Deposits and delivery fees are due at
                      booking.
                    </small>
                  </span>
                </label>
              </fieldset>

              <div className="selected-list">
                <div className="selected-list-heading">
                  <span>Your kit</span>
                  {selectedGear.length > 0 && (
                    <button
                      type="button"
                      onClick={() => {
                        setSelectedGear([]);
                        setBookingError("");
                        setCreatedBooking(null);
                      }}
                    >
                      Clear all
                    </button>
                  )}
                </div>
                {selectedGear.length === 0 ? (
                  <div className="selection-empty">
                    <span className="selection-empty-icon" aria-hidden="true">
                      +
                    </span>
                    <span>
                      <strong>Your kit starts here</strong>
                      <small>Add something from the collection.</small>
                    </span>
                  </div>
                ) : (
                  <ul>
                    {selectedGear.map((item) => (
                      <li key={item.id}>
                        <span className={`selected-gear-icon gear-icon-${item.color}`}>
                          <GearIcon name={item.icon} />
                        </span>
                        <span className="selected-gear-name">
                          <strong>{item.name}</strong>
                          <small>LKR {currency.format(item.price)} / day</small>
                        </span>
                        <button
                          type="button"
                          aria-label={`Remove ${item.name}`}
                          onClick={() => toggleGear(item)}
                        >
                          ×
                        </button>
                      </li>
                    ))}
                  </ul>
                )}
              </div>

              <div className="price-breakdown">
                <div>
                  <span>Rental subtotal · {rentalDays} {rentalDays === 1 ? "day" : "days"}</span>
                  <strong>LKR {currency.format(total)}</strong>
                </div>
                <div>
                  <span>Refundable deposits</span>
                  <strong>LKR {currency.format(deposit)}</strong>
                </div>
                <div>
                  <span>Delivery &amp; collection</span>
                  <strong>LKR {currency.format(deliveryFee)}</strong>
                </div>
                <div className="price-total">
                  <span>
                    {paymentPlan === "OneStage"
                      ? "Rental paid in full at booking"
                      : "Due at booking"}
                  </span>
                  <strong>LKR {currency.format(amountDue)}</strong>
                </div>
                {paymentPlan === "TwoStage" && (
                  <div>
                    <span>Remaining rental balance at return</span>
                    <strong>LKR {currency.format(balanceDue)}</strong>
                  </div>
                )}
              </div>

              {bookingError && (
                <div className="request-notice request-notice-error" role="alert">
                  <strong>Booking could not be created</strong>
                  <span>{bookingError}</span>
                </div>
              )}
              {createdBooking && (
                <div className="request-notice" role="status">
                  <strong>Booking request created</strong>
                  <span>
                    Reference {createdBooking.bookingId} ·{" "}
                    {paymentStatus || createdBooking.status}
                  </span>
                </div>
              )}
              {paymentError && (
                <div className="request-notice request-notice-error" role="alert">
                  <strong>Payment needs attention</strong>
                  <span>{paymentError}</span>
                </div>
              )}
              {createdBooking?.bookingId && paymentError && (
                <button
                  className="request-submit"
                  type="button"
                  disabled={isPaying || !!payingBalanceId}
                  onClick={() =>
                    createdBooking.purpose === "RentalBalance"
                      ? startBalanceCheckout(createdBooking.bookingId)
                      : startCheckout(createdBooking.bookingId)
                  }
                >
                  {isPaying || payingBalanceId ? "Opening checkout…" : "Retry payment"}
                  {!isPaying && !payingBalanceId && <span aria-hidden="true">→</span>}
                </button>
              )}
              <button
                className="request-submit"
                type="submit"
                disabled={selectedGear.length === 0 || isSubmitting || isPaying || !!createdBooking}
              >
                {isSubmitting
                  ? "Creating booking…"
                  : isPaying
                    ? "Opening checkout…"
                  : createdBooking
                    ? "Booking created"
                    : "Create booking request"}
                {!isSubmitting && !isPaying && !createdBooking && (
                  <span aria-hidden="true">→</span>
                )}
              </button>
              <p className="request-footnote">
                {createdBooking
                  ? paymentStatus
                    ? "Payment status was checked with SwiftTrack"
                    : `Amount due at booking: LKR ${currency.format(createdBooking.totalDue ?? 0)}`
                  : "Booking requests are verified and priced by SwiftTrack"}
              </p>
            </form>
          </aside>
        </div>

        <section className="return-balance-panel" aria-labelledby="return-balance-title">
          <div>
            <p className="service-overline">TWO-STAGE BOOKINGS</p>
            <h2 id="return-balance-title">Pay your remaining balance</h2>
            <p>
              For split-payment bookings, the remaining rental balance becomes
              payable when the equipment is returned.
            </p>
          </div>
          {balanceError && (
            <p className="request-notice-error" role="alert">{balanceError}</p>
          )}
          {balanceBookings.length === 0 ? (
            <p className="balance-empty">
              No returned two-stage bookings have a balance due.
            </p>
          ) : (
            <ul className="return-balance-list">
              {balanceBookings.map(({ booking, balance }) => (
                <li key={booking.bookingId}>
                  <div>
                    <strong>Booking {booking.bookingId}</strong>
                    <span>{balance.message}</span>
                  </div>
                  <strong>
                    {balance.currency} {currency.format(balance.amountDue)}
                  </strong>
                  {balance.canPay && (
                    <button
                      className="request-submit"
                      type="button"
                      disabled={!!payingBalanceId}
                      onClick={() => startBalanceCheckout(booking.bookingId)}
                    >
                      {payingBalanceId === booking.bookingId
                        ? "Opening checkout…"
                        : "Pay balance"}
                      {payingBalanceId !== booking.bookingId && (
                        <span aria-hidden="true">→</span>
                      )}
                    </button>
                  )}
                </li>
              ))}
            </ul>
          )}
        </section>

        <footer className="service-footer">
          <span>Good gear. Good days.</span>
          <span>Have a question? <a href="mailto:hello@swifttrack.lk">We’re here to help.</a></span>
        </footer>
      </main>
    </div>
  );
}

export default BookingPage;
