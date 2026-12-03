# EventFlow Architecture Notes

## 1. Overview

**EventFlow** is an Event Management System built for **XYZ Events Pvt Ltd** to replace manual Excel sheets, emails, and Teams messages with a centralized, role-based web platform.

The repository uses a clean two-part layout:

- `api/` — ASP.NET Core Web API (.NET 8) using layered Clean Architecture principles (`Models`, `Data`, `DTOs`, `Services`, `Controllers`, and `Tests`).
- `web/` — React (Vite) single-page application using plain semantic HTML and plain CSS without external UI component libraries or animation frameworks.

## 2. Backend Layers (`api/`)

| Layer | Folder | Responsibility |
| --- | --- | --- |
| Domain Models | `api/Models/` | Entities (`ApplicationUser`, `Event`, `Booking`, `WaitlistEntry`, `Notification`) and enums (`UserRole`, `EventStatus`, `BookingStatus`, `AttendanceStatus`, `WaitlistStatus`, `NotificationType`). |
| Data Access | `api/Data/` | `AppDbContext` (EF Core + ASP.NET Identity + SQLite configurations, filtered unique indexes, and foreign keys) and `SeedData` (Super Admin and optional demo seeding). |
| Contracts / DTOs | `api/DTOs/` | Explicit request and response types with DataAnnotations validation; never exposes password hashes or internal security tokens. |
| Business Services | `api/Services/` | `AuthService`, `EventService`, `BookingService`, `NotificationService`, `ReportService`, and `UserService` encapsulating business rules, ownership checks, and transactional capacity logic. |
| Presentation / API | `api/Controllers/` | Thin HTTP controllers (`AuthController`, `MeController`, `EventsController`, `BookingsController`, `UsersController`, `ReportsController`, `NotificationsController`, `HealthController`). |
| Unit Tests | `api/Tests/` | xUnit tests covering authentication, role authorization, event lifecycle, transactional booking capacity, duplicate booking rejection, waitlist auto-promotion, cancellation, and reporting. |

## 3. Authentication & Role-Based Authorization

- **ASP.NET Identity** stores user accounts with salted password hashes (`PasswordHasher`).
- **JWT Bearer Authentication** issues signed tokens containing `sub`, `email`, `name`, and `role` claims (`SuperAdmin`, `Organiser`, `Participant`).
- **Public Registration** (`POST /api/auth/register`) always assigns the `Participant` role; privileged roles can only be assigned by a `SuperAdmin`.
- **Resource Ownership Enforcement**:
  - `EventService` verifies `event.OrganiserId == currentUserId` for `Organiser` updates, publishes, cancellations, deletes, and participant views, while allowing `SuperAdmin` across all events.
  - `BookingService` verifies booking ownership (`booking.UserId == currentUserId`), event ownership, or `SuperAdmin` before cancellation.

## 4. Transactional Capacity & Waitlist Design

To guarantee that `SeatsBooked` never exceeds `Capacity` and never becomes negative:

1. Booking and cancellation mutations acquire an in-process write semaphore and open a database transaction (`IsolationLevel.Serializable`) on SQLite.
2. Duplicate active bookings are blocked by both service validation and a filtered unique database index on `(EventId, UserId)` where `Status = Active`.
3. When a `Published` event has `SeatsBooked < Capacity`, an `Active` booking is inserted, `SeatsBooked` is incremented atomically, and a `BookingConfirmation` notification is created.
4. When a `Published` event is full (`SeatsBooked >= Capacity`), the participant is placed onto `WaitlistEntry` (`Status = Waiting`) if not already waitlisted, and receives a `WaitlistJoined` notification.
5. On booking cancellation, `Booking.Status` becomes `Cancelled`, `CancelledAt` is recorded, and `SeatsBooked` is decremented. The earliest `Waiting` entry (by `CreatedAt`) is automatically promoted to an `Active` booking, `SeatsBooked` is incremented back, and a `WaitlistPromoted` notification is generated within the same transaction.

## 5. Password Reset Flow

Because external SMTP is not required in the baseline specification:

- `POST /api/auth/forgot-password` generates a genuine ASP.NET Identity password reset token via `UserManager.GeneratePasswordResetTokenAsync`.
- When running in controlled demo/development mode (or when SMTP is not configured), the API returns a non-sensitive confirmation response containing the single-use reset token only when `Auth:ExposeResetTokenInResponse` is explicitly enabled in configuration, allowing end-to-end verification of `POST /api/auth/reset-password` without exposing passwords.

## 6. Deployment & Static Frontend Hosting

In production (Azure App Service Free F1), the React production bundle (`web/dist`) can be served directly by the ASP.NET Core API (`wwwroot/`) or hosted separately on Azure Static Web Apps with `CORS` restricted to the configured frontend origin. Both configurations are documented in [AZURE_DEPLOYMENT.md](./AZURE_DEPLOYMENT.md).
