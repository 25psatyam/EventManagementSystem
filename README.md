# XYZ Events — Event Management System (.NET 8 + React + SQL Server)

A full-stack Event Management Platform built for **XYZ Events Pvt Ltd** to replace manual Excel/email registrations with role-based event creation, automated seat capacity & waitlist management, notifications, and attendance reporting.

---

## Key Features & Roles

### 1. Super Admin (`Admin`)
- Manage users, assign/update roles (`Admin`, `Organiser`, `Participant`), and activate/deactivate accounts (`/api/users`)
- Full access to all events, bookings, attendance check-ins, and platform-wide dashboard & attendance reports

### 2. Event Organiser (`Organiser`)
- Create, edit, publish, complete, or cancel events (`Draft` → `Published` → `Completed` / `Cancelled`)
- Categorise events (`Conference`, `Training`, `Workshop`, `Webinar`, `Hackathon`, `Cultural`, `Other`)
- Track live seat capacity and waitlist counts
- Manage participant bookings, mark attendance check-in, and broadcast event reminders
- View organiser-scoped dashboard metrics & attendance percentage reports

### 3. Participant (`Participant`)
- Register, login, update profile, change password, and reset forgotten password
- Browse published events by search keyword, category, and upcoming status
- Book seats (`Confirmed` when capacity is available, or automatic FIFO `Waitlisted` with position tracking when full)
- Cancel bookings (automatically promotes the next waitlisted participant and re-indexes remaining waitlist positions)
- View booking history and in-app notifications (confirmations, waitlist updates, reminders, cancellation alerts)

---

## Tech Stack

- **Backend**: ASP.NET Core 8 Web API, Entity Framework Core 8, ASP.NET Core Identity, JWT Bearer Auth, Swagger/OpenAPI
- **Architecture**: Layered Clean Structure (`Models` → `Data` → `Repositories + Unit of Work` → `Services` → `Controllers`), DTO separation, `ServiceResult<T>` domain error mapping
- **Database**: SQL Server / SQL Server Express (`local`) & Azure SQL (`cloud`)
- **Frontend**: React 18, TypeScript, Vite, Tailwind CSS, React Router, Lucide Icons
- **Testing**: xUnit + EF Core InMemory (`tests/EventManagementSystem.Tests`)
- **CI/CD**: GitHub Actions (`.github/workflows/ci.yml` & `.github/workflows/deploy-azure.yml`)

---

## Repository Structure

```text
EventManagementSystem-master/
├── .github/workflows/
│   ├── ci.yml                     # Restore, Release build, unit tests, coverage, frontend build
│   └── deploy-azure.yml           # Azure App Service deployment workflow
├── docs/
│   └── architecture.md            # Detailed architecture notes & data/booking lifecycle
├── EventManagementSystem/
│   ├── Common/                    # ServiceResult<T> & error types
│   ├── Controllers/               # Auth, Users, Events, Bookings, Notifications, Reports, Health
│   ├── Data/                      # AppDbContext, AppDbContextFactory, DbSeeder, EF Migrations
│   ├── DTOs/                      # Request/response contracts
│   ├── Models/                    # ApplicationUser, Event, Booking, Notification, Enums
│   ├── Repositories/              # Generic Repository, domain repositories, UnitOfWork
│   ├── Services/                  # Business logic & JWT token generation
│   ├── Program.cs
│   └── appsettings.json
├── frontend/                      # React + Vite + TypeScript + Tailwind SPA
├── tests/
│   └── EventManagementSystem.Tests/
└── EventManagementSystem.sln
```

---

## Local Setup & End-to-End Demo

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server / SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads) (`.\SQLEXPRESS`)
- [Node.js 20+](https://nodejs.org/)

### 1. Apply Database Migration & Start the API
```powershell
cd EventManagementSystem-master
dotnet tool restore
cd EventManagementSystem
dotnet tool run dotnet-ef database update
dotnet run
```
- The API starts on `http://localhost:5031` (Swagger UI at `http://localhost:5031/swagger`).
- On startup, `DbSeeder` automatically creates the `Admin`, `Organiser`, and `Participant` roles and seeds the development Admin account configured in `appsettings.Development.json` (`admin@xyzevents.local` / `Admin@12345`).
- Check API & database health anytime at `GET /api/health`.

### 2. Start the React Frontend
```powershell
cd frontend
npm install
npm run dev
```
- Open `http://localhost:5173`. Vite proxies `/api` requests automatically to `http://localhost:5031`.

### 3. End-to-End Demo Flow
1. **Register & Login**: Register a new Participant account on `/register` (auto-issues JWT and signs in).
2. **Admin Role Promotion (Optional)**: Sign in as Admin (`admin@xyzevents.local` / `Admin@12345`) → go to **Users & Roles** → promote an Organiser.
3. **Create & Publish Event**: As Organiser/Admin, go to **Manage Events** → create a Workshop with Capacity `1` and publish it.
4. **Browse & Book + Waitlist Demo**:
   - Book as Participant A → status is **Confirmed**.
   - Book as Participant B → status is **Waitlisted (#1)**.
   - Cancel Participant A's booking in **My Bookings** → Participant B is automatically promoted to **Confirmed** and receives a `WaitlistPromoted` notification.
5. **Check-in & Reports**: Mark Participant B as **Attended** in Event Bookings → inspect **Reports** for live utilization and attendance rate %.

---

## Running Unit Tests
```powershell
dotnet test EventManagementSystem.sln --configuration Release --verbosity normal
```

---

## Azure Deployment Guide

1. **Provision Azure Resources**:
   - Create an **Azure SQL Database** (and server firewall rule / Managed Identity access).
   - Create an **Azure App Service** (`.NET 8` runtime) with a **Staging** deployment slot if demonstrating zero-downtime swaps.
   - Optionally host the `frontend/dist` build on **Azure Static Web Apps** or serve it with `CORS` configured via `Cors__AllowedOrigins__0`.
2. **Configure App Settings / Secrets (Never commit secrets to Git)**:
   - `ConnectionStrings__DefaultConnection` → Azure SQL connection string (or Key Vault reference)
   - `Jwt__Key` → 32+ character cryptographically random secret
   - `Jwt__Issuer` / `Jwt__Audience` → your production identifiers
   - `Cors__AllowedOrigins__0` → frontend origin URL
   - `SeedAdmin__Email` / `SeedAdmin__Password` → initial admin credentials (remove or rotate after first boot)
3. **CI/CD via GitHub Actions**:
   - Add `AZURE_WEBAPP_NAME` and `AZURE_WEBAPP_PUBLISH_PROFILE` to GitHub Repository Secrets to enable `.github/workflows/deploy-azure.yml` on `main`.
4. **Verify Health**:
   - Hit `https://<your-app>.azurewebsites.net/api/health` (`Healthy` + `Connected`).

---

## Architecture Notes
See [docs/architecture.md](docs/architecture.md) for layered design decisions, database schema relationships, JWT RBAC flow, and waitlist state transitions.
