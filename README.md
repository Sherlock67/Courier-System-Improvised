# Courier Management System

A full-featured courier and parcel-delivery platform built with **ASP.NET Core 8**. It provides a server-rendered web application (MVC) for day-to-day operations and a companion **JWT-secured REST API**, sharing a common business and data-access layer. The system covers the complete parcel lifecycle — from a merchant creating a shipment, through pickup collection, to route-planned last-mile delivery with OTP, signature and proof-of-delivery capture.

---

## Table of contents

- [Features](#features)
- [Technology stack](#technology-stack)
- [Architecture](#architecture)
- [Solution structure](#solution-structure)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Demo accounts](#demo-accounts)
- [Roles &amp; permissions](#roles--permissions)
- [Modules](#modules)
- [REST API](#rest-api)
- [Project conventions](#project-conventions)
- [Troubleshooting](#troubleshooting)

---

## Features

- **Authentication & accounts** — cookie-based sign-in for the web app, JWT for the API, self-service registration (customer & merchant), password reset, profile management.
- **Role-based access control** — five roles (Admin, Branch Manager, Delivery Agent, Merchant, Customer) each with a tailored navigation and dashboard.
- **Order / parcel management** — customers book deliveries; merchants create parcels (single or bulk CSV/XLSX import) with categories, weight/dimensions, COD, and attached documents.
- **Barcode & QR labels** — every parcel gets a unique scannable tracking number rendered as a Code-128 barcode and QR code (printable label view).
- **Parcel tracking** — look up a parcel by tracking number and see its current status.
- **Address book** — customers save and manage reusable delivery addresses with a default.
- **Pickup management** — merchants request pickups; admins schedule and assign a rider; riders confirm collection; full pickup history.
- **Delivery management** — assign a delivery agent, plan an agent's route (ordered stops), OTP verification, recipient signature capture, proof-of-delivery photo, full **and partial** delivery confirmation, standardised failed-delivery reasons, and reattempt scheduling.
- **Dashboards & analytics** — role-specific dashboards with KPI tiles, 7-day trend charts and status breakdowns.
- **Activity log** — an audit trail of significant actions (orders, deliveries, pickups, security events) with IP attribution.
- **Cohesive design system** — an indigo/violet theme layered on Bootstrap 5, shared across every page (cards, tables, status pills, forms, dashboards).

---

## Technology stack

| Area | Technology |
|------|------------|
| Runtime | .NET 8 (`net8.0`) |
| Web app | ASP.NET Core MVC (Razor views), cookie authentication |
| API | ASP.NET Core Web API, JWT Bearer authentication, Swagger (Swashbuckle) |
| Data access | Entity Framework Core 8 (SQL Server **or** in-memory provider) |
| Barcodes / QR | ZXing.Net |
| Spreadsheet import | ClosedXML (.xlsx) |
| UI | Bootstrap 5 + a custom design system (`wwwroot/css/site.css`) |
| Auth tokens | `System.IdentityModel.Tokens.Jwt` |

---

## Architecture

The solution follows a layered architecture. Dependencies flow inward: presentation → business → data → entities.

```
┌─────────────────────┐     ┌─────────────────────┐
│   Courier.Web       │     │   Courier.api       │   Presentation
│   (MVC + Razor)     │     │   (REST + JWT)      │
└──────────┬──────────┘     └──────────┬──────────┘
           │                           │
           └────────────┬──────────────┘
                        ▼
             ┌─────────────────────┐
             │ Courier.BusinessLayer│               Business logic
             │  services, DTOs,     │               (IServiceCollection.AddBusinessServices)
             │  mapping, security   │
             └──────────┬──────────┘
                        ▼
             ┌─────────────────────┐
             │Courier.DataAccessLayer│              Persistence
             │ ApplicationDbContext │               (EF Core)
             └──────────┬──────────┘
                        ▼
             ┌─────────────────────┐
             │  Courier.Entities   │                Shared entity models
             └─────────────────────┘
```

- **Business services** return a lightweight `ServiceResult` / `ServiceResult<T>` wrapper (success flag, error message, error category) instead of throwing, so callers can map cleanly to HTTP responses.
- Both front ends reuse the **same** business services and `ApplicationDbContext`.
- Entity → DTO mapping lives in `Courier.BusinessLayer/Common/MappingExtensions.cs`.

---

## Solution structure

```
Courier.api.sln
├── Courier.Web/               ASP.NET Core MVC web application (primary UI)
│   ├── Controllers/           Account, Dashboard, Orders, Parcels, Pickup, Delivery, …
│   ├── Views/                 Razor views, grouped per controller + Shared/
│   ├── Models/                View models
│   ├── wwwroot/               Static assets (css/site.css design system, uploads/)
│   └── Program.cs             App bootstrap, DI, auth, DB selection + seeding
├── Courier.api/               REST API (JWT) with Swagger
│   └── Controllers/           Auth, Users, Merchant, Customer, Addresses, Profile, …
├── Courier.BusinessLayer/     Services, DTOs, security helpers, seeding
│   ├── Services/              OrderService, PickupService, DeliveryService, …
│   ├── Dtos/                  Request/response records
│   ├── Common/                MappingExtensions, ServiceResult
│   ├── Security/              Password hashing, JWT token service
│   └── DependencyInjection.cs AddBusinessServices() registration
├── Courier.DataAccessLayer/   EF Core DbContext + entity configuration
│   ├── Data/ApplicationDbContext.cs
│   └── Model/                 Entities: User, Order, Pickup, DeliveryAttempt, …
└── Courier.Entities/          Shared entity project
```

---

## Getting started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- (Optional) SQL Server / LocalDB — only if you want a persistent database. The app runs fully on an **in-memory** database with no external dependencies.

### 1. Clone

```bash
git clone <your-repo-url>
cd Courier-System-Improvised-master
```

### 2. Run the web app (in-memory, zero setup)

The fastest way to explore everything. Enable the in-memory database in
`Courier.Web/appsettings.Development.json`:

```json
{
  "UseInMemoryDatabase": true
}
```

Then run:

```bash
dotnet run --project Courier.Web
```

Browse to the HTTPS URL shown in the console (e.g. `https://localhost:7178`). On startup the app creates the schema in memory and seeds demo data, including one account per role. Sign in with any of the [demo accounts](#demo-accounts).

> **Note:** the in-memory database is recreated on every start — data does not persist between runs, and demo data is re-seeded each time.

### 3. Run against SQL Server (persistent)

Set `UseInMemoryDatabase` to `false` and point the connection string at your server in `Courier.Web/appsettings.json`:

```json
{
  "UseInMemoryDatabase": false,
  "ConnectionStrings": {
    "CourierWebConnectionString": "Server=(localdb)\\MSSQLLocalDB;Database=CourierMS;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False;"
  }
}
```

On first run against SQL Server the app ensures the roles, default parcel categories and an initial **Admin** account exist (`admin` / `Admin@12345`). It does **not** seed sample customers/merchants/orders.

### 4. Run the REST API (optional)

```bash
dotnet run --project Courier.api
```

Swagger UI is available at the API's root in Development. The API supports the same in-memory / SQL Server switch via its own `appsettings.json`.

---

## Configuration

Key settings (in each project's `appsettings.json` / `appsettings.Development.json`):

| Setting | Purpose |
|---------|---------|
| `UseInMemoryDatabase` | `true` = run on an in-memory store (no SQL Server needed); `false` = use SQL Server. |
| `ConnectionStrings:CourierWebConnectionString` | SQL Server connection string (used when `UseInMemoryDatabase` is `false`). |
| `Jwt:Key` / `Issuer` / `Audience` / `ExpiresInMinutes` | JWT signing/validation settings for the API. **Change `Jwt:Key` before any real deployment.** |

> ⚠️ **Security:** the checked-in `Jwt:Key` and demo passwords are for local development only. Replace them (and use user-secrets / environment variables) before deploying anywhere real.

---

## Demo accounts

Available only when running with `UseInMemoryDatabase: true` (seeded on startup). They are also listed on the sign-in page in demo mode.

| Role | Username | Password |
|------|----------|----------|
| Admin | `admin` | `Admin@12345` |
| Customer | `customer` | `Customer@12345` |
| Merchant | `merchant` | `Merchant@12345` |
| Delivery Agent (Rider) | `rider` | `Rider@12345` |

---

## Roles &amp; permissions

| Role | Can do |
|------|--------|
| **Admin** | Full administration: manage users & customers, parcel categories, activity logs; oversee all pickups and deliveries; assign agents; plan routes; schedule reattempts. |
| **Branch Manager** | Branch-level customer visibility. |
| **Delivery Agent (Rider)** | Work an assigned delivery route: OTP verify, capture signature/photo, confirm full/partial deliveries, report failures; confirm assigned pickups. |
| **Merchant** | Create and manage parcels (single & bulk), print labels, request pickups, manage business profile. |
| **Customer** | Book deliveries, view order history, track parcels, manage the address book. |

Access is enforced with `[Authorize(Roles = "…")]` on controllers/actions; unauthorized access redirects to an Access Denied page.

---

## Modules

- **Accounts & Auth** — `AccountController`, `ProfileController`, `AuthService`, `PasswordResetService`.
- **Users & Customers** — `UsersController`, `CustomersController` (admin user management, customer directory).
- **Merchants** — `MerchantController`, `MerchantService` (registration, approval, business profile).
- **Parcels / Orders** — `OrdersController` (customer booking), `ParcelsController` (merchant CRUD, bulk import, labels), `OrderService`, `ParcelImportService`, `BarcodeService`.
- **Address book** — `AddressBookController`, `CustomerService`.
- **Parcel categories** — `ParcelCategoriesController`, `ParcelCategoryService`.
- **Pickup management** — `PickupController`, `PickupService` (request → schedule → assign → confirm → history).
- **Delivery management** — `DeliveryController`, `DeliveryService` (assign agent, plan route, OTP, signature, POD photo, partial/failed delivery, reattempt; `DeliveryAttempt` audit records).
- **Tracking** — `TrackingController` (look up a parcel by tracking number).
- **Analytics** — `AnalyticsService`, `DashboardController` (role dashboards).
- **Activity log** — `ActivityLogsController`, `ActivityLogService`.

---

## REST API

`Courier.api` exposes a JWT-secured API mirroring the core domain. Controllers include:

- `AuthController` — obtain a JWT (login/refresh).
- `UsersController`, `MerchantController`, `CustomerController`, `AddressesController`, `ProfileController`, `PasswordController`, `ActivityLogsController`.

Authenticate by calling the auth endpoint, then send `Authorization: Bearer <token>` on subsequent requests. Explore all endpoints and schemas via **Swagger UI** in Development.

---

## Project conventions

- **Service results:** business methods return `ServiceResult` / `ServiceResult<T>` — check `.Success`, read `.Error` / `.ErrorType`, use `.Data`.
- **DTOs & mapping:** entities are never returned directly from services; map with the `ToDto()` extensions in `MappingExtensions.cs`.
- **Design system:** all styling derives from CSS custom properties in `wwwroot/css/site.css` (`--brand-1`, `--brand-grad`, `--radius`, status pill classes `sp-*`, etc.). Reuse existing classes (`form-header`, `status-pill`, `stat-tile`, `order-table`, `icon-btn`) rather than adding ad-hoc styles. Per-view CSS goes in an optional `@section Styles { … }` block.
- **File uploads:** binaries are written under `wwwroot/uploads/…` by the web layer; metadata rows (`ParcelDocument`) are persisted by the service layer.
- **Activity logging:** significant actions call `IActivityLogService.LogAsync(action, actorId, details, ip)`.

---

## Troubleshooting

| Symptom | Fix |
|---------|-----|
| Build fails with `MSB3021 / MSB3027 – file is locked` on `Courier.Web/bin/*.dll` | The app is already running (e.g. under Visual Studio). Stop it, then rebuild. |
| View/CSS changes don't appear | Razor runtime compilation is off — **rebuild** the project (a running instance serves the previously compiled views). Static CSS/JS changes only need a hard refresh. |
| Demo accounts missing / data reset | Expected with `UseInMemoryDatabase: true` — the store and seed data are recreated on each start. |
| `Failed to determine the https port for redirect` warning | Harmless when running HTTP-only; provide an HTTPS URL to silence it. |
| Can't reach SQL Server | Verify the connection string and that `UseInMemoryDatabase` is `false`; or switch to in-memory mode for a zero-dependency run. |

---

## License

Internal / educational project. Review and replace all development secrets (JWT key, demo passwords, connection strings) before any production use.
