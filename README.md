# ClaimFlow

ClaimFlow is a web-based insurance claims management system for **claimants**, **claims officers** and **managers**.
Claimants submit motor/property claims and upload documents; officers pick up claims, review them, request
additional information and make decisions; managers monitor outstanding claims, team workload and estimated
liability exposure.

It is a **modular monolith**: one ASP.NET Core Web API, one Angular SPA, one PostgreSQL database.

Supporting documents:
- [AI working journal](docs/AI_WORKING_JOURNAL.md) � running log of the AI-assisted build.
- [Architecture decisions](docs/DECISIONS.md) � brief ADRs and known gaps.

---

## Architecture

```
ClaimFlow/
├── backend/
│   ├── ClaimFlow.sln
│   ├── ClaimFlow.Api/           # ASP.NET Core 8 Web API (modular monolith)
│   │   ├── Controllers/         # HTTP endpoints (thin)
│   │   ├── Models/Entities/     # EF Core entities + enums + status rules
│   │   ├── Models/DTOs/         # API request/response contracts
│   │   ├── Services/            # Business logic (claims, documents, reporting)
│   │   ├── Interfaces/          # Service interfaces
│   │   ├── Data/                # AppDbContext, migrations, seeder
│   │   ├── Middleware/          # Consistent error handling
│   │   ├── Storage/             # Local file storage + file signature validation
│   │   └── Messaging/           # Kafka event publisher (optional)
│   └── ClaimFlow.Tests/         # xUnit tests (status rules + service workflow)
└── frontend/                    # Angular 18 standalone SPA
    └── src/app/
        ├── core/                # services, auth store, guards, interceptor, models
        ├── features/            # auth, claimant, officer, manager, claims
        └── shared/              # reusable components and pipes
```

### Technology

| Layer     | Technology |
|-----------|------------|
| Backend   | C# 12, ASP.NET Core 8 Web API, Entity Framework Core 8, ASP.NET Core Identity, JWT, OpenAPI (Scalar UI) |
| Database  | PostgreSQL 16/17, EF Core migrations, seed data |
| Frontend  | Angular 18 (standalone components, signals), TypeScript, Reactive Forms, Angular Router, HttpClient/RxJS |
| Messaging | Apache Kafka via Confluent.Kafka (optional; the app runs fully without it) |
| Tests     | xUnit, EF Core (SQLite in-memory) for services, Karma/Jasmine for Angular |

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/) and npm
- [PostgreSQL 16 or 17](https://www.postgresql.org/download/)
- (Optional) Apache Kafka — only if you want to publish business events

No Docker or cloud services are required.

---

## 1. Database setup

Create a database and a dedicated login. Using `psql`:

```sql
CREATE ROLE claimflow WITH LOGIN PASSWORD 'claimflow_dev_password';
CREATE DATABASE claimflow OWNER claimflow;
```

Or on Windows PowerShell (adjust the path to your PostgreSQL install):

```powershell
& "C:\Program Files\PostgreSQL\17\bin\psql.exe" -U postgres -c "CREATE ROLE claimflow WITH LOGIN PASSWORD 'claimflow_dev_password';"
& "C:\Program Files\PostgreSQL\17\bin\psql.exe" -U postgres -c "CREATE DATABASE claimflow OWNER claimflow;"
```

---

## 2. Configure the backend

Configuration is read from, in order of precedence:
`appsettings.json` → `appsettings.Development.json` → environment variables.

`appsettings.Development.json` is **git-ignored**. Create it from the example:

```powershell
Copy-Item backend/ClaimFlow.Api/appsettings.Development.example.json backend/ClaimFlow.Api/appsettings.Development.json
```

Edit the connection string, JWT key and seed password as needed. Environment variables can also be supplied
(as in `.env.example`), using `__` for nesting, e.g.
`ConnectionStrings__Default`, `Jwt__Key`, `Seed__Enabled`, `Kafka__Enabled`.

> `Seed__Enabled` **must** be set if you use the `.env` file; copy the values from `.env.example` into your shell
> or into `appsettings.Development.json`.

### Required settings

| Setting | Purpose | Default |
|---------|---------|---------|
| `ConnectionStrings:Default` | PostgreSQL connection string | local `claimflow` DB |
| `Jwt:Key` | JWT signing key (≥ 32 chars) | dev-only default in Development |
| `Seed:Enabled` | Seed demo roles/users/claims | `true` |
| `Seed:Password` | Password for seeded demo users | `Passw0rd!` |
| `FileStorage:RootPath` | Upload folder (relative to API content root) | `storage/claims` |
| `FileStorage:MaxSizeBytes` | Max upload size | 10 MB |
| `Kafka:Enabled` | Enable Kafka publishing | `false` |
| `Database:MigrateOnStartup` | Apply migrations on start | `true` |

---

## 3. Run the backend

```powershell
cd backend
dotnet restore
dotnet run --project ClaimFlow.Api
```

The API applies migrations and seeds data on startup (when `Database:MigrateOnStartup` is `true`).

- API base URL: `http://localhost:5278`
- API docs (Scalar UI, Development): `http://localhost:5278/swagger` � OpenAPI JSON at `/swagger/v1/swagger.json`
- Health check: `http://localhost:5278/health`

### Run migrations manually (optional)

```powershell
dotnet tool install --global dotnet-ef      # once
cd backend/ClaimFlow.Api
dotnet ef database update
```

To create a new migration after changing entities:

```powershell
cd backend/ClaimFlow.Api
dotnet ef migrations add <Name> --output-dir Data/Migrations
```

---

## 4. Run the frontend

```powershell
cd frontend
npm install
npm start
```

The Angular dev server runs at `http://localhost:4200` and proxies `/api` calls to the backend on
`http://localhost:5278` (see `frontend/proxy.conf.json`). API docs auth and the SPA both use the same JWT. All monetary amounts are in Malaysian Ringgit (MYR).

---

## 5. Demo accounts

Seeded when `Seed:Enabled=true` (password `Passw0rd!`):

| Role     | Email                   |
|----------|-------------------------|
| Claimant | `claimant@claimflow.local` |
| Officer  | `officer@claimflow.local`  |
| Officer  | `officer2@claimflow.local` |
| Manager  | `manager@claimflow.local`  |

Four sample claims are seeded (submitted, under review, approved, rejected).

> You can also register new users from the login screen. For this MVP, the registration role is
> self-selectable; in production, restricting role assignment is recommended.

---

## 6. Tests

```powershell
# Backend
cd backend
dotnet test

# Frontend (headless Chrome)
cd frontend
npx ng test --watch=false --browsers=ChromeHeadless
```

The backend suite mixes two kinds of tests (no PostgreSQL or Kafka required):

- **Unit/service tests** (`ClaimStatusRulesTests`, `ClaimServiceTests`, `PaginationTests`) — exercise
  status-transition rules and the claim workflow against an in-memory SQLite database.
- **HTTP integration tests** (`ClaimFlow.Tests/Integration`) — boot the real API pipeline via
  `WebApplicationFactory<Program>` (routing, JWT auth, role authorization, exception middleware) against
  an isolated SQLite file per test class. They cover registration/login, the full claim workflow,
  assignment conflicts, the authorization matrix, documents (extension/signature/size) and report access.

> The report aggregates (`/api/reports/*`) sum a `decimal` column, which SQLite cannot translate
> server-side. Those endpoints are therefore correct on PostgreSQL but return `500` under the SQLite
> test provider; the integration tests assert their authorization and the surrounding contract instead,
> and are fully exercised when run against PostgreSQL (`Database:MigrateOnStartup=true`).

---

## Claim lifecycle

```
Submitted → Under Review → (Additional Information Required ⇄ Under Review) → Approved | Rejected
Approved → Settled
```

- The backend enforces valid transitions (`ClaimStatusRules`); invalid transitions return `422`.
- Every status change records previous status, new status, actor and timestamp (`ClaimStatusHistory`).
- Only an approved claim can be settled.

### Assignment rules

- Only officers can pick up claims; only managers can reassign.
- A claim is assigned to at most one officer. Picking up an already-assigned claim returns `409`.
- Assignment changes are recorded in `ClaimAssignmentHistory`.

---

## Liability exposure (MVP estimate)

Estimated liability exposure = sum of `EstimatedAmount` for **outstanding** claims:

- Included: `Submitted`, `UnderReview`, `AdditionalInformationRequired`, `Approved` (not yet settled)
- Excluded: `Rejected`, `Settled`

> This is an **MVP estimate based on submitted claim amounts**, not an actuarial or accounting reserve
> calculation.

---

## API overview

| Method | Route | Roles | Description |
|--------|-------|-------|-------------|
| POST | `/api/auth/register` | anonymous | Register a user |
| POST | `/api/auth/login` | anonymous | Obtain JWT |
| GET  | `/api/auth/me` | authenticated | Current profile |
| POST | `/api/claims` | Claimant | Submit a claim |
| GET  | `/api/claims/mine` | Claimant | List own claims |
| GET  | `/api/claims` | Officer, Manager | List all claims (filter `status`, `type`) |
| GET  | `/api/claims/queue` | Officer, Manager | Unassigned claims |
| GET  | `/api/claims/workload` | Officer | Claims assigned to me |
| GET  | `/api/claims/{id}` | Owner / Officer / Manager | Claim detail + histories |
| POST | `/api/claims/{id}/pick-up` | Officer | Pick up a claim |
| POST | `/api/claims/{id}/assign` | Manager | Assign/reassign a claim |
| POST | `/api/claims/{id}/start-review` | Officer (owner) | Submitted → Under Review |
| POST | `/api/claims/{id}/request-information` | Officer (owner) | Request more information |
| POST | `/api/claims/{id}/information-requests/{requestId}/respond` | Claimant (owner) | Provide information |
| POST | `/api/claims/{id}/decision` | Officer (owner) | Approve / Reject with remarks |
| POST | `/api/claims/{id}/settle` | Officer (owner), Manager | Settle an approved claim |
| POST | `/api/claims/{id}/documents` | Owner / Officer / Manager | Upload a document (multipart) |
| GET  | `/api/claims/{id}/documents/{documentId}` | Owner / Officer / Manager | Download a document |
| GET  | `/api/reports/liability-exposure` | Manager | Liability exposure |
| GET  | `/api/reports/outstanding` | Manager | Outstanding summary by status |
| GET  | `/api/reports/officer-workload` | Manager | Officer workload |
| GET  | `/api/users/officers` | Manager | Officer list for assignment |

Errors are returned with a consistent shape:

```json
{ "error": "invalid_status_transition", "message": "Cannot change claim status from Approved to Rejected." }
```

---

## Security notes

- JWT bearer authentication; role-based authorization on every endpoint.
- Claimants can access only their own claims (ownership checked in services).
- File uploads are restricted by extension, size, and file signature (magic bytes).
- Secrets are configuration-driven; `appsettings.Development.json` and `.env` are git-ignored.
- `Jwt:Key` must be provided (≥ 32 chars) outside Development.

---

## Kafka (optional)

When `Kafka:Enabled=true`, the API publishes JSON events to `Kafka:ClaimEventsTopic` for:
`ClaimSubmitted`, `ClaimAssigned`, `AdditionalInformationRequested`, `ClaimDecisionMade`.
Publishing is best-effort — Kafka being down never fails a business operation.

Event envelope:

```json
{ "eventType": "ClaimSubmitted", "occurredAt": "2026-01-01T10:00:00Z", "data": { "claimId": 1, "reference": "CF-2026-000001" } }
```
