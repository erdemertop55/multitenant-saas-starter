# Multi-tenant SaaS Starter (.NET 10 + React)

![CI](https://github.com/erdemertop55/multitenant-saas-starter/actions/workflows/ci.yml/badge.svg)
![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![React](https://img.shields.io/badge/React-18-61DAFB)
![License](https://img.shields.io/badge/license-MIT-green)

A small but production-shaped starter for a **multi-tenant SaaS**: one database, many tenants, with hard data isolation enforced at the data-access layer so a missing `WHERE` clause can never leak one tenant's rows to another. Backend is ASP.NET Core (minimal API) + EF Core; frontend is React + Vite + TypeScript. Everything runs with one `docker compose up`.

The example domain is a simple project / task tracker, but the interesting part is the plumbing: tenant resolution, isolation, auth, migrations and CI.

## Why this exists

Multi-tenancy is easy to get subtly wrong. The common mistake is relying on every query to remember its `WHERE TenantId = ...`. This project does it the safe way:

- **Tenant resolution** — a middleware reads the tenant from the `X-Tenant` header (or the Host subdomain, e.g. `acme.app.local`) and loads it into a scoped `TenantContext`.
- **Isolation by default** — EF Core **global query filters** restrict every tenant-scoped entity to the current tenant automatically. You cannot forget it.
- **Write safety** — `SaveChanges` stamps the current tenant onto new rows, so callers never set (or spoof) `TenantId` by hand.
- **Proven by tests** — the key test asserts that tenant A's context cannot see tenant B's data, and that new rows are stamped correctly.

## Architecture

```
                 ┌──────────────┐        X-Tenant: acme
   Browser  ───► │ React + Vite │ ───────────────────────┐
                 └──────────────┘                         ▼
                                            ┌─────────────────────────────┐
                                            │ ASP.NET Core (minimal API)   │
                                            │  TenantMiddleware → TenantCtx│
                                            │  JWT auth                    │
                                            │  EF Core global query filter │
                                            └──────────────┬──────────────┘
                                                           ▼
                                                   ┌───────────────┐
                                                   │  PostgreSQL   │  (shared DB,
                                                   │  TenantId col │   row-level isolation)
                                                   └───────────────┘
```

## Run it

### With Docker (one command)

```bash
docker compose up --build
```

- Web: http://localhost:5173
- API: http://localhost:8080 (OpenAPI at `/openapi/v1.json`)

Two tenants are seeded: **acme** and **globex**. Sign in with:

| Tenant | Email | Password |
|--------|-------|----------|
| acme | `admin@acme.test` | `Passw0rd!` |
| globex | `admin@globex.test` | `Passw0rd!` |

Log in as `acme`, create a project, then log in as `globex` — you will not see Acme's data. That is the whole point.

### Locally (without Docker)

```bash
# backend (needs a local PostgreSQL, or change the connection string)
cd backend/src/SaasStarter.Api
dotnet run

# frontend
cd frontend
npm install
npm run dev
```

## Tests

```bash
cd backend
dotnet test
```

- `Query_filter_hides_other_tenants_rows` — isolation holds.
- `New_rows_are_stamped_with_the_current_tenant` — writes are tenant-stamped.

## Project layout

```
backend/
  src/SaasStarter.Api/
    Domain/        entities (Tenant, User, Project, TaskItem)
    Data/          AppDbContext (global query filters), DemoSeed, Migrations
    Tenancy/       TenantContext + TenantMiddleware
    Auth/          PBKDF2 password hashing
    Program.cs     minimal API endpoints, JWT, startup
  tests/SaasStarter.Tests/   tenant isolation tests
frontend/
  src/             React app (login + dashboard), typed API client
.github/workflows/ci.yml     build + test on every push
docker-compose.yml           db + api + web
```

## Tech

.NET 10, ASP.NET Core minimal API, EF Core 10, PostgreSQL, JWT auth, React 18, Vite, TypeScript, Docker, GitHub Actions.

## Notes

- JWT signing key and DB password here are development defaults; set real secrets via environment variables in production.
- Migrations run automatically on startup for demo convenience. The initial migration lives in `backend/src/SaasStarter.Api/Data/Migrations`.

## License

MIT — see [LICENSE](LICENSE).
