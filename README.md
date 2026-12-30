
# SwiftTrack

## Run the backend services with Docker Compose

The Compose setup starts SQL Server, Kafka, AuthService, WMS, BookingService,
PaymentService, the API Gateway, and Kafka UI. On first start, each service
applies its EF Core migrations to its own database. Kafka topics are created
before the services start.

1. Copy `.env.example` to `.env`.
2. Replace the example passwords and webhook secret with local values. Set
   `AUTH_JWT_PRIVATE_KEY` to a Base64-encoded PKCS#8 RSA private key and
   `AUTH_JWT_PUBLIC_KEY` to the matching Base64-encoded SubjectPublicKeyInfo
   public key. For example, PowerShell can generate a pair with:

   ```powershell
   $rsa = [System.Security.Cryptography.RSA]::Create(2048)
   [Convert]::ToBase64String($rsa.ExportPkcs8PrivateKey())
   [Convert]::ToBase64String($rsa.ExportSubjectPublicKeyInfo())
   $rsa.Dispose()
   ```

   Keep `.env` local and do not commit it.
3. Start the stack from the repository root:

   ```powershell
   docker compose up --build
   ```

Useful local addresses:

| Service | Address |
| --- | --- |
| API Gateway | `http://localhost:5009` |
| SOAP Booking endpoint | `http://localhost:5009/BookingService.svc` |
| Booking WSDL | `http://localhost:5009/BookingService.svc?wsdl` |
| AuthService | `http://localhost:5162` |
| BookingService | `http://localhost:5293` |
| WMS | `http://localhost:5277` |
| PaymentService | `http://localhost:7080` |
| Kafka UI | `http://localhost:8070` |

The API Gateway routes REST requests under `/api/auth`, `/api/bookings`,
`/api/payments`, and `/api/wms`. It also forwards `/BookingService.svc` to the
BookingService SOAP endpoint. Service-to-service HTTP clients use Compose DNS
names internally; Kafka clients inside containers use `kafka:9092`, while
host-run development processes can use `localhost:9094`.

Kafka topics and event flow:

| Topic | Producer | Contract / consumers |
| --- | --- | --- |
| `swifttrack.booking.events` | BookingService outbox | Booking requested, confirmed, and cancelled JSON event records |
| `swifttrack.payment.succeeded` | PaymentService outbox | `EventId`, `BookingId`, `PaymentId`, `AmountPaid`; consumed by BookingService |
| `swifttrack.payment.failed` | PaymentService outbox | `EventId`, `BookingId`, `FailureReason`; consumed by BookingService |
| `swifttrack.payment.refunded` | PaymentService outbox | `EventId`, `BookingId`, `PaymentId`, `RefundId`, `AmountRefunded` |
| `swifttrack.wms.equipment.events` | WMS | Equipment lifecycle JSON events |
| `swifttrack.inventory.reservation-expired` | WMS outbox | `EventId`, `BookingId`; consumed by BookingService |

This Compose configuration is for local development: Kafka runs as a
single-broker cluster and PaymentService uses its development sandbox adapter.
