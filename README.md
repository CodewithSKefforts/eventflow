# EventFlow — XYZ Events Pvt Ltd

**EventFlow** is a full-stack Event Management System built as an individual .NET Full Stack Capstone project for **XYZ Events Pvt Ltd** to replace manual Excel sheets, emails, and Microsoft Teams event coordination with a centralized, role-based web application.

## Key Features

- **Role-Based Access Control (JWT + ASP.NET Identity)**:
  - **Super Admin**: Manage users and roles, manage all events, view organisation-wide dashboard totals and attendance reports.
  - **Event Organiser**: Create, edit, publish, cancel, and safely delete own events; view event participants; record attendance; view own-event reports.
  - **Participant**: Register, log in, reset password, browse published events, book seats, join waitlists when full, cancel bookings, view booking history, and read notifications.
- **Transactional Capacity & Waitlist Control**:
  - Server-side capacity validation (`SeatsBooked <= Capacity`) inside database transactions.
  - Filtered unique indexes prevent duplicate active bookings or duplicate active waitlist entries per user/event.
  - Cancelling a booking releases the seat and **automatically promotes** the earliest waitlisted participant in queue order with an in-app notification.
- **In-App Notifications**:
  - Booking confirmations, waitlist join/promotion alerts, upcoming event reminders, and event cancellation alerts.
- **Dashboard & Attendance Reports**:
  - Role-filtered summary totals, per-event seat utilization tables, and participant attendance reports (`Pending`, `Attended`, `Absent`).
- **Simple, Static, Accessible Frontend**:
  - React (Vite) with plain semantic HTML and plain CSS (no UI component libraries, no animations).

## Repository Structure

```text
.
├── api/                         # ASP.NET Core 8 Web API & xUnit Tests
│   ├── Controllers/             # Thin HTTP endpoints (/api/*, /health)
│   ├── Data/                    # AppDbContext (EF Core + SQLite) & SeedData
│   ├── DTOs/                    # Request/response contracts
│   ├── Models/                  # Domain entities & enums
│   ├── Services/                # Business rules, auth, booking, waitlist, reports
│   └── Tests/                   # xUnit unit & integration tests
├── web/                         # React (Vite) Single-Page Application
│   └── src/
│       ├── components/          # Layout, ProtectedRoute, StatusBadge
│       ├── pages/               # Role-based pages
│       └── services/            # API client & auth session context
├── docs/                        # TSD, architecture notes, Azure & demo guides
├── .github/workflows/           # GitHub Actions CI & Azure deployment workflows
└── README.md
```

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/) and `npm`
- Git

## Local Setup & Running

### 1. Start the ASP.NET Core Web API

```bash
cd api
dotnet restore
dotnet run
```

The API listens on `http://localhost:5000` (with Swagger UI at `http://localhost:5000/swagger` and health check at `http://localhost:5000/health`).

On first startup in Development, `SeedData` initializes the SQLite database (`eventflow.dev.db`), creates the three roles, and seeds demo accounts and sample events:

| Role | Email | Default Password (Dev Seed) |
| --- | --- | --- |
| SuperAdmin | `admin@xyzevents.com` | `Admin@12345!` |
| Organiser | `organiser@xyzevents.com` | `Organiser@123!` |
| Participant | `participant@xyzevents.com` | `Participant@123!` |

> Override default seed passwords and JWT keys in production using environment variables (`Jwt__Key`, `Seed__SuperAdminPassword`). Never commit production secrets.

### 2. Start the React Frontend

```bash
cd web
npm install
npm run dev
```

Open `http://localhost:5173`. Vite proxies `/api` and `/health` requests to `http://localhost:5000`.

## Running Tests

### Backend Unit & Integration Tests

```bash
dotnet test api/EventFlow.sln -c Release
```

Tests verify:
- Public registration assigns `Participant` role only (`TC-01`)
- Unauthorized / forbidden role and ownership checks (`TC-02`, `TC-09`, `TC-10`)
- Event Draft/Published/Cancelled lifecycle and deletion protection (`TC-03`, `TC-04`, `TC-11`)
- Transactional booking capacity, duplicate prevention, concurrent bookings, cancellation, and FIFO waitlist auto-promotion (`TC-05`–`TC-08`)
- Dashboard report totals (`TC-12`) and controlled password reset flow

### Frontend Production Build

```bash
cd web
npm run build
```

## CI/CD & Azure Deployment

- **CI Pipeline** ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)): Runs on every push and PR to `main`, `develop`, and `feature/*` — restores NuGet packages, builds `.NET` in `Release`, runs xUnit tests, and builds the React Vite app.
- **Deployment Pipeline** ([`.github/workflows/deploy.yml`](.github/workflows/deploy.yml)): On merge/push to `main`, tests the backend, builds the frontend into `wwwroot/`, and deploys to **Azure App Service (Free F1)** when `AZURE_WEBAPP_NAME` and `AZURE_WEBAPP_PUBLISH_PROFILE` GitHub Secrets are configured.

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), [docs/AZURE_DEPLOYMENT.md](docs/AZURE_DEPLOYMENT.md), and [docs/DEMO_WALKTHROUGH.md](docs/DEMO_WALKTHROUGH.md) for full details.
