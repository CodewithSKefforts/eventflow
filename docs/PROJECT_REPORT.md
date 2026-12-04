# EventFlow — Capstone Project Report

| Item | Details |
| --- | --- |
| **Project Name** | EventFlow (Event Management System) |
| **Project Type** | Individual .NET Full Stack Capstone Project |
| **Author / Owner** | Saurabh Kumar (`CodewithSKefforts`) |
| **GitHub Repository** | [https://github.com/CodewithSKefforts/eventflow](https://github.com/CodewithSKefforts/eventflow) |
| **Live Azure URL** | [https://eventflow-saurabh-2026-dfb8g7gef0fxc0db.centralindia-01.azurewebsites.net](https://eventflow-saurabh-2026-dfb8g7gef0fxc0db.centralindia-01.azurewebsites.net) |
| **Health Endpoint** | `/health` (returns HTTP `200 OK`) |

---

## 1. Executive Summary & Problem Statement

Traditional event coordination using spreadsheets (Excel), emails, and chat tools (Microsoft Teams) introduces operational failures as event volume grows:
- **Duplicate registrations** for the same participant and event.
- **No reliable seat/capacity control**, leading to overbooking.
- **No secure authentication or role separation**, allowing unauthorized data changes.
- **Difficulty tracking participants, attendance, and generating reports**.

**EventFlow** solves these issues with a centralized, full-stack web application built on **ASP.NET Core 8 Web API**, **Entity Framework Core (SQLite)**, **ASP.NET Identity + JWT**, and **React (Vite)**, automated with **GitHub Actions** and deployed on **Microsoft Azure App Service (Free F1)**.

---

## 2. Technology Stack

| Layer | Technology | Purpose |
| --- | --- | --- |
| **Backend API** | ASP.NET Core 8 (`net8.0`), C# | RESTful API, business logic, role & ownership enforcement |
| **Authentication** | ASP.NET Identity + JWT Bearer | Salted password hashing, token issuance, role claims |
| **Data Access** | Entity Framework Core 8 + SQLite | Relational ORM, transactions, filtered unique indexes, check constraints |
| **Frontend** | React 18 (Vite), Plain HTML & CSS | Static, accessible, responsive SPA with zero UI/animation libraries |
| **Testing** | xUnit + `WebApplicationFactory` | Unit tests (concurrency, capacity, waitlist) & HTTP integration tests |
| **CI/CD** | GitHub Actions | Automated restore, Release build, unit tests, React build, Azure deploy |
| **Cloud Hosting** | Microsoft Azure App Service (Free F1) | Hosts combined API + SPA (`wwwroot/`) on Azure's .NET 10 runtime host |

---

## 3. System Architecture & Repository Structure

The backend follows a layered architecture separating HTTP handling from business rules and persistence:

```text
.
├── api/
│   ├── Controllers/      # Thin HTTP endpoints (/api/auth, /api/events, /api/bookings, /api/users, /api/reports, /api/notifications, /health)
│   ├── DTOs/             # Validated request/response contracts (no password hashes exposed)
│   ├── Models/           # Domain entities (ApplicationUser, Event, Booking, WaitlistEntry, Notification) & enums
│   ├── Data/             # AppDbContext (EF Core + Identity + SQLite constraints) & SeedData
│   ├── Services/         # AuthService, EventService, BookingService, NotificationService, ReportService, UserService
│   └── Tests/            # xUnit unit & integration tests (EventFlow.Tests)
├── web/
│   └── src/
│       ├── components/   # Layout, ProtectedRoute, StatusBadge
│       ├── pages/        # Role-based pages (Browse, Details, My Bookings, Organiser Events, Participants, Dashboard, Admin Users, Profile, Notifications)
│       └── services/     # apiClient.js & authContext.jsx
├── docs/                 # TSD, Architecture, Azure Deployment, Demo Walkthrough, Project Report
└── .github/workflows/    # ci.yml (Build & Test) and deploy.yml (Azure App Service CD)
```

---

## 4. Roles & Access Control Matrix

Authorization is enforced on the **server** via `[Authorize(Roles = ...)]` and resource-ownership checks in the service layer:

| Capability | Super Admin | Event Organiser | Participant |
| --- | --- | --- | --- |
| Self-register (creates `Participant` only) | — | — | Yes |
| Login & JWT issuance | Yes | Yes | Yes |
| Create / Edit / Publish / Cancel / Delete events | Any event | Own events only | No (`403`) |
| Browse `Published` events & view details | Yes | Yes | Yes |
| Book seat / Join waitlist / Cancel own booking | — | — | Yes |
| View event participants & mark attendance | All events | Own events only | No (`403`) |
| View dashboard & attendance reports | Organisation-wide | Own events only | No (`403`) |
| Manage users & assign roles | Yes | No (`403`) | No (`403`) |

---

## 5. Database Design & Capacity Invariants

Key entities in `AppDbContext`:
- **`ApplicationUser`**: Extends `IdentityUser<Guid>` with `Name` and `Role` (`SuperAdmin`, `Organiser`, `Participant`).
- **`Event`**: `Title`, `Description`, `Category`, `Date`, `Venue`, `Capacity` (`>= 1`), `SeatsBooked` (`0 <= SeatsBooked <= Capacity`), `Status` (`Draft`, `Published`, `Cancelled`), `OrganiserId`.
- **`Booking`**: `EventId`, `UserId`, `Status` (`Active`, `Cancelled`), `AttendanceStatus` (`Pending`, `Attended`, `Absent`), `CreatedAt`, `CancelledAt`.
- **`WaitlistEntry`**: `EventId`, `UserId`, `Status` (`Waiting`, `Promoted`, `Cancelled`), `CreatedAt`.
- **`Notification`**: `UserId`, `EventId`, `BookingId`, `Type` (`BookingConfirmation`, `EventReminder`, `EventCancellation`, `WaitlistJoined`, `WaitlistPromoted`), `Message`, `CreatedAt`, `ReadAt`.

**Database-Level Guarantees**:
- Check constraints: `Capacity >= 1` and `SeatsBooked >= 0 AND SeatsBooked <= Capacity`.
- Filtered unique indexes: `(EventId, UserId)` where `Status = 'Active'` on `Bookings`, and `(EventId, UserId)` where `Status = 'Waiting'` on `WaitlistEntries`.

---

## 6. Core Business Workflows

1. **Booking & Capacity Control**:
   - `BookingService` serializes write mutations with `DatabaseWriteLock` and a `Serializable` database transaction.
   - Rejects `Draft` or `Cancelled` events (`400`) and duplicate active bookings (`409`).
   - If `SeatsBooked < Capacity`, creates an `Active` booking, increments `SeatsBooked`, and generates a `BookingConfirmation` notification.
   - If full, adds the participant to `WaitlistEntries` (`Waiting`) and generates a `WaitlistJoined` notification.
2. **Cancellation & FIFO Waitlist Auto-Promotion**:
   - Cancelling an `Active` booking sets `Status = Cancelled`, records `CancelledAt`, and decrements `SeatsBooked`.
   - Within the same transaction, the earliest `Waiting` entry (by `CreatedAt`) is promoted to an `Active` booking, `SeatsBooked` is incremented, and a `WaitlistPromoted` notification is created.
3. **In-App Notifications & Password Reset**:
   - Upcoming `Published` events within 7 days automatically generate `EventReminder` notifications.
   - Cancelling an event notifies all active booked and waitlisted participants (`EventCancellation`).
   - Password reset uses ASP.NET Identity reset tokens (`POST /api/auth/forgot-password` and `POST /api/auth/reset-password`).

---

## 7. Testing & Verification

All automated tests and production builds pass:
- **Backend (`dotnet test api/EventFlow.sln -c Release`)**: **8 passed, 0 failed, 0 skipped**:
  - `BookingServiceTests`: Seat booking & confirmation notification, duplicate booking rejection, draft rejection, cancellation with FIFO waitlist auto-promotion, concurrent `Task.WhenAll` bookings respecting `Capacity`, and delete protection for events with active bookings.
  - `ApiIntegrationTests`: `/health` check, public registration role enforcement, `403 Forbidden` role/ownership checks, full event lifecycle, booking/cancellation, dashboard summary totals, and password reset flow.
- **Frontend (`npm run build` in `web/`)**: Vite production bundle builds cleanly (`dist/`).

---

## 8. CI/CD & Microsoft Azure Deployment

- **CI (`.github/workflows/ci.yml`)**: Runs on every push and PR to `main`, `develop`, and `feature/*` — restores NuGet packages, builds `.NET` in `Release`, runs xUnit tests, and builds the React Vite app.
- **CD (`.github/workflows/deploy.yml`)**: On push to `main`, runs tests, builds `web/dist` into `publish/wwwroot/`, and deploys to **Azure App Service (Free F1)** using `AZURE_WEBAPP_NAME` and `AZURE_WEBAPP_PUBLISH_PROFILE` GitHub Secrets.
- **Azure Configuration**:
  - Uses `UseForwardedHeaders()` for HTTPS behind Azure's reverse proxy.
  - Automatically stores SQLite at `/home/data/eventflow.db` when `WEBSITE_SITE_NAME` is present so data persists across deployments.
  - Secrets (`Jwt__Key`, `Seed__SuperAdminPassword`, `Cors__AllowedOrigins__0`) are stored in Azure App Service Environment Variables, never in source control.
