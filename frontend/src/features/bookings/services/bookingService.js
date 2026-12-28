import { apiRequest } from "../../../shared/services/apiClient";

export function createBooking(booking) {
  return apiRequest("/bookings", {
    method: "POST",
    body: JSON.stringify(booking),
  });
}

export function getMyBookings() {
  return apiRequest("/bookings");
}

export function getAvailableInventory() {
  return apiRequest("/bookings/inventory");
}

export function createPaymentCheckout(bookingId, plan = "TwoStage") {
  return apiRequest("/payments/checkout", {
    method: "POST",
    body: JSON.stringify({ bookingId, plan }),
  });
}

export function getBookingPayments(bookingId) {
  return apiRequest(`/payments/booking/${bookingId}`);
}

export function getBalanceCheckout(bookingId) {
  return apiRequest(`/payments/booking/${bookingId}/balance`);
}

export function createBalanceCheckout(bookingId) {
  return apiRequest(`/payments/booking/${bookingId}/balance`, {
    method: "POST",
  });
}
