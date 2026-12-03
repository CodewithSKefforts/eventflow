# Azure Deployment Guide — EventFlow (Free F1 + GitHub Actions)

This guide explains how to deploy **EventFlow** (ASP.NET Core 8 Web API + React Vite SPA + SQLite) to **Microsoft Azure App Service (Free F1)** using **GitHub Actions**, satisfying the Capstone Azure deployment and CI/CD requirements.

## 1. Hosting Architecture

- **Target Service**: Azure App Service (**Free F1** pricing tier), **.NET 8 (LTS)** on **Linux** (recommended) or Windows.
- **Single-App Deployment**: `.github/workflows/deploy.yml` builds `web/dist` and copies it into `publish/wwwroot/` so one App Service hosts both:
  - Backend REST API (`/api/*` and `/health`)
  - Frontend React SPA (`/*`)
- **Persistent SQLite Storage**:
  - When deployed to Azure App Service (`WEBSITE_SITE_NAME` present), `Program.cs` automatically stores `eventflow.db` in persistent App Service storage (`/home/data/eventflow.db` on Linux, `%HOME%\data\eventflow.db` on Windows) unless overridden by `ConnectionStrings__DefaultConnection`.
  - `/home/data/` persists across app restarts and redeployments on single-instance Free F1 plans.

## 2. Step-by-Step Azure Portal Setup

1. Sign in to [https://portal.azure.com](https://portal.azure.com) with your personal Azure account.
2. Click **Create a resource** → **Web App**:
   - **Resource Group**: Create new, e.g. `rg-eventflow-capstone`
   - **Name**: Unique app name, e.g. `eventflow-xyzevents-<yourname>`
   - **Publish**: `Code`
   - **Runtime stack**: `.NET 8 (LTS)`
   - **Operating System**: `Linux`
   - **Pricing Plan**: Click **Explore pricing plans** → select **Free F1**
   - Click **Review + create** → **Create**.
3. Open your created Web App → **Settings** → **Configuration** → verify **HTTPS Only** is **On** (under TLS/SSL or General settings).
4. Open **Settings** → **Environment variables** → **App settings** → **+ Add** each variable below, then click **Apply**:

   | Name | Value | Notes |
   | --- | --- | --- |
   | `ASPNETCORE_ENVIRONMENT` | `Production` | Enables production security & HSTS |
   | `Jwt__Key` | `<your-random-secret-32-plus-chars>` | Strong JWT signing key (never commit to Git) |
   | `Jwt__Issuer` | `EventFlow` | Token issuer |
   | `Jwt__Audience` | `EventFlowUsers` | Token audience |
   | `Cors__AllowedOrigins__0` | `https://<your-app-name>.azurewebsites.net` | Your exact App Service URL |
   | `Seed__SuperAdminEmail` | `admin@xyzevents.com` | Initial Super Admin email |
   | `Seed__SuperAdminPassword` | `<strong-admin-password>` | Initial Super Admin password |
   | `Auth__ExposeResetTokenInResponse` | `true` | Optional: set `true` to demo password reset without SMTP, or `false` to hide tokens |

   *(Note: Use double underscores `__` in Azure Linux App Service settings instead of colons `:`.)*

5. On the Web App **Overview** page, click **Get publish profile** (or **Manage publish profile** → **Download publish profile**) to download the `.PublishSettings` XML file. (If Basic Auth is disabled, enable **SCM Basic Auth Publishing Credentials** under **Settings → Configuration → General settings** first.)

## 3. Configure GitHub Repository & Secrets

1. Create a repository under your personal GitHub account (e.g., `eventflow-capstone`).
2. Push your local `main` and `develop` branches:
   ```powershell
   git remote add origin https://github.com/<your-username>/eventflow-capstone.git
   git push -u origin main
   git push -u origin develop
   ```
3. In GitHub → **Settings** → **Secrets and variables** → **Actions** → **New repository secret**, add:
   - `AZURE_WEBAPP_NAME`: Your exact Azure Web App name (e.g. `eventflow-xyzevents-saurabh`)
   - `AZURE_WEBAPP_PUBLISH_PROFILE`: Paste the entire XML content of the downloaded `.PublishSettings` file.

## 4. Trigger Automated Deployment

- Push or merge a commit to `main` (or open **Actions** → **Deploy to Azure App Service** → **Run workflow**).
- The workflow restores, builds (Release), runs all xUnit tests, builds the React bundle, packages `publish/`, and deploys to Azure App Service.

## 5. Verify Live Deployment & Capture Assessment Screenshots

1. Open `https://<your-app-name>.azurewebsites.net/health` → confirm HTTP `200 OK` (`{"status":"Healthy","service":"EventFlow API","organisation":"XYZ Events Pvt Ltd",...}`).
2. Open `https://<your-app-name>.azurewebsites.net/` → confirm EventFlow loads and demo/seeded events appear.
3. Save screenshots in `docs/screenshots/` for your assessment submission:
   - Azure App Service Overview (showing Running status & URL)
   - Azure Environment Variables (with `Jwt__Key` values masked)
   - GitHub Actions green `CI — Build and Test` & `Deploy to Azure App Service` workflow runs
   - Browser showing `/health` returning `Healthy`
   - Browser showing live EventFlow pages (Browse Events, Booking, Dashboard)
