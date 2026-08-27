# Enterprise Commerce API

A production-style enterprise REST API built with C# and ASP.NET Core, featuring JWT authentication, role-based authorization, Entity Framework Core, PostgreSQL, Redis caching, validation, transactional business logic, audit logging, background processing, automated testing, Docker and CI/CD.

> **Status:** Under active, incremental development. This README is updated at the end of every phase — see [Development Status](#development-status) below for what's implemented so far.

## 1. What This Application Does

Enterprise Commerce API is the backend for a business-to-consumer e-commerce platform. It is **API-first**: there is no server-rendered UI, only a REST API meant to be consumed by web/mobile clients (a minimal React demo client is included later purely to exercise the API). It covers the core domains a real commerce platform needs: catalog management, cart, checkout/orders, inventory, payments (abstracted), and the cross-cutting concerns (auth, caching, validation, auditing, background jobs) that separate a production system from a tutorial CRUD app.

## 2. Architecture

The solution follows a **modular monolith** using a pragmatic Clean/Layered Architecture. Each layer only depends on the layers "below" it:

```text
EnterpriseCommerce.API             → Controllers, middleware, filters, DI wiring, Swagger
        ↓ depends on
EnterpriseCommerce.Infrastructure  → EF Core, repositories, Redis, external services, auth internals
        ↓ depends on
EnterpriseCommerce.Application     → DTOs, service interfaces/implementations, validators, mapping
        ↓ depends on
EnterpriseCommerce.Domain          → Entities, enums, domain exceptions, value objects (no dependencies)
```

**Why this shape:**

- **Domain has zero project references.** Entities and business rules that belong to the domain never depend on EF Core, ASP.NET Core, or any framework — they're plain C#. This keeps core business rules testable and framework-agnostic.
- **Application depends only on Domain.** Service interfaces (e.g. `IProductService`, `IOrderService`) and DTOs live here. Controllers talk to these interfaces, never to EF Core or repositories directly — this is what keeps business logic out of controllers.
- **Infrastructure implements Application's interfaces.** EF Core `DbContext`, repository implementations, Redis cache implementation, JWT token generation internals, and the fake payment provider all live here. This is the only layer allowed to know about PostgreSQL, Redis, or other concrete technology.
- **API is a thin edge.** Controllers validate the request shape (via model binding + FluentValidation), call an Application-layer service, and translate the result to an HTTP response. No business rules, no direct database access.

This gives most of the benefit of "Clean Architecture" (testability, framework isolation, clear dependency direction) without ceremony the project doesn't need yet — e.g. no MediatR/CQRS pipeline, no generic repository-of-everything, no separate persistence-model/domain-model mapping layer unless a real need for it shows up. If select modules are later split into microservices, Application-layer service boundaries are the natural seams.

### Solution layout

```text
Enterprise Commerce API/
├── EnterpriseCommerce.slnx
├── global.json                        # pins the .NET SDK version
├── Directory.Build.props              # shared MSBuild settings (TFM, nullable, etc.)
├── src/
│   ├── EnterpriseCommerce.API/
│   │   ├── Controllers/
│   │   ├── Middleware/
│   │   ├── Filters/
│   │   └── Extensions/
│   ├── EnterpriseCommerce.Application/
│   │   ├── DTOs/
│   │   ├── Interfaces/
│   │   ├── Services/
│   │   ├── Validators/
│   │   └── Mapping/
│   ├── EnterpriseCommerce.Domain/
│   │   ├── Entities/
│   │   ├── Enums/
│   │   ├── Exceptions/
│   │   └── ValueObjects/
│   └── EnterpriseCommerce.Infrastructure/
│       ├── Data/
│       ├── Repositories/
│       ├── Authentication/
│       ├── Caching/
│       └── ExternalServices/
└── tests/
    └── EnterpriseCommerce.Tests/
        ├── Unit/
        └── Integration/
```

## 3. Technology Stack

| Concern              | Choice                                             |
|----------------------|-----------------------------------------------------|
| Language / Runtime   | C#, .NET 10                                          |
| Web framework        | ASP.NET Core Web API (controller-based)              |
| ORM                  | Entity Framework Core                                |
| Database             | PostgreSQL                                           |
| Cache                | Redis                                                |
| Auth                 | ASP.NET Core Identity + JWT access & refresh tokens   |
| Validation           | FluentValidation                                     |
| API docs             | Swagger / OpenAPI                                     |
| Testing              | xUnit, Moq                                           |
| Containerization     | Docker, Docker Compose                               |
| CI/CD                | GitHub Actions                                       |
| Demo frontend        | React, TypeScript, Tailwind CSS                       |

## 4. How to Run Locally

> Full local (non-Docker) setup instructions land in Phase 3 once EF Core + PostgreSQL are wired up. For now, the solution builds and the API project runs with no external dependencies.

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet restore
dotnet build
dotnet run --project src/EnterpriseCommerce.API
```

## 5. How to Run with Docker

> Arrives in Phase 14. `docker compose up` will start the API, PostgreSQL, and Redis together.

## 6. Environment Variables

> `.env.example` is introduced in Phase 3 (database) and extended in Phase 4 (auth secrets), Phase 6 (Redis), etc.

## 7. Database Migrations

> Introduced in Phase 3.

## 8. Authentication

> Introduced in Phase 4.

## 9. API Endpoints

> Documented per module as each phase lands; full endpoint list will live here and in Swagger.

## 10. Testing

```bash
dotnet test
```

Unit tests live in `tests/EnterpriseCommerce.Tests/Unit`, integration tests in `tests/EnterpriseCommerce.Tests/Integration`. Details on what's covered land in Phase 13.

## 11. CI/CD

> Introduced in Phase 15 (GitHub Actions: restore → build → test → publish on every push/PR; a separate workflow handles deployment).

## 12. Design Decisions

- **Modular monolith, not microservices.** Module boundaries are enforced at the Application-service level so it can be split later if needed, but a single deployable is far easier to build, test, and reason about at this stage. See [Engineering Rules](#13-engineering-rules--non-goals).
- **Controller-based API, not minimal APIs.** With this many endpoints/modules, controllers plus filters/attributes give clearer organization than a large `Program.cs` full of `MapGet`/`MapPost` calls.
- **Single `EnterpriseCommerce.Tests` project with `Unit/`/`Integration/` folders**, rather than two separate test projects, to keep the solution simpler; integration tests are isolated by trait/category instead of assembly boundary.
- **`Directory.Build.props`** centralizes `TargetFramework`, `Nullable`, and `ImplicitUsings` so every project stays consistent without repeating MSBuild properties per `.csproj`.
- More decisions are recorded here as each phase introduces them (e.g. why a fake `IPaymentService`, why BackgroundService instead of a message broker, idempotency key strategy).

## 13. Engineering Rules / Non-Goals

This project deliberately does **not**: put business logic in controllers, hardcode credentials, store plaintext passwords, trust client-supplied prices, return EF entities directly from endpoints, load full tables into memory to filter/paginate, ignore concurrency or transactions, or split into microservices. It starts as a well-designed modular monolith; microservice extraction is a possible *future* phase, not a current goal.

## 14. Future Improvements

> Tracked and expanded as the project progresses (e.g. real payment provider integration, message broker migration, API v2, rate-limit tuning per plan).

---

## Development Status

Progress is tracked phase-by-phase (see the original spec's 17-phase plan). Each entry below is added when that phase is completed.

### Phase 1 — Solution & Architecture ✅

**What was built:**
- Solution (`EnterpriseCommerce.slnx`) with 5 projects: `EnterpriseCommerce.Domain`, `EnterpriseCommerce.Application`, `EnterpriseCommerce.Infrastructure`, `EnterpriseCommerce.API`, and `tests/EnterpriseCommerce.Tests`.
- Project references enforce the dependency direction described above (Domain → nothing; Application → Domain; Infrastructure → Application, Domain; API → Application, Infrastructure; Tests → all).
- Folder skeleton for each layer (`Controllers/`, `Entities/`, `Repositories/`, etc.) created per the target architecture.
- `Directory.Build.props` for shared build settings, `global.json` pinning the SDK to `10.0.400`, `.editorconfig` for consistent C# style, `.gitignore` tuned for .NET + Node + Docker + secrets.
- API project generated with `--use-controllers` (controller-based, not minimal APIs) and OpenAPI support included.
- Git repository initialized.

**Why:** see [Architecture](#2-architecture) above — the short version is dependency direction is enforced by the compiler, not convention, and each layer stays swappable/testable in isolation.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx   # should succeed, 0 errors/warnings
dotnet test EnterpriseCommerce.slnx    # should run (no tests yet — that's expected until Phase 13)
dotnet run --project src/EnterpriseCommerce.API   # API starts; Swagger at /swagger once you hit it
```
