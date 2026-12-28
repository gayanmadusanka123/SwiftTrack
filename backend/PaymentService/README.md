# PaymentService

PaymentService owns booking payment attempts, charge allocations, per-item security deposits, gateway events, refunds, and an SQL outbox for Kafka integration events. The booking client obtains amounts from BookingService; checkout requests never accept client-supplied totals or card data.

## Local development

1. Start the SQL Server and Kafka services defined in the repository's root `docker-compose.yml`.
2. Set `ConnectionStrings__PaymentServiceConnection` to the local SQL Server connection string. The service intentionally fails at startup if it is missing.
3. Start AuthService, BookingService, ApiGateway, and the frontend.
4. Run `dotnet ef database update` from this project directory, then run the service with the `http` profile (port 7080).
5. Use the booking page. Development checkout offers simulated success, failure, and cancellation; it does not collect card data or move money.

`appsettings.Development.json` contains a development-only webhook signing key. Replace it with an environment variable for local provider testing; never use it outside Development. Provider webhooks must send `X-Payment-Signature: sha256=<hex HMAC-SHA256>` over the exact raw request body. PaymentService validates the signature, payment reference, amount, currency, event ID, and checkout state before saving the payment and its outbox event.

At booking, customers choose between a one-stage plan (all rental charges, deposits, and delivery fees paid immediately) and a two-stage plan (50% of rental charges plus deposits and delivery fees at booking, remaining rental charges due when the equipment is returned). The selected plan is saved with the initial payment; the balance endpoint only allows returned two-stage bookings and does not accept a client-supplied amount.

Only the development sandbox adapter is implemented. `Program.cs` prevents running this service outside Development until a real provider adapter is registered and configured. Production deployment must supply that adapter and its signing secrets through a secret manager.

Financial refund and deposit-settlement endpoints require an AuthService `Admin` role. Security deposits are collected with the booking advance by default; this timing is controlled by `Payment:CollectDepositsAtBooking`.
