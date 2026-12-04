# EventFlow

**EventFlow** is a full-stack Event Management System built with **ASP.NET Core 8 Web API**, **Entity Framework Core (SQLite)**, **ASP.NET Identity + JWT**, and **React (Vite)**. It centralizes event publishing, participant registration, seat capacity control, waitlist management, notifications, and reporting.

## Live Links

- **Application**: [https://eventflow-saurabh-2026-dfb8g7gef0fxc0db.centralindia-01.azurewebsites.net](https://eventflow-saurabh-2026-dfb8g7gef0fxc0db.centralindia-01.azurewebsites.net)
- **Project Report**: [docs/PROJECT_REPORT.md](docs/PROJECT_REPORT.md)

## Features

- **Role-Based Access Control (JWT + ASP.NET Identity)**:
  - **Super Admin**: Manage users and roles, manage all events, and view organisation-wide dashboard totals and attendance reports.
  - **Event Organiser**: Create, edit, publish, cancel, and safely delete own events; view event participants; record attendance; and view own-event reports.
  - **Participant**: Register, log in, reset password, browse published events, book seats, join waitlists when full, cancel bookings, view booking history, and read notifications.
- **Transactional Capacity & Waitlist Control**:
  - Server-side capacity validation (`SeatsBooked <= Capacity`) inside database transactions.
  - Filtered unique database indexes prevent duplicate active bookings or duplicate active waitlist entries per user and event.
  - Cancelling a booking releases the seat and automatically promotes the earliest waitlisted participant in queue order with an in-app notification.
- **In-App Notifications & Reporting**:
  - Booking confirmations, waitlist join/promotion alerts, upcoming event reminders, and event cancellation alerts.
  - Role-filtered summary totals, per-event seat utilization tables, and attendance reports (`Pending`, `Attended`, `Absent`).
- **Accessible Static UI**:
  - React (Vite) single-page application using plain semantic HTML and plain CSS.

## Repository Structure

```text
.
├── api/                         # ASP.NET Core 8 Web API & xUnit Tests
│   ├── Controllers/             # HTTP endpoints (/api/*, /health)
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
├── docs/                        # Project report, TSD, architecture & deployment guides
├── .github/workflows/           # GitHub Actions CI & Azure deployment workflows
└── README.md
```

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/) and `npm`
- Git

## Local Setup & Running

### 1. Configure Environment Settings

Set your JWT signing key and initial Super Admin credentials via environment variables or local configuration (never commit production secrets):

- `Jwt__Key` (minimum 32 characters)
- `Seed__SuperAdminEmail`
- `Seed__SuperAdminPassword`

### 2. Start the ASP.NET Core Web API

```bash
cd api
dotnet restore
dotnet run
```

The API listens on `http://localhost:5000` (Swagger UI at `/swagger` in Development and health check at `/health`).

### 3. Start the React Frontend

```bash
cd web
npm install
npm run dev
```

Open `http://localhost:5173`. Vite proxies `/api` and `/health` requests to `http://localhost:5000`.

## Running Tests & Production Build

```bash
# Backend unit & integration tests
dotnet test api/EventFlow.sln -c Release

# Frontend production build
cd web
npm run build
```

## CI/CD & Azure Deployment

- **CI Pipeline** ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)): Runs on push and PR to `main`, `develop`, and `feature/*` — restores NuGet packages, builds `.NET` in `Release`, runs xUnit tests, and builds the React Vite app.
- **Deployment Pipeline** ([`.github/workflows/deploy.yml`](.github/workflows/deploy.yml)): On push to `main`, tests the backend, packages `web/dist` into `wwwroot/`, and deploys to **Azure App Service (Free F1)** using `AZURE_WEBAPP_NAME` and `AZURE_WEBAPP_PUBLISH_PROFILE` GitHub Secrets.

## Documentation

- [Project Report](docs/PROJECT_REPORT.md)
- [Architecture Notes](docs/ARCHITECTURE.md)
- [Azure Deployment Guide](docs/AZURE_DEPLOYMENT.md)
- [Demo Walkthrough](docs/DEMO_WALKTHROUGH.md)
