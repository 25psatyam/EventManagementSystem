# Architecture Notes — XYZ Events Management System

## 1. Layered Backend Architecture
The Web API separates HTTP transport, business logic, and data access:

- **Controllers (`Controllers/`)**: Thin HTTP endpoints inheriting `ApiControllerBase`, extracting `ClaimTypes.NameIdentifier` and roles from the validated JWT and mapping `ServiceResult<T>` into standard HTTP status codes (`200`, `201`, `400`, `401`, `403`, `404`, `409`).
- **Services (`Services/`)**: Core domain rules (`AuthService`, `JwtTokenService`, `EventService`, `BookingService`, `NotificationService`, `ReportService`) decoupled from EF Core through `IUnitOfWork`.
- **Repositories & Unit of Work (`Repositories/`)**: Generic `Repository<T>` plus specialised `EventRepository`, `BookingRepository`, and `NotificationRepository`, coordinated by `IUnitOfWork.SaveChangesAsync` so multi-entity state changes (e.g., cancelling a booking + promoting a waitlisted user + creating notifications) commit atomically.
- **Data & Identity (`Data/`, `Models/`)**: `AppDbContext` inherits `IdentityDbContext<ApplicationUser>` and uses SQL Server-safe `DeleteBehavior` rules (`Restrict` / `SetNull` on cross-paths) to avoid multiple cascade path errors.

## 2. Authentication & Role-Based Access Control (RBAC)
- ASP.NET Core Identity manages password hashing, email uniqueness, and password reset tokens.
- `JwtTokenService` issues HMAC-SHA256 signed JWTs embedding `NameIdentifier`, `Email`, `Name`, and `Role` claims.
- Public registration always assigns `Participant`. Only `Admin` users can change roles via `PATCH /api/users/{id}/role`.
- `Organiser` endpoints enforce resource ownership (`ev.OrganiserId == CurrentUserId`) unless the caller holds the `Admin` role.

## 3. Event Lifecycle & Booking/Waitlist State Machine
- **Event Status Lifecycle**: `Draft` → `Published` → `Completed` (or `Cancelled` from `Draft`/`Published`). Cancelling an event automatically cancels all active/waitlisted bookings and generates `CancellationAlert` notifications.
- **Booking & Waitlist**:
  - Bookings are accepted only when `Event.Status == Published` and `EndDateTime > UtcNow`.
  - Duplicate active/waitlisted bookings for the same `(EventId, ParticipantId)` return `409 Conflict`.
  - If `Confirmed + Attended < Capacity`, the booking is `Confirmed`. Otherwise it enters `Waitlisted` with `WaitlistPosition = N + 1`.
  - Cancelling a `Confirmed` booking on an active `Published` event automatically promotes the earliest waitlisted booking (`WaitlistPosition = 1`), re-numbers remaining waitlist entries, and queues a `WaitlistPromoted` notification.
  - Increasing event capacity during an update also auto-promotes waitlisted participants up to the newly available seats.

## 4. Key Engineering Decisions
- **Enum String Serialization & Storage**: Enums (`EventCategory`, `EventStatus`, `BookingStatus`, `NotificationType`) are stored as readable strings in SQL Server and serialized as strings in JSON (`JsonStringEnumConverter`) for clear Swagger docs and strongly typed React integration.
- **Configuration Hygiene**: `appsettings.json` keeps `Jwt:Key` empty so secrets are supplied via `appsettings.Development.json` locally and Azure App Settings / Key Vault in production.
- **Testability**: Business services accept `IUnitOfWork` and `INotificationService`, allowing fast deterministic unit tests against EF Core InMemory without needing a running SQL Server instance in CI.
