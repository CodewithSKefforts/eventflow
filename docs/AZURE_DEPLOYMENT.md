# Azure Deployment Guide — EventFlow

This guide documents deploying **EventFlow** (ASP.NET Core Web API + React Vite frontend + SQLite) to **Azure App Service (Free F1)** using **GitHub Actions**.

## 1. Hosting Architecture

- **Target Service**: Azure App Service (Linux or Windows, Free F1 tier).
- **Combined Single-App Hosting**: During CI/CD deployment, the React production build (`web/dist`) is copied into the published ASP.NET Core `wwwroot/` folder so one App Service hosts both the API (`/api/*`, `/health`) and the React SPA (`/*` fallback to `index.html`).
- **Database Persistence (SQLite on Azure App Service)**:
  - On Azure App Service Linux, `/home` is backed by persistent Azure Storage across app restarts. Configure `ConnectionStrings__DefaultConnection="Data Source=/home/data/eventflow.db"`.
  - On Azure App Service Windows, `D:\home\data\eventflow.db` (`%HOME%\data\eventflow.db`) provides persistent storage across restarts.
  - Note: Free F1 supports single-instance hosting; SQLite is suitable for single-instance capstone scale. If scaling out to multiple instances in the future, migrate to Azure SQL Database.

## 2. Azure Resource Setup (One-Time)

1. Sign in to the Azure Portal under your personal student/free account.
2. Create a Resource Group (e.g., `rg-eventflow-capstone`).
3. Create an **App Service** (`app-eventflow-api-<unique>`) on **Free F1** plan with **.NET 8 (LTS)** runtime.
4. Enable **HTTPS Only** under **Settings → Configuration / TLS/SSL**.
5. Configure **Environment Variables / App Settings** in Azure App Service:
   - `ASPNETCORE_ENVIRONMENT`: `Production`
   - `ConnectionStrings__DefaultConnection`: `Data Source=/home/data/eventflow.db` (Linux) or `Data Source=D:\home\data\eventflow.db` (Windows)
   - `Jwt__Key`: `<strong-random-secret-at-least-32-chars>`
   - `Jwt__Issuer`: `EventFlow`
   - `Jwt__Audience`: `EventFlowUsers`
   - `Cors__AllowedOrigins__0`: `https://<your-app-name>.azurewebsites.net`
   - `Seed__SuperAdminEmail`: `admin@xyzevents.com`
   - `Seed__SuperAdminPassword`: `<strong-admin-password>`
   - `Auth__ExposeResetTokenInResponse`: `false` (or `true` only if demonstrating password reset without SMTP)
6. Download the **Publish Profile** from the App Service Overview page.

## 3. GitHub Repository Secrets

In your GitHub repository → **Settings → Secrets and variables → Actions**, add:

- `AZURE_WEBAPP_NAME`: Your Azure App Service name (e.g., `app-eventflow-api-demo`)
- `AZURE_WEBAPP_PUBLISH_PROFILE`: Full XML contents of the downloaded `.PublishSettings` file

## 4. Automated Deployment via GitHub Actions

Merging or pushing to `main` triggers `.github/workflows/deploy.yml`, which:

1. Restores, builds (Release), and runs all backend xUnit tests.
2. Builds the React Vite app (`web/dist`).
3. Publishes the ASP.NET Core Web API and copies `web/dist` into `publish/wwwroot`.
4. Deploys the package to Azure App Service using `azure/webapps-deploy@v3`.

## 5. Post-Deployment Verification Checklist

1. Open `https://<your-app-name>.azurewebsites.net/health` and confirm HTTP `200 OK` (`{"status":"Healthy"}`).
2. Open `https://<your-app-name>.azurewebsites.net/` and confirm the EventFlow React UI loads cleanly.
3. Log in with the configured Super Admin account and verify `Admin Users` and `Dashboard` work.
4. Register a Participant account, browse a Published event, book a seat, verify notifications, and capture screenshots for submission in `docs/screenshots/`.
