# Enterprise Commerce API

[![CI](https://github.com/MrMlaba/Enterprise-Commerce-API/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/MrMlaba/Enterprise-Commerce-API/actions/workflows/ci.yml)

A production-style enterprise REST API built with C# and ASP.NET Core, featuring JWT authentication, role-based authorization, Entity Framework Core, PostgreSQL, Redis caching, validation, transactional business logic, audit logging, background processing, automated testing, Docker and CI/CD.

> **Status:** Under active, incremental development. This README is updated at the end of every phase — see [Development Status](#development-status) below for what's implemented so far.

## 1. What This Application Does

Enterprise Commerce API is the backend for a business-to-consumer e-commerce platform. It is **API-first**: there is no server-rendered UI, only a REST API meant to be consumed by web/mobile clients (a minimal React demo client in `frontend/` — see [§5a](#5a-demo-frontend) — exercises the API purely to prove it out, and isn't the product). It covers the core domains a real commerce platform needs: catalog management, cart, checkout/orders, inventory, payments (abstracted), and the cross-cutting concerns (auth, caching, validation, auditing, background jobs) that separate a production system from a tutorial CRUD app.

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
- **Application depends on Domain, plus EF Core's abstractions (not a project reference to Infrastructure).** Service interfaces, DTOs, validators, and mapping live here. As of Phase 5, so do the *implementations* of framework-agnostic services (`ProductService`, `CategoryService`, ...) — they query through `IApplicationDbContext`, an interface exposing just `DbSet<T>`/`SaveChangesAsync`, so they stay unit-testable via EF Core's InMemory provider without any project reference to Infrastructure. Controllers only ever talk to interfaces, never to EF Core or a concrete `DbContext` directly — this is what keeps business logic out of controllers.
- **Infrastructure implements those interfaces where a real framework is involved.** `AppDbContext` (implementing `IApplicationDbContext`), ASP.NET Core Identity, JWT token generation, Redis, and the fake payment provider all live here — this is the only layer allowed to know about PostgreSQL, Npgsql, Identity, or other concrete technology. `AuthService` is the one Application-facing service implemented *here* rather than in Application, precisely because it's an unavoidable wrapper around Identity's `UserManager`/`SignInManager`. See [Design Decisions](#12-design-decisions) for the full reasoning on when a service belongs in which layer.
- **API is a thin edge.** Controllers validate the request shape (via model binding, moving to FluentValidation in Phase 10), call an Application-layer service, and translate the result to an HTTP response. No business rules, no direct database access.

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

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download), Docker (for Postgres/Redis — or point at your own local instances).

This runs the API directly on your machine (`dotnet run`) against Postgres/Redis in Docker — the more convenient loop while actively changing code, since there's no image rebuild between edits. To run the *entire* stack containerized instead, including the API itself, see [§5](#5-how-to-run-with-docker).

```bash
# 1. Start Postgres and Redis
docker compose up -d postgres redis

# 2. Apply migrations (creates the database schema)
dotnet tool install --global dotnet-ef   # first time only
dotnet ef database update --project src/EnterpriseCommerce.Infrastructure --startup-project src/EnterpriseCommerce.Infrastructure

# 3. Run the API
dotnet restore
dotnet build
dotnet run --project src/EnterpriseCommerce.API
# Swagger: http://localhost:<port>/swagger (port is assigned by launchSettings.json)
```

If port 5432 is already taken by an existing local Postgres install, set `POSTGRES_PORT` in `.env` (copy `.env.example`) to a free port and update the port in `appsettings.Development.json`'s `ConnectionStrings:DefaultConnection` to match.

**A Windows-specific note:** on machines with a Windows Application Control / Smart App Control policy, a freshly built native apphost `.exe` can get silently blocked ("An Application Control policy has blocked this file"), which breaks both `dotnet run` and `dotnet ef` commands that reflect into it. The API project sets `<UseAppHost>false</UseAppHost>` so `dotnet run` launches through the trusted `dotnet` muxer instead of a native `.exe`, and EF Core migration commands are run with `--startup-project` pointed at Infrastructure itself (see `AppDbContextFactory`) rather than the API project, sidestepping the same issue for tooling. Neither workaround changes runtime behavior — they only affect how the binary gets launched locally.

## 5. How to Run with Docker

Runs the whole stack — API + PostgreSQL + Redis — containerized, with a single command:

```bash
docker compose up -d --build
# Swagger: http://localhost:8080/swagger (or ${API_PORT}, if you've overridden it in .env)
```

No separate migration step needed for this path: the API container runs with `ASPNETCORE_ENVIRONMENT=Development` by default (see `docker-compose.yml`), which is what makes `Program.cs`'s dev-only block apply migrations and seed the well-known dev accounts (§8) on startup — the same thing that block does when you run the API locally via `dotnet run` against Docker Postgres, just now happening inside the container instead. Re-running `docker compose up` (e.g. after a restart) is safe: both the migration and the seeding are idempotent, so nothing re-applies or duplicates.

`src/EnterpriseCommerce.API/Dockerfile` is a standard two-stage build: `dotnet publish` in an SDK image, copied into a much smaller ASP.NET Core runtime image that never contains the SDK or source code, running as the base image's built-in non-root `app` user. The build context is the repository root (`docker-compose.yml`'s `build.context: .`) so the Dockerfile can reach every project's `.csproj` for a cached `dotnet restore` layer — rebuilding after an application-code-only change reuses that layer and is fast; changing a `.csproj` (adding/upgrading a package) invalidates it and restores fresh, same trade-off as any other multi-stage .NET Dockerfile.

Inside the Compose network, the API reaches Postgres/Redis by their service name and *container-internal* port (`postgres:5432`, `redis:6379`) — always those values, regardless of what `POSTGRES_PORT`/`REDIS_PORT` remap them to on the host for your own direct access (e.g. via `dotnet ef` or a GUI client). Override the host-side API port with `API_PORT` in `.env` the same way, if 8080 is already taken.

To run just the database dependencies and the API locally instead (the faster edit loop from [§4](#4-how-to-run-locally)): `docker compose up -d postgres redis`, skipping `api`.

## 5a. Demo Frontend

`frontend/` is a minimal React/TypeScript/Tailwind client (Phase 16) that exercises the API — not
a full storefront, just enough of one to demonstrate auth, RBAC, catalog management, cart,
checkout, and the order lifecycle end to end. It's a separate npm project; the backend has no
build-time dependency on it.

```bash
cd frontend
npm install
npm run dev
# http://localhost:5173 — needs the API running (see §4/§5); defaults to http://localhost:5271,
# override via VITE_API_BASE_URL (copy .env.example to .env.local) for the Dockerized API instead.
```

Full details — what it demonstrates, its deliberate simplifications (no silent token refresh, no
admin all-orders view — the backend doesn't have one either yet), and project layout — are in
`frontend/README.md`. Design rationale is in [§12](#12-design-decisions) and the Phase 16 entry
in [Development Status](#development-status).

## 6. Environment Variables

Copy `.env.example` to `.env` before running Docker Compose — `.env` is gitignored and `docker-compose.yml` reads it automatically. Currently:

| Variable | Used by | Purpose |
|---|---|---|
| `POSTGRES_DB` / `POSTGRES_USER` / `POSTGRES_PASSWORD` | `docker-compose.yml` | Postgres container credentials (dev-only defaults, never used in production) |
| `POSTGRES_PORT` | `docker-compose.yml` | Host-side port for Postgres, in case 5432 is already taken locally |
| `REDIS_PORT` | `docker-compose.yml` | Host-side port for Redis, in case 6379 is already taken locally |
| `API_PORT` | `docker-compose.yml` | Host-side port for the containerized API (Phase 14), in case 8080 is already taken locally |
| `ASPNETCORE_ENVIRONMENT` | `docker-compose.yml` | Environment the API container runs under — defaults to `Development`, which is what makes it self-migrate/self-seed on startup (see [§5](#5-how-to-run-with-docker)) |

Running the API outside Docker instead reads its connection strings from `src/EnterpriseCommerce.API/appsettings.Development.json` (`ConnectionStrings:DefaultConnection` and `ConnectionStrings:Redis`) — also dev-only placeholders, not real secrets. In any non-Development environment neither is in `appsettings.json`; both must be supplied via `ConnectionStrings__DefaultConnection`/`ConnectionStrings__Redis` environment variables, and the app fails fast at startup if `DefaultConnection` (Postgres) is missing — `Redis` is required to be *configured*, but the app tolerates Redis being *unreachable* at runtime (see [§12](#12-design-decisions)). More variables (JWT signing key already added in Phase 4) land here as later phases introduce them.

## 7. Database Migrations

Schema changes are managed with EF Core migrations, generated from `src/EnterpriseCommerce.Infrastructure/Data/AppDbContext.cs` and the `IEntityTypeConfiguration<T>` classes in `Data/Configurations/`.

```bash
# Add a migration after changing an entity or its configuration
dotnet ef migrations add <Name> --project src/EnterpriseCommerce.Infrastructure --startup-project src/EnterpriseCommerce.Infrastructure --output-dir Data/Migrations

# Apply pending migrations
dotnet ef database update --project src/EnterpriseCommerce.Infrastructure --startup-project src/EnterpriseCommerce.Infrastructure
```

`--startup-project` points at Infrastructure itself rather than the API — `AppDbContextFactory` (`IDesignTimeDbContextFactory<AppDbContext>`) lets the CLI build a `DbContext` without needing to load the API's compiled host, which both sidesteps the Application Control issue above and keeps `dotnet ef` independent of API-layer configuration. It reads `ConnectionStrings__DefaultConnection` from the environment, falling back to the same local-Postgres default used by `appsettings.Development.json`.

## 8. Authentication

ASP.NET Core Identity manages user/role storage and password hashing; a custom JWT layer on top issues short-lived access tokens and long-lived, rotating refresh tokens. There are no cookies — this is a pure bearer-token API.

- **Access token**: JWT, HMAC-SHA256, 15 minutes, contains `sub` (user id), `email`, `role` (one claim per role), `first_name`/`last_name`. Sent as `Authorization: Bearer <token>`.
- **Refresh token**: opaque random string, 7 days, returned once at login/register/refresh. Only its SHA-256 hash is stored (`RefreshToken.TokenHash`) — a leaked database can't be used to forge sessions.
- **Rotation**: every `POST /auth/refresh` revokes the presented token and issues a new pair (`RefreshToken.Revoke(newHash)` records what it was replaced by). Reusing an already-rotated token fails with 401 — see `RefreshTokenTests`/the curl trace in Phase 4 below.
- **Logout** revokes the presented refresh token only (not all of a user's sessions on other devices) and is idempotent — logging out twice is not an error.
- **Password policy**: min length 8, requires upper/lower/digit (configured on `AddIdentity` in `Infrastructure/DependencyInjection.cs`); 5 failed attempts locks the account temporarily (`SignInManager.CheckPasswordSignInAsync(..., lockoutOnFailure: true)`).
- **Roles**: `Admin`, `Manager`, `Customer` (`Domain.Constants.Roles`). New registrations get `Customer`. Authorization policies `AdminOnly` and `ManagerOrAdmin` are defined and ready for Phase 5's product/category endpoints to consume.



## 9. API Endpoints

| Method | Route | Auth | Description |
|---|---|---|---|
| POST | `/api/v1/auth/register` | Anonymous | Create an account (assigned the `Customer` role), returns tokens |
| POST | `/api/v1/auth/login` | Anonymous | Exchange email/password for tokens |
| POST | `/api/v1/auth/refresh` | Anonymous | Rotate a refresh token for a new access/refresh pair |
| POST | `/api/v1/auth/logout` | Authenticated | Revoke a refresh token |
| GET | `/api/v1/users/me` | Authenticated | Current user's profile |
| GET | `/api/v1/products` | Anonymous | Paginated product list — `page`, `pageSize`, `search`, `category` (slug), `minPrice`, `maxPrice`, `sortBy` (`name`\|`price`\|`createdAt`), `sortOrder` (`asc`\|`desc`) |
| GET | `/api/v1/products/{id}` | Anonymous | Single product (any status, including Discontinued) |
| POST | `/api/v1/products` | Manager/Admin | Create a product |
| PUT | `/api/v1/products/{id}` | Manager/Admin | Update a product (SKU immutable) |
| DELETE | `/api/v1/products/{id}` | Manager/Admin | Soft-delete (sets `Discontinued`) |
| GET | `/api/v1/categories` | Anonymous | List all categories with active product counts |
| GET | `/api/v1/categories/{id}` | Anonymous | Single category |
| POST | `/api/v1/categories` | Manager/Admin | Create a category |
| PUT | `/api/v1/categories/{id}` | Manager/Admin | Update a category |
| DELETE | `/api/v1/categories/{id}` | Manager/Admin | Delete a category (400 if it still has products) |
| GET | `/api/v1/cart` | Authenticated | Current user's cart (created empty on first access) |
| POST | `/api/v1/cart/items` | Authenticated | Add a product — increases quantity if it's already in the cart |
| PUT | `/api/v1/cart/items/{productId}` | Authenticated | Set a line's quantity to an exact value |
| DELETE | `/api/v1/cart/items/{productId}` | Authenticated | Remove a line |
| DELETE | `/api/v1/cart` | Authenticated | Empty the whole cart |
| POST | `/api/v1/orders` | Authenticated | Checks out the current cart. Accepts an `Idempotency-Key` header |
| GET | `/api/v1/orders` | Authenticated | The caller's own orders — `page`, `pageSize`, `status` |
| GET | `/api/v1/orders/all` | Manager/Admin | Every customer's orders — `page`, `pageSize`, `status`, `userId` |
| GET | `/api/v1/orders/{id}` | Authenticated | A single order (own orders only, unless Manager/Admin) |
| POST | `/api/v1/orders/{id}/cancel` | Authenticated | Cancel (own orders only, unless Manager/Admin; blocked once Shipped) |
| POST | `/api/v1/orders/{id}/confirm` | Manager/Admin | Pending → Confirmed |
| POST | `/api/v1/orders/{id}/process` | Manager/Admin | Confirmed → Processing |
| POST | `/api/v1/orders/{id}/ship` | Manager/Admin | Processing → Shipped; converts the reservation into an actual stock decrement |
| POST | `/api/v1/orders/{id}/deliver` | Manager/Admin | Shipped → Delivered |
| GET | `/api/v1/warehouses` | Manager/Admin | List warehouses |
| POST | `/api/v1/warehouses` | Manager/Admin | Create a warehouse |
| GET | `/api/v1/inventory` | Manager/Admin | Paginated list of every product×warehouse stock record |
| GET | `/api/v1/inventory/{productId}` | Manager/Admin | A product's stock across every warehouse |
| POST | `/api/v1/inventory/adjust` | Manager/Admin | Manual correction (stock take, damage, etc.) — creates the InventoryItem if it doesn't exist yet |
| POST | `/api/v1/inventory/transfer` | Manager/Admin | Move stock between two warehouses |
| GET | `/api/v1/inventory/movements` | Manager/Admin | Paginated movement history — `productId`, `warehouseId` filters |
| POST | `/api/v1/payments` | Authenticated | Charge an order's Total (own orders only, unless Manager/Admin) |
| GET | `/api/v1/payments/{id}` | Authenticated | A single payment (own orders only, unless Manager/Admin) |
| GET | `/api/v1/auditlogs` | Admin | Paginated audit trail — `entityName`, `entityId`, `userId`, `action`, `from`, `to` filters |

All `auth/*` routes are rate-limited (10 requests/minute per IP) against brute-force/credential-stuffing. `warehouses`/`inventory/*` aren't in the original endpoint list but are necessary for it to be usable at all — see [Design Decisions](#12-design-decisions). Full documentation lives in Swagger (`/swagger`) as each module lands.

## 10. Testing

```bash
dotnet test
```

Unit tests live in `tests/EnterpriseCommerce.Tests/Unit`, integration tests in `tests/EnterpriseCommerce.Tests/Integration`. Neither needs Docker/Postgres running — both substitute a real SQLite in-memory database for Postgres (see below and [Design Decisions](#12-design-decisions)) — so `dotnet test` alone is always enough.

Application-layer service tests (`Unit/Application`) run against a real SQLite in-memory database (`TestDbContextFactory`), not EF Core's own InMemory provider — see [Design Decisions](#12-design-decisions) for why (Complex Types, transactions, and FK enforcement all need a real relational database to test correctly, and one genuinely useful bug was only caught because of that switch). No Docker/Postgres needed for these — they run in milliseconds.

Integration tests (`Integration/`, Phase 13) boot the *entire real application* — the actual DI container, middleware pipeline, and routing from `Program.cs` — via `WebApplicationFactory<Program>`, and drive it with real HTTP requests instead of calling a service method directly. This is deliberately a different kind of test from everything in `Unit/`: every Application-service test instantiates `ProductService`/`OrderService`/etc. directly and never touches a controller, `ValidationFilter`, `DomainExceptionHandler`, JWT authentication, or an authorization policy — so before Phase 13, none of that wiring had ever been exercised by an automated test, only re-verified by hand via curl at the end of every phase. `CustomWebApplicationFactory` swaps `AppDbContext` to the same SQLite in-memory approach as the unit tests (same reasoning, plus no Docker dependency for CI) and disables the two Phase 12 `BackgroundService`s (already covered by their own unit tests; see [Design Decisions](#12-design-decisions) for why enabling them here specifically would be a race). All integration test classes share one `CustomWebApplicationFactory` instance via an xUnit collection fixture, running sequentially against one in-memory database and a cached login token per seeded role — keeping the "auth" rate limiter's 10-requests/minute policy from becoming a real constraint on the test suite itself.

## 11. CI/CD

`.github/workflows/ci.yml` runs on every push to `main` and every pull request targeting it:

- **Build & Test** — restores, builds in Release configuration, fails if any direct or transitive NuGet package has a known security advisory (`dotnet list package --vulnerable --include-transitive`), then runs the *entire* test suite (179 tests, Unit and Integration alike) with coverage collection. No Postgres/Redis/Docker service containers are needed for this job at all — see [§10 Testing](#10-testing) — so it's just a standard `ubuntu-latest` runner with the .NET SDK, nothing else to provision. Test results (`.trx`) and the coverage report are uploaded as a build artifact for visibility; neither gates the build (see [Design Decisions](#12-design-decisions) for why).
- **Docker Build** — depends on Build & Test passing first, then builds `src/EnterpriseCommerce.API/Dockerfile` (with GitHub Actions' layer cache) as a verification-only check that the image still builds cleanly on every change. It's never pushed anywhere — see [Design Decisions](#12-design-decisions) for why there's no deployment workflow yet.

A second push to the same branch or PR cancels whatever run is already in flight for it, so CI minutes aren't spent finishing a build for a commit that's already been superseded.

`.github/dependabot.yml` opens weekly pull requests for outdated or vulnerable NuGet packages and GitHub Actions, so each update goes through the same build, vulnerability check and test run before it is merged.

## 12. Design Decisions

- **Application-layer services vs. Infrastructure-layer services — a deliberate split.** Auth's `AuthService` lives in Infrastructure because it's fundamentally a wrapper around Identity's `UserManager`/`SignInManager` — framework types with no meaningful abstraction to put in front of them. Products/Categories (and Cart/Orders/Inventory later) are pure domain orchestration with no such coupling, so `ProductService`/`CategoryService` live in **Application** instead, depending on a new `IApplicationDbContext` interface (`DbSet<T>` properties + `SaveChangesAsync`, implemented by `AppDbContext`). This keeps genuinely framework-agnostic business logic in Application — testable via EF Core's InMemory provider with zero mocking — while framework-specific code stays confined to Infrastructure. It's a small, explicit exception to "Application depends only on Domain" (Application now also references `Microsoft.EntityFrameworkCore`, for the `DbSet<T>` abstraction only — never Npgsql, never Identity), and it's the same split used by several widely-cited Clean Architecture reference implementations.
- **Search/filter queries avoid Npgsql-specific SQL functions** (`EF.Functions.ILike`) in favor of `.ToLower().Contains(...)`, even though the former is more idiomatic Postgres. Application-layer code stays provider-agnostic on purpose — that's what makes the InMemory-provider unit tests possible without touching a real database.
- **A real EF Core lesson learned building this phase, worth remembering for Cart/Orders:** entities here client-generate their `Guid Id` in a property initializer (`= Guid.NewGuid()`), so the ID already has a non-default value the moment `new Product()` runs. That's fine when the whole graph is new (`_db.Products.Add(product)` marks the entire reachable graph `Added`). But adding a *new* child only to an *already-tracked* parent's navigation collection (e.g. `product.Images.Add(newImage)` on a `Product` that came from a prior query) does **not** reliably mark it `Added` — EF Core's change-tracking heuristic sees a non-default key on an entity it hasn't seen before and assumes it's an *existing* row, marking it `Modified` instead, which then fails with `DbUpdateConcurrencyException` because no such row exists. The fix is to add new children to the `DbSet<T>` directly (`_db.ProductImages.Add(newImage)`), which tracks them unambiguously. `ProductService.UpdateAsync` and its test (`ProductServiceTests.UpdateAsync_ReplacesImageSet`) are the reference for this pattern — Cart's "add item to an existing cart" and Order's "add item to an existing order" will hit the exact same shape of problem.
- **Product delete is a soft delete** (`ProductStatus.Discontinued`), matching the `Restrict`-by-default FK policy from Phase 3 — see that section below. Discontinued products are excluded from `GET /products` but still retrievable by direct id (so Admin/Manager tooling can still manage them).
- **SKU is immutable after creation** — `UpdateProductRequest` has no `Sku` field. Barcodes/external references may already depend on it; create a new product to change it.
- **Redis caching invalidates via a version counter, not pattern-scanning keys.** `GET /products` has many possible cache keys (one per page/search/filter/sort combination). Rather than tracking or `SCAN`-ning for every variant on invalidation — `SCAN`/`KEYS` are explicitly discouraged for production Redis because they block the server — every list-cache key embeds a version number (`products:list:v{N}:...`); a mutation just increments the version counter (`INCR`, atomic), which orphans every existing list-cache entry at once. Orphaned entries aren't explicitly deleted — they just age out via their TTL. `product:{id}` and `categories:all` don't have this problem (one key each) and are invalidated directly.
- **Caching is best-effort, never a hard dependency.** `RedisCacheService` catches `RedisException` on every operation and treats it as a cache miss (logging a warning) rather than letting it propagate; `IConnectionMultiplexer` is configured with `AbortOnConnectFail = false` so the API starts successfully even if Redis isn't reachable yet. Verified by stopping the Redis container entirely and confirming `GET /products`/`GET /categories` still return 200 with correct data, just uncached. **Honest caveat:** connection/sync timeouts are tuned low (500ms/300ms) so a *fully down* Redis fails fast rather than blocking on the client library's 5-second default, but a request can still make 2–3 sequential cache calls (version check, get, set), so a full outage adds a few seconds of latency rather than being instant — verified at ~3.5s degraded vs. ~8.5s with default timeouts. A production system would likely add a circuit breaker (e.g. Polly) to skip cache attempts entirely for a cooldown window after repeated failures; that's more resilience engineering than this project's current scope calls for.
- **A category rename has a bounded staleness window on already-cached individual products.** Renaming a category invalidates `categories:all` and bumps the product-*list* cache version (both show the new name immediately), but an individually-cached `product:{id}` entry (which also embeds `categoryName`) isn't hunted down and purged — it simply expires within its 5-minute TTL. Chasing perfect consistency here would mean tracking every product id per category just to invalidate on a rare operation; the bounded staleness is a deliberate, documented trade-off, not an oversight.
- **Cart stock validation is a best-effort UX check, not a reservation.** `CartService` compares the requested quantity against `InventoryItem.QuantityOnHand - QuantityReserved` before allowing an add/update, but it doesn't call `InventoryItem.Reserve(...)` — nothing is actually held. That's deliberate: reserving stock the moment something touches a cart (which might sit abandoned for days) would tie up inventory unfairly. The real, transactional reservation happens at order creation (Phase 8), which is also where a race between two customers actually gets resolved correctly.
- **`POST /cart/items` is additive; `PUT /cart/items/{id}` is a set.** Adding a product already in the cart increases its quantity (standard "add to cart" UX — clicking the button twice adds two, it doesn't ask "did you mean 1 or 2?"); updating the quantity field on an existing cart line replaces it outright. Both still run the same stock check against the *resulting* quantity.
- **`CartService` reuses the exact `DbSet.Add(...)` pattern from Phase 5's EF Core lesson** when adding a brand-new `CartItem` to an already-tracked `Cart` — see `AddItemAsync`'s comment. This is precisely the scenario flagged as "will matter again for Cart" in that phase.
- **An order checks out the current cart — it isn't built from arbitrary line items in the request body.** `POST /orders` takes only a shipping address; items, quantities, and prices all come from the user's existing cart and current `Product.Price`. This is what makes "never trust client-supplied prices" automatic rather than something to remember to check, and it's why Cart (Phase 7) exists before Orders.
- **Idempotency via a client-supplied `Idempotency-Key` header, not a body field** — matching the spec's own example. `Order.IdempotencyKey` (added in Phase 3, unused until now) has a unique filtered index, and `OrderService.CreateOrderAsync` checks it first: a request replayed with the same key returns the order that was already created for the first one, verified end-to-end (same order id, exactly one row, no double-charge risk) rather than erroring or creating a duplicate.
- **`OrderService.CreateOrderAsync` wraps stock reservation + order insert + cart clearing in an explicit `IDbContextTransaction`** (`IApplicationDbContext.BeginTransactionAsync`), even though a single `SaveChangesAsync()` call is already atomic on its own — the spec explicitly calls out "order creation must use a database transaction" as something to demonstrate, and the explicit boundary is honest about what has to succeed or fail together across the whole checkout, not just the final write.
- **Each order line reserves from a single warehouse — whichever has the most available stock — rather than splitting across warehouses.** `OrderItem.InventoryItemId` records exactly which `InventoryItem` a line reserved from, which is what makes cancellation able to release the *exact* reservation it made. Splitting a line across multiple warehouses would mean tracking multiple partial reservations per line for the same correctness, for a real but comparatively rare benefit (fulfilling an order that no single warehouse could cover alone); this project takes the simpler, more auditable trade-off.
- **Cancellation is a stricter service-level policy than what `Order.Cancel()` itself enforces.** The domain method only blocks `Delivered` (see Phase 2); `OrderService.CancelOrderAsync` additionally blocks `Shipped`, because by then the reservation has already been converted into a real stock decrement (via `Fulfill`, at the `Ship` transition) — cancelling cleanly at that point isn't possible without a proper return/refund flow, which is out of scope here. This is intentional layering: the domain entity enforces the outer bound that's always true; the service adds a tighter business rule on top.
- **`Ship()` is the one lifecycle transition with a real stock consequence**: it calls `InventoryItem.Fulfill()` for every line, converting the reservation into a permanent decrement. `Confirm`/`StartProcessing`/`Deliver` are pure status markers with no stock impact. Since Payments don't exist yet (Phase 9), `Confirm` is currently a manual Manager/Admin action rather than something triggered by a successful payment — it'll likely become payment-driven once that module lands.
- **`warehouses`/`inventory/*` endpoints exist even though they're not in the spec's literal endpoint list**, same reasoning as the order lifecycle action endpoints below: without them there's no way to create a warehouse or put stock into the system at all, making the rest of the Inventory module inert. Kept deliberately minimal (list + create for warehouses; no update/delete) rather than full CRUD, since nothing else calls for more.
- **`POST /orders/{id}/{confirm,process,ship,deliver}` also aren't in the spec's literal endpoint list** (only `/cancel` is) — but the order lifecycle (`Pending → Confirmed → Processing → Shipped → Delivered`) is explicitly required, and the `Order` entity's state machine from Phase 2 would otherwise be unreachable from the API. Matches the one action-endpoint pattern the spec does show (`POST /orders/{id}/cancel`), gated behind `ManagerOrAdmin` since customers shouldn't be able to mark their own order shipped.
- **A real, latent EF Core bug surfaced building this phase, worth remembering for anything else that creates child records from inside a domain method:** `InventoryItem.Fulfill/Adjust/TransferOut/TransferIn/Receive` each create an `InventoryMovement` via `Movements.Add(...)` internally — exactly the same "client-generated Guid key on an already-tracked parent" gotcha from Phase 5 (`ProductService`), just triggered from *inside* a domain entity instead of a service. The fix follows the same shape: these methods now *return* the `InventoryMovement` they create, and every caller (`InventoryService`, `OrderService`) explicitly does `_db.InventoryMovements.Add(returnedMovement)` rather than relying on the collection add alone. This one would have broken in production against real Postgres too — it's not a SQLite artifact — and testing caught it before manual verification did.
- **Tests moved from EF Core's own InMemory provider to SQLite in-memory mode.** Building this phase's tests, InMemory turned out unable to even materialize an `Order` (its `ShippingAddress` Complex Type crashes InMemory's query shaper) and silently skips real transactions and foreign-key enforcement — the last of which had been quietly letting `Cart`/`Order` tests reference nonexistent users. SQLite is a real relational database, so Complex Types, transactions, and FK constraints all behave correctly; it needed its own small set of provider-conditional accommodations in return (see `AppDbContext.OnModelCreating`): the Postgres-only `xmin` concurrency columns are unmapped rather than reconfigured under non-Postgres providers, and `DateTimeOffset` columns get a lossless `DateTime` conversion (every timestamp here is created via `.UtcNow`, so nothing is lost) because SQLite's provider won't translate `ORDER BY` on `DateTimeOffset` at all. None of this affects Postgres — verified by running every scenario below against a real containerized instance regardless.
- **`IPaymentGateway` (the swappable "provider" boundary) and `IPaymentService` (the Application-facing orchestrator controllers call) are deliberately two different interfaces**, not one — the spec's own suggested name (`IPaymentService`) maps to the *orchestrator* here, kept consistent with the project's `I{Noun}Service` naming for every other Application-facing service (`ICartService`, `IOrderService`, ...). The actually-swappable-for-Stripe piece is `IPaymentGateway`, mirroring how `IJwtTokenService` (Phase 4) is Infrastructure-internal while `IAuthService` is what the API depends on. Swapping in a real provider later means writing one `IPaymentGateway` implementation and changing one DI registration — `PaymentService`, `PaymentsController`, and the `Order`/`Payment` domain model don't change at all.
- **The fake gateway always succeeds** — it exists to unblock the order flow end-to-end, not to simulate a flaky processor. The failure path (`PaymentStatus.Failed`, retry re-using the same `Payment` row) is exercised by a controllable test double in `PaymentServiceTests` instead, which is more precise than trying to make the "real" fake conditionally fail via some magic amount.
- **A successful payment auto-confirms the order** (`Order.Confirm()`, only if it's still `Pending`) — closing the loop flagged as a TODO back in Phase 8, where `Confirm` was a manual Manager/Admin action because Payments didn't exist yet. This is the one place Payments and Orders are coupled; everything else about payment processing (charging, retry, status) is self-contained in `PaymentService`.
- **Retrying a failed payment reuses the same `Payment` row** rather than creating a new one — `Payment.OrderId` has a unique index (one payment per order, from Phase 3), so this isn't optional so much as it's the schema's own constraint; `PaymentService.CreatePaymentAsync` just makes the reuse explicit and intentional rather than something that would otherwise throw a constraint violation.
- **Enums serialize as strings, globally** (`JsonStringEnumConverter` registered once in `Program.cs`), not per-DTO. `ProductDto.Status` is a typed `ProductStatus`, and Swagger's generated schema automatically shows it as a string enum with no extra configuration — this benefits every future phase with an enum (`OrderStatus`, `PaymentStatus`, `StockMovementType`) for free.
- **Modular monolith, not microservices.** Module boundaries are enforced at the Application-service level so it can be split later if needed, but a single deployable is far easier to build, test, and reason about at this stage. See [Engineering Rules](#13-engineering-rules--non-goals).
- **Controller-based API, not minimal APIs.** With this many endpoints/modules, controllers plus filters/attributes give clearer organization than a large `Program.cs` full of `MapGet`/`MapPost` calls.
- **Single `EnterpriseCommerce.Tests` project with `Unit/`/`Integration/` folders**, rather than two separate test projects, to keep the solution simpler; integration tests are isolated by trait/category instead of assembly boundary.
- **`Directory.Build.props`** centralizes `TargetFramework`, `Nullable`, and `ImplicitUsings` so every project stays consistent without repeating MSBuild properties per `.csproj`.
- **`Product` has no persisted stock field.** Authoritative stock lives on `InventoryItem` (product × warehouse), so there's exactly one source of truth for "how many are available" instead of a `Product.StockQuantity` that can drift out of sync with the Inventory module. Total available stock across warehouses is a query-time aggregation, added when the Product API lands.
- **Stock mutation is guarded, not open properties.** `InventoryItem.QuantityOnHand`/`QuantityReserved` have private setters; every change goes through `Receive`/`Reserve`/`Release`/`Fulfill`/`Adjust`/`TransferOut`/`TransferIn`, each of which validates the invariant (e.g. can't reserve more than available) and appends an `InventoryMovement` audit record itself — so "every stock adjustment creates a history record" is enforced by the entity, not by callers remembering to do it.
- **`Order.Status` is a guarded state machine on the entity**, not a bare settable enum — `Confirm()/StartProcessing()/Ship()/Deliver()/Cancel()/Refund()` each check the current status and throw `InvalidOrderStateException` on an illegal transition (e.g. cancelling a delivered order). This keeps the lifecycle rule enforced in one place instead of scattered `if` checks in services/controllers.
- **`UserId` fields are plain `Guid`, with no navigation property to a `User` entity.** ASP.NET Core Identity's `ApplicationUser` is a framework type and lives in Infrastructure (Phase 4); Domain and Application only ever need the id, which keeps Domain free of any Identity/EF Core reference.
- **One value object for now: `Address`** (used for `Order.ShippingAddress`), implemented as an immutable C# `record` for structural equality. Money fields stay plain `decimal` rather than a `Money` value object — this project has one currency, so a wrapper type would add ceremony without solving a real problem yet.
- **`OrderItem`/order-time fields snapshot product name, SKU, and price** at the moment the order is created, rather than pointing back to live `Product` data — required so an order still reflects what the customer paid even if the catalog changes later, and so totals are computed from server-held snapshots rather than trusting anything the client sends.
- **One `AppDbContext` owns both ASP.NET Core Identity's tables and every domain entity**, rather than two separate contexts. A single migration history keeps the schema coherent; Domain stays Identity-agnostic regardless, since domain entities only ever hold a bare `Guid UserId` (see `ApplicationUser` in Infrastructure).
- **Concurrency tokens use PostgreSQL's `xmin` system column** (`Product`, `InventoryItem`, `Order`) instead of a maintained `byte[] RowVersion` column — Postgres already increments `xmin` on every row update, so mapping it as `IsRowVersion()` gets optimistic concurrency for free with no extra column or application code to keep in sync.
- **`Address` is mapped as an EF Core 8+ Complex Type** (`ComplexProperty`), not an owned entity — it's flattened into `ShippingAddress_*` columns on `Orders` with no separate table or shadow key, which is the more accurate mapping for a true value object.
- **Foreign keys default to `Restrict`**, with `Cascade` reserved for entities that have no independent lifecycle from their parent (`ProductImage`→`Product`, `CartItem`→`Cart`, `OrderItem`→`Order`, `InventoryMovement`→`InventoryItem`, `Payment`→`Order`). In particular, nothing cascades from `Product` — a product with order or inventory history can't be hard-deleted at the DB level, which is intentional: the "delete product" endpoint (added in Phase 5) will set `ProductStatus.Discontinued` rather than issue a `DELETE`.
- **`AppDbContextFactory` (`IDesignTimeDbContextFactory<AppDbContext>`)** lets `dotnet ef` build a context directly instead of loading the API's compiled host — see [§7 Database Migrations](#7-database-migrations) for why that also happens to be necessary on this machine.
- **API versioning is a route-prefix convention (`ApiControllerBase` → `api/v1/[controller]`), not the `Asp.Versioning` package.** The spec's actual requirement — v1 routes today, room for v2 later without breaking clients — is fully met by a shared base controller; a versioning library's content-negotiation/deprecation machinery isn't needed yet. A future v2 controller inherits a parallel `api/v2/[controller]` base and lives alongside v1 untouched.
- **No generic repository layer.** `AuthService` (and later Application-facing services) inject `AppDbContext` directly rather than going through an `IRepository<T>` wrapper — `DbSet<T>`/LINQ already *is* the repository/unit-of-work pattern, and the project's own engineering rules explicitly rule out adding an abstraction on top of an abstraction. The `Infrastructure/Repositories` folder stays reserved for a narrower, genuinely-justified case (e.g. a `Product` search/filter query worth encapsulating) if one shows up in Phase 5.
- **Refresh tokens store only a SHA-256 hash, never the raw value** — same reasoning as password hashing: a database leak shouldn't be enough to forge sessions. The raw token is returned to the client exactly once, at issuance.
- **A minimal exception handler (`DomainExceptionHandler`) and rate limiting/CORS were pulled forward from their originally-planned later phases** because Auth is the first phase with real endpoints, and unhandled exceptions or unrestricted `/auth/login` attempts would make it look broken from day one. Phase 10 (Validation & global exception handling) builds on `DomainExceptionHandler` rather than replacing it — adding FluentValidation-shaped 400s and richer `ProblemDetails` on top of the mapping already here.
- **FluentValidation replaces DataAnnotations for every high-value DTO** (Auth, Products, Categories, Cart, Orders/`AddressRequest`, and every query-parameter class) — chosen over DataAnnotations because it supports cross-field rules cleanly (`ProductQueryParametersValidator`'s `minPrice <= maxPrice`), composes nested objects/collections via `SetValidator`/`RuleForEach` instead of implementing `IValidatableObject`, and keeps validation logic out of the DTOs themselves. A handful of simple DTOs (`RefreshTokenRequest`, `CancelOrderRequest`, `AdjustInventoryRequest`, `TransferInventoryRequest`, `CreateWarehouseRequest`, `CreatePaymentRequest`) deliberately kept plain DataAnnotations instead — they're single-field-or-two request bodies where a dedicated validator class would be pure ceremony.
- **A single global `ValidationFilter` (`IAsyncActionFilter`), not per-action validation calls, merges both validation sources into one response shape.** It reads whatever DataAnnotations already put in `ModelState` (including ASP.NET Core's own implicit-required check for non-nullable reference type properties, since `Nullable` is enabled project-wide) and separately resolves an `IValidator<T>` for each action argument's runtime type via `IServiceProvider`, running it if one is registered. Both sources land in the same camelCase-keyed dictionary and produce one `{ title: "Validation failed", status: 400, errors: {...} }` body — matching the spec's literal example JSON — instead of two different shapes depending on which validation path happened to fire. `ApiBehaviorOptions.SuppressModelStateInvalidFilter = true` stops `[ApiController]`'s own automatic (and differently-shaped) 400 short-circuit from beating the filter to it.
- **`CreateOrderRequestValidator` doesn't add its own `NotNull()` rule for `ShippingAddress`.** ASP.NET Core's implicit-required behavior for non-nullable reference types already produces a ModelState error when it's missing from the JSON body; a matching FluentValidation rule would just duplicate that message. The nested `AddressRequestValidator` still runs via `SetValidator(...).When(x => x.ShippingAddress is not null)` for the case where it's present but invalid.
- **`DomainExceptionHandler` now writes through `IProblemDetailsService.TryWriteAsync`** instead of hand-rolling `WriteAsJsonAsync`, so the `CustomizeProblemDetails` callback registered in `AddProblemDetails(...)` (adds a `traceId` extension from `HttpContext.TraceIdentifier`) applies uniformly to every error response, not just ones this handler happens to construct a certain way. `NotFoundException` also grew a public `EntityName` property so 404 titles read as `"Product not found"` instead of a generic `"Not found"`.
- **Audit logging is two different mechanisms, not one, matched to what each kind of event actually is.** `AuditingSaveChangesInterceptor` (Infrastructure, an EF Core `SaveChangesInterceptor`) automatically writes an `AuditLog` row for every insert/update/delete on `Product`/`Category`/`Warehouse`/`Order`/`Payment`, appended into the *same* change set `SaveChanges` is about to persist — no extra round trip, and no risk of a service forgetting to log something it should have (the same reasoning already behind `InventoryItem`'s guarded stock methods, just applied at the EF Core layer since capturing "who" needs the current HTTP request). Auth events (login/register/failed login) aren't entity changes the interceptor can see — a failed login often writes nothing to the database at all — so those go through an explicit `IAuditService.LogAsync(...)` call from `AuthService` instead. Both paths converge on the same `AuditLog` table and the same `GET /auditlogs` endpoint.
- **`InventoryItem` is deliberately excluded from the automatic interceptor**, even though it's a `BaseEntity` subtype like the others — its stock changes already get a richer, purpose-built trail via `InventoryMovement` (reason, related order, transfer group; see Phase 8), and duplicating that into a second, less detailed generic log would be pure noise, not additional signal.
- **The interceptor's audited-type list is a curated allowlist (`HashSet<Type>`), not "every `BaseEntity` subtype" via a marker interface.** A marker interface makes it too easy for a future entity to end up audited by accident — Identity's `ApplicationUser` in particular must never be included, since a generic property diff would happily serialize its password hash. Explicit opt-in keeps that a conscious decision every time.
- **The audit diff only records properties that actually changed** (`PropertyEntry.IsModified`), skipping `RowVersion`/`CreatedAt`/`UpdatedAt` as pure bookkeeping — `RowVersion` doubly so, since it's Postgres's `xmin` system column and changes on literally every update regardless of what else did. Updating an order's status logs `{"Status": "Processing"} → {"Status": "Shipped"}`, not a wall of unrelated fields that happened to be sitting on the same row.
- **`Order.ShippingAddress`, an EF Core Complex Type, never appears in an audit diff** — complex properties surface through `EntityEntry.ComplexProperty(...)`, not the `EntityEntry.Properties` this interceptor reads, so they're structurally out of scope rather than filtered out by hand. Acceptable because a shipping address is set once at order creation (captured in that `Created` row's full snapshot) and never edited afterward in this app.
- **`ICurrentUserService` gained an `IpAddress` property** (`HttpContext.Connection.RemoteIpAddress`, Infrastructure's `CurrentUserService`) so both the interceptor and `AuditService` can stamp every row without either one taking a direct `IHttpContextAccessor` dependency. Unlike `UserId`/`Email`, it doesn't require an authenticated principal — available for the anonymous login/register requests `AuditService` also logs.
- **`IAuditService.LogAsync`'s `userId`/`userName` are optional overrides, defaulting to the ambient `ICurrentUserService` when omitted.** They exist because `AuthService`'s three call sites are all anonymous requests — at the moment a login attempt is checked or an account is created, there's no authenticated JWT principal on *that* request yet, so the ambient current-user would just be null. Every other conceivable future caller of `LogAsync` can ignore both parameters entirely.
- **`GET /auditlogs` is Admin-only**, one tier stricter than the `ManagerOrAdmin` policy every other management endpoint uses — it's the one endpoint that can expose *every* user's activity and IP address at once, not just the resources a Manager already has legitimate access to.
- **Background processing is two `BackgroundService`s, not a message broker.** A `Pending` order that's never paid needs *something* to eventually revisit it and release its stock reservation — nothing else in the request pipeline ever touches it again otherwise — and the `RefreshTokens` table grows by one row on every login/refresh with nothing to prune it. Both are periodic housekeeping against this app's own database, not cross-service event handling, so an in-process `BackgroundService` (via `IHostedService`) is the right-sized tool; a message broker (RabbitMQ/Azure Service Bus) would be solving a problem — decoupled services reacting to events — that doesn't exist yet in a modular monolith with one process. See [Engineering Rules](#13-engineering-rules--non-goals).
- **The actual logic lives in Application (`OrderService.CancelStaleOrdersAsync`, `IMaintenanceService.CleanupExpiredRefreshTokensAsync`), not in the `BackgroundService` classes themselves.** The `BackgroundService`s (Infrastructure) are thin: create a DI scope, resolve the scoped service, call one method, log the result. This keeps the actual business rule ("Pending for longer than X means auto-cancel") unit-testable the normal way, via `TestDbContextFactory`, instead of needing to spin up and tear down a hosted service's `ExecuteAsync` loop just to test what it does.
- **Every `BackgroundService` resolves its scoped dependencies through a fresh `IServiceScopeFactory.CreateScope()` on each pass**, never by injecting `IOrderService`/`IApplicationDbContext` directly into the hosted service's own constructor. A `BackgroundService` is registered as a singleton (one instance for the app's whole lifetime) while `AppDbContext` and everything built on top of it are scoped — injecting a scoped service directly into a singleton would either fail at startup (scope validation) or, worse, silently pin one `DbContext` instance for the app's entire lifetime, accumulating tracked entities and stale data forever. A scope per iteration is the standard, documented pattern for this exact situation.
- **`OrderService.CancelStaleOrdersAsync` reuses `CancelOrderAsync`'s exact stock-release logic** via a shared private `ReleaseReservedStockAsync` helper, rather than duplicating the reservation-release loop — a manual cancel and an automatic one should behave identically from inventory's point of view, and did before this refactor only by coincidence.
- **Cleanup uses `ExecuteDeleteAsync`, a single `DELETE ... WHERE`, instead of loading rows into memory to remove them** — consistent with "don't load full tables into memory" even though this specific query is already filtered and naturally small; there's no reason to materialize rows the operation is just going to delete anyway.
- **A revoked-but-not-yet-expired refresh token is eligible for cleanup on its own timeline, independent of its original `ExpiresAt`.** Rotation (Phase 4) revokes a token well before its natural 7-day expiry every time a client refreshes; waiting for that original expiry to also pass before cleaning it up would leave revoked rows sitting around for most of a week for no reason.
- **Both `BackgroundService`s log a warning and continue on the next interval if a single pass throws**, rather than letting the exception propagate and kill the hosted service for the app's remaining lifetime — one transient failure (e.g. a momentary DB hiccup) shouldn't permanently disable the whole cleanup job until the next deploy.
- **Integration tests boot the real `Program.cs` via `WebApplicationFactory<Program>`, substituting SQLite for Postgres the same way Application-layer unit tests already do** — same underlying reasoning (a real relational database, no Docker/CI dependency), applied one layer up. `Program.cs` needed exactly one addition for this to work at all: `public partial class Program { }` appended after the top-level statements, since those otherwise compile to an `internal` class invisible to `WebApplicationFactory<Program>` in the separate Tests assembly. Nothing about the app's actual behavior changed to make this possible.
- **Swapping `AppDbContext` to SQLite inside `CustomWebApplicationFactory` requires removing two service registrations, not one.** `AddDbContext<T>` is designed so multiple calls compose their configuration together via `IDbContextOptionsConfiguration<T>` (so unrelated code can each contribute config without stepping on each other) — removing only the resolved `DbContextOptions<AppDbContext>` descriptor leaves Program.cs's original `UseNpgsql(...)` configuration action still registered, which then runs *alongside* a newly-added `UseSqlite(...)` action against the same builder and throws "only a single database provider can be registered." Both `DbContextOptions<AppDbContext>` and `IDbContextOptionsConfiguration<AppDbContext>` have to be removed via `RemoveAll<T>()` before re-adding.
- **Integration tests run under an environment named "Testing", not "Development".** `Program.cs`'s dev-only block applies real EF Core migrations (Npgsql-specific SQL — `uuid`, `timestamp with time zone`, the `xmin`-mapped concurrency columns) and would fail outright against SQLite. Under any environment where `IsDevelopment()` is false, that whole block — including Swagger — is skipped automatically with no code changes needed, and `CustomWebApplicationFactory` calls `EnsureCreated()` + the same `DbInitializer.SeedAsync(...)` used in Development itself, by hand, from its `CreateHost` override.
- **The two Phase 12 `BackgroundService`s are explicitly disabled for integration tests**, not just incidentally idle. `WebApplicationFactory` starts the host — and therefore any `IHostedService` — as part of `CreateHost`, before the override gets a chance to run `EnsureCreated()` afterward; an enabled service's immediate first pass (see Phase 12) would query tables that don't exist yet. They're already covered by their own Application-layer tests, so nothing is lost by turning them off here.
- **All integration test classes share one `CustomWebApplicationFactory` via `ICollectionFixture`, and cache one access token per seeded role for the whole collection.** xUnit runs classes within a collection sequentially, so a plain (non-thread-safe) `Dictionary` cache is safe with no locking needed, and — more importantly — it keeps the number of real `/auth/login` calls low regardless of how many tests need a Manager or Admin token, which matters because the "auth" endpoints share a real 10-requests/minute rate limiter (Phase 4) that integration tests are just as subject to as any other client.
- **A real transactional-integrity bug in `InventoryService.TransferAsync` was caught writing its first dedicated tests, not found any other way**: `GetOrCreateInventoryItemAsync` persists a brand-new destination `InventoryItem` immediately (via its own internal `SaveChangesAsync`) before the source's `TransferOut(...)` call — which can throw `InsufficientStockException` — ever runs, so a failed transfer to a warehouse with no prior stock for that product left an empty `InventoryItem` row behind despite the operation as a whole having failed. Fixed the same way `OrderService.CreateOrderAsync` already handles its own multi-step write: an explicit `BeginTransactionAsync`/`CommitAsync` around the whole write, relying on EF Core's implicit rollback-on-dispose of an uncommitted transaction for the exception path — no `try`/`catch` needed.
- **The API container runs under `ASPNETCORE_ENVIRONMENT=Development` by default, and that's a deliberate choice specific to `docker-compose.yml` being a local/dev convenience stack, not a statement about how this app should run in a real deployment.** It's what makes `docker compose up` alone fully self-initializing (migrations + dev-account seeding), matching the same "dev convenience only, never runs outside Development" posture the auto-migrate block itself has always had (see Phase 3/§7). A real deployment would set a different environment name and apply migrations as its own deliberate, separate step — exactly what §7 already describes — rather than relying on anything Compose-specific.
- **The Dockerfile is a standard two-stage build (SDK → publish → copy into the much smaller `aspnet` runtime image), not a single-stage one.** The final image never contains the SDK, full source tree, or NuGet cache — only the published output — and runs as the base image's built-in non-root `app` user rather than root, standard container-hardening practice that costs nothing extra to do correctly from the start.
- **`docker-compose.yml`'s build context is the repository root, with the Dockerfile itself living next to the project it builds** (`src/EnterpriseCommerce.API/Dockerfile`, referenced via `dockerfile:` since Compose can't otherwise find it from a non-default location) — the root context is what lets the build stage `COPY` every project's `.csproj` (Domain/Application/Infrastructure/API) for a cached `dotnet restore` layer before copying application source, the standard layer-ordering trick for multi-project .NET Docker builds.
- **Postgres/Redis are addressed by Compose service name and container-internal port from inside the `api` service** (`Host=postgres;Port=5432`, `redis:6379`), never by `localhost` or by the host-side ports `POSTGRES_PORT`/`REDIS_PORT` remap them to — those overrides only ever affect reaching the databases *from the host machine* (e.g. `dotnet ef` running locally), never service-to-service traffic within the Compose network, which is a completely separate address space.
- **CI has no service containers to provision at all, a direct payoff of Phase 13's testing architecture.** Both the Application-layer unit tests and the `WebApplicationFactory`-driven integration tests substitute SQLite in-memory for Postgres, so `dotnet test` in CI needs nothing beyond a bare `ubuntu-latest` runner with the .NET SDK — no Postgres/Redis service containers, no health-check waiting, no connection-string wiring for CI specifically. That decision was made for local test speed and CI simplicity turned out to be a free side effect of it, not a separate design goal.
- **There's deliberately no deployment workflow yet.** This project has no real hosting target configured — no cloud account, no registry, no server to deploy to — and writing a CD workflow against a target that doesn't exist would be exactly the kind of half-finished implementation the project's own engineering rules rule out (see [§13](#13-engineering-rules--non-goals)). The `docker-build` CI job proves the image still builds on every change (the same thing a real deploy pipeline's first stage would do), but stops there — `push: false`, nothing published anywhere. A real deploy workflow is one call away once there's an actual target to point it at; see [Future Improvements](#14-future-improvements).
- **Code coverage is collected and uploaded as a CI artifact, but never gates the build.** `coverlet.collector` had been a test-project dependency since Phase 1 with nothing wired up to use it; CI is where that connection naturally belongs. A coverage-percentage threshold would actively work against this project's own stated testing philosophy (meaningful tests, not maximizing a number) — see [§10 Testing](#10-testing) and every phase's "not chasing exhaustive coverage" notes. The report is there to look at, not to fail a build over.
- **The `docker-build` CI job depends on `build-and-test` passing first (`needs:`), rather than running in parallel.** There's no reason to spend CI minutes building a Docker image for a commit whose tests already failed — cheap fail-fast ordering, not a technical requirement (the two jobs are otherwise fully independent).
- **The demo frontend is its own npm project (`frontend/`), not a page the backend serves.** The API is explicitly API-first — nothing in `src/EnterpriseCommerce.API` knows the frontend exists, there's no static-file middleware serving its build output, and it talks to the API purely over HTTP/CORS like any other client would. This keeps "backend" and "frontend demo" honestly separate rather than quietly coupling them.
- **TanStack Query, not hand-rolled `useEffect`+`useState` data fetching.** Every page needs the same three things — loading state, error state, and cache invalidation after a mutation (add to cart should update the header's cart badge immediately, confirming an order should update its own detail view) — and React Query gives all three for the cost of a `useQuery`/`useMutation` call instead of reimplementing them per page. It's a small, standard library for exactly this job, not a heavier state-management framework the "minimal demo" framing would argue against.
- **The frontend has its own TypeScript interfaces mirroring the backend's DTOs (`frontend/src/types/api.ts`), hand-maintained rather than generated.** A generated OpenAPI client would stay perfectly in sync, but adds a build step and a generator dependency for a "minimal demo" that touches maybe a dozen endpoints — hand-written interfaces are simpler to read and cheap enough to keep in sync by hand at this size. A larger frontend would make the opposite call.
- **A freshly-created product needs an explicit "add initial stock" step in the UI — this isn't optional polish, it's what makes the demo self-sufficient.** `Product` and `InventoryItem` are deliberately separate in the backend (see the product catalog design decisions above), so a brand-new product genuinely has zero stock everywhere until something adjusts it. Building the New Product flow without this meant a Manager could create a product no Customer could ever actually order — caught by driving the app end to end in a real browser (see Phase 16's write-up) rather than only type-checking it, exactly the gap that kind of verification exists to catch.
- **No silent refresh-token rotation in the frontend.** The backend issues one; this client stores only the access token and, on a 401, signs the user out rather than attempting a token refresh. Implementing rotation correctly — retrying the original request after a refresh, coordinating multiple in-flight requests during that refresh — is real complexity a demo client whose job is to exercise the API doesn't need to take on; the honest simple behavior (sign out, log back in) was chosen over a half-implemented refresh flow.
- **Currency is a per-product tag, not a multi-currency system.** `Product`/`Order`/`Payment` each carry an ISO 4217 `Currency` code (validated against a small curated allowlist in `Domain.Constants.Currencies`, not the full ISO 4217 table), and `Order`/`Payment` snapshot it from the cart/order at the moment they're created — the same reasoning as price snapshotting (see `OrderItem`/order-time fields above). There is deliberately no conversion between currencies anywhere in this app: no exchange rates, no base currency, no rounding-per-currency logic. A real multi-currency system needs all of that, correctly, including historical rate snapshots so a past order's total doesn't drift — that's a materially different, larger feature than "let a product be priced in more than one currency," and was scoped out explicitly rather than half-built.
- **A cart may only ever hold items in one currency — enforced at add-time, not checkout-time.** `CartService.AddItemAsync` checks the currency of whatever's already in the cart before allowing an add; a mismatch is a `BadRequestException`, not a silent conversion or a mixed-currency `Subtotal` that would be meaningless to sum. `Order.Currency` is then just the cart's (already-guaranteed-single) currency, snapshotted — `OrderService.CreateOrderAsync` doesn't need its own validation for this because the invariant is established earlier, at the only place items ever enter a cart.
- **A real, broad frontend bug was caught verifying this feature, unrelated to currency itself**: `lib/api.ts`'s error handling checked for `Content-Type: application/json` before parsing an error body, but every error response this API sends is `application/problem+json` (RFC 9457) — so every error the frontend ever displayed, since Phase 16, was the generic HTTP status text instead of the backend's actual message, with nothing in the console to hint at it. Found only because verification specifically checked that the *exact* backend message rendered for the new mixed-currency rejection, not just that some error appeared. See `frontend/README.md` for the full account — a good example of why testing "the UI works" and testing "the UI shows the right thing" are different bars.
- **`GET /orders/all` (Manager/Admin) is a separate endpoint and a separate query-parameters type from `GET /orders` (the customer-facing one), not the same endpoint with an optional `userId` bolted on.** `OrderQueryParameters` (customer-facing) is always scoped to the caller — a `UserId` field on it would be meaningless there and easy to mistake for something it isn't. `AdminOrderQueryParameters` is the same shape plus an optional `UserId` to narrow to one customer, used only by the privileged endpoint. Both delegate to the same private `GetPagedOrdersAsync` helper in `OrderService` — the duplication that actually mattered (pagination, sorting by `CreatedAt`, mapping) was factored out; the duplication that didn't (two small DTOs with different meanings) was kept separate on purpose.
- **`OrderDto.UserId` is the bare customer id, not their name or email** — added specifically so the Manager/Admin "All Orders" view can distinguish whose order is whose, but Domain/Application still never reference Identity directly (see `UserId` fields are plain `Guid` above). A future pass could snapshot an email onto `Order` the way `AuditLog` already snapshots `UserName` for the same underlying reason, but that's a deliberate, separate addition, not something this endpoint needed to unblock a Manager actually finding and managing orders.
- **This — and the currency feature above — were built after the original 17-phase plan wrapped, in response to actually using the finished app and finding real gaps** (an unusable-in-practice order-management flow; a hardcoded single currency). Both are documented here the same way every phase's decisions are, even though neither corresponds to a numbered phase in [Development Status](#development-status) — that log stays a record of the original plan specifically, not a history of every change since.
- **The frontend's display-currency switcher is deliberately display-only — it changes what a price *shows as*, never what a customer is actually charged.** A cart's currency, checkout, and every backend invariant from the currency feature above (single-currency-per-cart, Order/Payment snapshotting) stay completely untouched; the switcher lives entirely in the frontend, converting via a small static rate table for display purposes only. Real transactional multi-currency conversion — exchange-rate storage, historical rate snapshots so a past order's total never drifts, per-currency rounding — was offered as an explicit, larger option and declined in favor of this one; see `frontend/README.md` for the full account. Every converted price is labeled "(≈, priced in X)" whenever the display currency differs from the product's real one, specifically so it can never be mistaken for a price the customer will actually pay.
- More decisions are recorded here as each phase introduces them.

## 13. Engineering Rules / Non-Goals

This project deliberately does **not**: put business logic in controllers, hardcode credentials, store plaintext passwords, trust client-supplied prices, return EF entities directly from endpoints, load full tables into memory to filter/paginate, ignore concurrency or transactions, or split into microservices. It starts as a well-designed modular monolith; microservice extraction is a possible *future* phase, not a current goal.

## 14. Future Improvements

> Tracked and expanded as the project progresses (e.g. real payment provider integration, message broker migration, API v2, rate-limit tuning per plan, a real deployment target + CD workflow once one exists — see Phase 15's Design Decisions for why that's not built yet).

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

### Phase 2 — Domain Entities & Database Model ✅

**What was built:**
- 14 entities covering every table from the spec's data model: `Category`, `Product`, `ProductImage`, `Warehouse`, `InventoryItem`, `InventoryMovement`, `Cart`, `CartItem`, `Order`, `OrderItem`, `Payment`, `RefreshToken`, `AuditLog`, plus a shared `BaseEntity` (Id/CreatedAt/UpdatedAt).
- 4 enums: `ProductStatus`, `OrderStatus`, `PaymentStatus`, `StockMovementType`.
- 1 value object: `Address` (immutable record), used for `Order.ShippingAddress`.
- 6 domain exceptions: `DomainException` (base), `NotFoundException`, `InsufficientStockException`, `InvalidOrderStateException`, `DuplicateResourceException`, `InvalidQuantityException` — these get mapped to HTTP status codes by the global exception middleware in a later phase.
- `Domain.Constants.Roles` — the three role names (`Admin`, `Manager`, `Customer`) as constants shared between ASP.NET Core Identity role seeding and `[Authorize(Roles = ...)]` attributes later.
- Rich behavior on the two entities with real business rules: `Order` (guarded status transitions) and `InventoryItem` (guarded stock mutation with automatic audit trail). See [Design Decisions](#12-design-decisions) for why.
- 20 unit tests in `tests/EnterpriseCommerce.Tests/Unit/Domain/` covering the order lifecycle (including illegal transitions), inventory reserve/fulfill/adjust/transfer, and cart quantity validation — all passing, zero external dependencies (no DB needed to test business rules).

**Why:** This is the one layer with zero framework dependencies, so it's the cheapest place to put real business rules and the cheapest place to test them (no database, no HTTP, no mocks — just object construction and assertions). Putting the order state machine and stock-mutation guards here, rather than in Application services, means the invariants hold no matter what calls into them later.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx        # succeeds, 0 errors/warnings
dotnet test EnterpriseCommerce.slnx         # 20 passed, 0 failed
```
Worth opening `Order.cs` and `InventoryItem.cs` directly to see the guarded methods, and their matching tests in `OrderTests.cs` / `InventoryItemTests.cs` to see the specific edge cases already locked in (cancel-a-delivered-order, reserve-more-than-available, fulfill-more-than-reserved, zero/negative quantity).

### Phase 3 — PostgreSQL + EF Core ✅

**What was built:**
- `AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>` in `Infrastructure/Data`, adding a `DbSet<T>` for all 13 domain entities alongside Identity's own tables.
- `ApplicationUser`/`ApplicationRole` (Infrastructure/Authentication) — ASP.NET Core Identity's user/role types, extended with `FirstName`/`LastName`/`CreatedAt`. Domain entities reference users by `Guid UserId` only, never this type.
- 13 `IEntityTypeConfiguration<T>` classes (`Infrastructure/Data/Configurations`) covering every entity: max lengths, `decimal(18,2)` precision on money fields, unique indexes (`Product.Sku`, `Category.Slug`, `Warehouse.Code`, `(ProductId, WarehouseId)` on `InventoryItem`, `(CartId, ProductId)` on `CartItem`, one cart per user, `Order.OrderNumber`, a filtered-unique index on `Order.IdempotencyKey`), explicit `OnDelete` behavior per relationship, and `xmin`-based optimistic concurrency on `Product`/`InventoryItem`/`Order`.
- `Infrastructure/DependencyInjection.cs` — an `AddInfrastructure(IConfiguration)` extension wiring up `AddDbContext<AppDbContext>` (Npgsql) and `AddIdentity<ApplicationUser, ApplicationRole>`, called once from `Program.cs`. Fails fast at startup with a clear exception if `ConnectionStrings:DefaultConnection` isn't configured.
- `AppDbContextFactory` for design-time `dotnet ef` support independent of the API host.
- The `InitialCreate` migration — applied and verified against a real containerized Postgres (all 20 tables, correct indexes/constraints/cascade behavior spot-checked via `psql`).
- `docker-compose.yml` (Postgres only for now — Redis and the API container join in later phases) and `.env.example`.

**Why:** See [Design Decisions](#12-design-decisions) for the specific choices (single DbContext for Identity + domain, `xmin` concurrency, `Address` as a Complex Type, default-`Restrict` FKs). The broader reason to do the full schema now rather than splitting it further: one coherent initial migration is easier to reason about than schema churn spread across phases, and Identity's tables are just as much "the database model" as the domain tables are.

**A wrinkle worth knowing about:** this machine's Windows Application Control policy blocks freshly-built native `.exe` apphosts, which broke both `dotnet run` and `dotnet ef`. Fixed with `<UseAppHost>false</UseAppHost>` on the API project (so `dotnet run` launches via the `dotnet` muxer) and by pointing EF tooling's `--startup-project` at Infrastructure itself via `AppDbContextFactory`. Neither change affects runtime behavior or Docker/Linux environments — it's a local Windows dev-machine quirk, documented in [§4](#4-how-to-run-locally) in case it recurs.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx && dotnet test EnterpriseCommerce.slnx   # unaffected, still 20 passed

docker compose up -d postgres
dotnet ef database update --project src/EnterpriseCommerce.Infrastructure --startup-project src/EnterpriseCommerce.Infrastructure
docker exec <container-name> psql -U enterprise_commerce -d enterprise_commerce -c "\dt"   # 20 tables incl. AspNetUsers etc.

dotnet run --project src/EnterpriseCommerce.API   # starts cleanly; open /swagger
```

### Phase 4 — Authentication & Authorization ✅

**What was built:**
- JWT access tokens (15 min, HMAC-SHA256) + rotating opaque refresh tokens (7 days, stored only as a SHA-256 hash) — `JwtOptions`, `IJwtTokenService`/`JwtTokenService` in `Infrastructure/Authentication`.
- `IAuthService`/`AuthService`: register, login (via `SignInManager.CheckPasswordSignInAsync` for built-in lockout tracking), refresh (revoke-and-reissue), logout (revoke, idempotent), get-current-user. Application defines the interface + DTOs (`RegisterRequest`, `LoginRequest`, `RefreshTokenRequest`, `AuthResponse`, `UserDto`); Infrastructure implements it against `UserManager`/`SignInManager`/`AppDbContext`.
- `ICurrentUserService`/`CurrentUserService` — reads the authenticated user's id/email/roles off `HttpContext.User`'s claims, for any later service that needs "who is making this request" (Cart, Orders, Audit).
- `AuthController` (`POST /auth/register|login|refresh|logout`) and `UsersController` (`GET /users/me`), both under the new `ApiControllerBase` (`api/v1/[controller]` route convention).
- `DbInitializer`: seeds the three roles and one dev account per role (Development only — see [§8 Authentication](#8-authentication) for credentials); `Program.cs` also auto-applies pending migrations in Development for a zero-friction `dotnet run`.
- JWT bearer authentication + two named authorization policies (`AdminOnly`, `ManagerOrAdmin`) via `AddJwtAuthentication` (`API/Extensions`), overriding Identity's default cookie scheme.
- `DomainExceptionHandler` (`IExceptionHandler`) — minimal global exception handling pulled forward from Phase 10 (see [Design Decisions](#12-design-decisions)); maps `NotFoundException`→404, `DuplicateResourceException`→409, `InvalidCredentialsException`→401, other `DomainException`→400, anything else→500 with no leaked details.
- Rate limiting (10 req/min on `auth/*`, 100 req/min global per IP) and CORS (`Cors:AllowedOrigins`, empty by default, dev-configured for a future Vite frontend at `localhost:5173`).
- Swagger's "Authorize" button now works — a JWT bearer security scheme is registered so you can paste an access token and call authenticated endpoints straight from `/swagger`.
- 8 new unit tests (`JwtTokenServiceTests`, `RefreshTokenTests`) — 28 total, all passing.

**Why:** See [Design Decisions](#12-design-decisions) for the specific calls (route-prefix versioning instead of a package, no generic repository layer, hash-only refresh token storage, why exception handling/CORS/rate-limiting got pulled forward into this phase instead of waiting).

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx && dotnet test EnterpriseCommerce.slnx   # 0 errors, 28 passed

docker compose up -d postgres
dotnet run --project src/EnterpriseCommerce.API   # auto-migrates + seeds roles/dev users in Development
```
Then, against `/swagger` or curl:
- `POST /api/v1/auth/login` with the seeded admin credentials above → 200 with `accessToken`/`refreshToken`.
- `GET /api/v1/users/me` with no `Authorization` header → 401; with `Authorization: Bearer <accessToken>` → 200 with the profile.
- `POST /api/v1/auth/register` twice with the same email → second call 409. Password under 8 characters → 400.
- `POST /api/v1/auth/login` with a wrong password → 401.
- `POST /api/v1/auth/refresh` with a refresh token, then again with the *same* (now-rotated) token → second call 401 (proves rotation revokes the old token).
- `POST /api/v1/auth/logout`, then try to refresh with that same token → 401. Logout again with the same token → still 204 (idempotent).
- Hit `/api/v1/auth/login` more than 10 times in a minute → 429.

I ran every one of these against a real containerized Postgres before writing this up — see the transcript for the exact curl commands and responses.

### Phase 5 — Product & Category APIs ✅

**What was built:**
- `IApplicationDbContext` (`Application/Interfaces`) — the new abstraction described in [Design Decisions](#12-design-decisions), implemented by `AppDbContext`.
- `IProductService`/`ProductService` and `ICategoryService`/`CategoryService` in **Application** (not Infrastructure) — full CRUD, both registered via a new `Application/DependencyInjection.cs` (`AddApplication()`).
- `PagedResult<T>` (`Application/DTOs/Common`) — a reusable database-level pagination helper (`CountAsync` + `Skip/Take` as two queries, never materializing the full result set), matching the spec's exact response shape (`items`/`page`/`pageSize`/`totalItems`/`totalPages`).
- `ProductsController`/`CategoriesController`: `GET`/`GET by id` anonymous, `POST`/`PUT`/`DELETE` behind the `ManagerOrAdmin` policy from Phase 4. Query-level search (name+description), category-slug filter, min/max price filter, sort (`name`\|`price`\|`createdAt`, `asc`\|`desc`), and pagination — all translated to SQL, no in-memory filtering.
- `ProductMappings`/`CategoryMappings` (`Application/Mapping`) — the Entity→DTO projection expressions, reused by both the paged list and the by-id lookup so there's one definition of "what a ProductDto looks like."
- Global `JsonStringEnumConverter` registration so every enum (starting with `ProductStatus`) serializes as a string in both requests and Swagger's schema, with zero per-DTO code.
- 18 new tests: 12 `ProductServiceTests` + 6 `CategoryServiceTests`, run against EF Core's InMemory provider (no database needed) — 46 total, all passing.

**Why:** The headline decision is architectural — see [Design Decisions](#12-design-decisions) for why `ProductService`/`CategoryService` live in Application via `IApplicationDbContext`, unlike `AuthService`. Building this phase also surfaced a real, non-obvious EF Core change-tracking bug (documented in the same section) that will matter again for Cart and Orders.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx && dotnet test EnterpriseCommerce.slnx   # 0 errors, 46 passed

docker compose up -d postgres
dotnet run --project src/EnterpriseCommerce.API
```
Then, against `/swagger` or curl (as the seeded admin/customer from Phase 4):
- `POST /api/v1/categories` as Admin → 201; as Customer → 403; as anonymous → 401.
- `POST /api/v1/categories` twice with the same slug → second call 409.
- `POST /api/v1/products` with images, then `GET /api/v1/products?search=...` → matches on name or description.
- `GET /api/v1/products?category=electronics&minPrice=200&maxPrice=2000&sortBy=price&sortOrder=desc` → filtered, sorted correctly.
- `GET /api/v1/products?page=0` → 400 (pagination validated via `[ApiController]`'s automatic model validation).
- `DELETE /api/v1/products/{id}` as Manager → 204; the product disappears from `GET /api/v1/products` but `GET /api/v1/products/{id}` still returns it with `"status": "Discontinued"`.
- `DELETE /api/v1/categories/{id}` on a category that still has products → 400.
- Check `/swagger/v1/swagger.json`: `ProductStatus` shows as a string enum (`Draft`/`Active`/`Discontinued`), not an integer.

I ran all of this against a real containerized Postgres — see the transcript for the exact curl commands and responses, including the full diagnosis of the EF Core tracking bug caught along the way.

### Phase 6 — Redis Caching ✅

**What was built:**
- `ICacheService` (`Application/Interfaces`) — a provider-agnostic cache abstraction (get/set/remove plus an atomic version counter), implemented by `RedisCacheService` in Infrastructure.
- `CacheKeys` (`Application/Caching`) — centralizes cache key construction so read and invalidation paths can never drift apart.
- `ProductService`/`CategoryService` now cache-aside `GetPagedAsync`, `GetByIdAsync` (products only), and `GetAllAsync` (categories), with explicit invalidation wired into every `Create`/`Update`/`Delete` — including cross-invalidation (a product mutation also invalidates the category list's `ProductCount`; a category mutation also invalidates the product list, since `ProductDto.CategoryName` embeds it).
- `redis` joins `docker-compose.yml` alongside `postgres`.
- `FakeCacheService` (in-memory, Tests project) plus 10 new tests (`ProductServiceCachingTests`, `CategoryServiceCachingTests`) proving cache population, cache hits serving stale-vs-DB data, and invalidation on mutation — all without a real Redis instance. 56 tests total, all passing.

**Why:** See [Design Decisions](#12-design-decisions) for the version-counter invalidation strategy (avoids `SCAN`, which production Redis discourages), the best-effort/never-a-hard-dependency posture (with the honest numbers on degraded latency during a full outage), and the deliberate bounded-staleness trade-off on individually-cached products after a category rename.

**A process note worth recording:** partway through this phase, Smart App Control (see Phase 3's note on this) escalated from blocking only the API's apphost `.exe` to blocking `Infrastructure.dll` itself from loading — in *any* host, including `dotnet test`'s test runner — specifically once it started referencing `StackExchange.Redis`. This is a stricter, OS-level code-integrity block with no per-file exemption available (Microsoft's Smart App Control can only be turned off entirely, and only via a full OS reinstall). It resolved on its own after a period of time, most likely once Smart App Control's cloud reputation check for the new dependency completed — full test/build verification was confirmed working again before this phase was finished. Flagging it here because it could recur on this machine as later phases add more third-party packages.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx && dotnet test EnterpriseCommerce.slnx   # 0 errors, 56 passed

docker compose up -d   # now starts Postgres AND Redis
dotnet run --project src/EnterpriseCommerce.API
```
Then, against `/swagger` or curl:
- `GET /api/v1/products/{id}` twice, checking Redis directly (`docker exec <redis-container> redis-cli KEYS '*'`) — a `product:{id}` key appears with a ~5-minute TTL (`redis-cli TTL product:<id>`).
- Mutate that product via `PUT`, then `GET` it again immediately — the response reflects the update instantly (proves invalidation, not just a lucky TTL expiry).
- `GET /api/v1/products` twice with the same query string — second call is a cache hit (create a product directly in the DB and confirm the cached response doesn't include it until a mutation runs through the API and bumps the version).
- Stop the Redis container (`docker stop <redis-container>`) and confirm `GET /products`/`GET /categories` still return 200 with correct data — just uncached, and slower during the outage rather than erroring.

I ran every one of these against real Postgres + Redis containers, including deliberately stopping Redis mid-session to confirm graceful degradation, before writing this up.

### Phase 7 — Shopping Cart ✅

**What was built:**
- `ICartService`/`CartService` (Application, via `IApplicationDbContext` — same pattern as Products/Categories) with `GetCartAsync` (creates an empty cart on first access), `AddItemAsync` (additive, stock-checked), `UpdateItemQuantityAsync` (sets an exact quantity, stock-checked), `RemoveItemAsync`, `ClearCartAsync`.
- `CartDto`/`CartItemDto` (`Application/DTOs/Cart`) and `CartMappings` — `Subtotal`/line totals computed server-side from the *current* product price (a cart line is deliberately not a price snapshot, unlike an `OrderItem` will be in Phase 8).
- `CartController` under `/api/v1/cart`, entirely behind `[Authorize]` (no role restriction — any authenticated user has a cart), using `ICurrentUserService` from Phase 4 to resolve "whose cart" without the client ever passing a user id.
- 17 new tests covering the spec's explicit edge cases: out-of-stock product, a second add that would push a line over available stock, invalid/zero quantity, product not in cart, and independent carts per user. 73 tests total, all passing.

**Why:** Cart stock checks are deliberately non-reserving — see [Design Decisions](#12-design-decisions) for why holding stock the moment something enters a cart would be wrong, and why the actual reservation waits for order creation in Phase 8. This phase also reused the Phase 5 EF Core lesson directly (new `CartItem` added to an already-tracked `Cart` via `DbSet.Add`, not `cart.Items.Add(...)`) — exactly the scenario flagged as "will recur" back then.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx && dotnet test EnterpriseCommerce.slnx   # 0 errors, 73 passed

docker compose up -d
dotnet run --project src/EnterpriseCommerce.API
```
Then, as the seeded customer (no inventory endpoints exist yet — Phase 8 — so give a product stock directly via `psql` in the meantime, as I did for verification):
- `GET /api/v1/cart` with no `Authorization` header → 401.
- `POST /api/v1/cart/items` for a product with zero inventory → 400 `InsufficientStockException`.
- `POST /api/v1/cart/items` with `quantity: 2` twice for the same product → one line, quantity 4 (additive, not duplicated).
- A third add that would push the line's quantity past available stock → 400, and the cart is unchanged (verified — the failed add doesn't partially apply).
- `POST` with `quantity: 0` → 400 from `[Range(1, 1000)]` validation.
- `PUT /api/v1/cart/items/{productId}` with a new quantity → *sets* it exactly (not additive).
- `PUT`/`DELETE` on a product not in the cart → 404.
- `DELETE /api/v1/cart/items/{productId}` then `DELETE /api/v1/cart` → 204, cart is empty.

I ran the full flow against a real containerized Postgres (Redis too, for a complete environment) before writing this up — every case above, including the "second add exceeds stock" edge case, confirmed via curl.

### Phase 8 — Orders and Inventory ✅

The biggest phase so far — full inventory management plus orders with real transactional stock reservation.

**What was built:**
- **Inventory**: `IWarehouseService`/`IInventoryService` (Application, `IApplicationDbContext`) covering warehouse create/list, stock adjustment (`InventoryItem.Adjust`, creating the `InventoryItem` on first use), warehouse-to-warehouse transfer (`TransferOut`/`TransferIn`, correlated by a `transferGroupId`), and paginated movement history with `productId`/`warehouseId` filters. `WarehousesController`/`InventoryController`, both `ManagerOrAdmin`-only.
- **Orders**: `IOrderService`/`OrderService` covering checkout (`CreateOrderAsync`, inside an explicit transaction), listing/fetching with ownership enforcement, cancellation with stock release, and the full `Confirm → Process → Ship → Deliver` lifecycle — all built on the `Order`/`InventoryItem` guarded state-machine methods from Phase 2. `OrdersController` at `/api/v1/orders`.
- **Schema**: one new migration adding `OrderItem.InventoryItemId` (nullable FK to `InventoryItem`) — the piece that makes "release exactly what this order reserved" possible on cancellation.
- **Idempotency**: `Idempotency-Key` header support on `POST /orders`, verified end-to-end — a replayed request returns the original order rather than creating a second one.
- 21 new tests (`OrderServiceTests`) covering the spec's explicit edge cases — insufficient stock, discontinued product, duplicate order request, non-existent product, ownership isolation, cancelled/delivered/shipped-order rules — plus the full lifecycle proving stock is actually decremented (not just released) on shipment. 87 tests total, all passing.
- Test infrastructure switched from EF Core's InMemory provider to SQLite in-memory mode, and in the process of getting that working, this phase caught and fixed a real latent bug in `InventoryItem`'s movement-recording that would have broken in production too — see [Design Decisions](#12-design-decisions) for the full account of both.

**Why:** This phase has more consequential design decisions than any before it — single-warehouse-per-line reservation (and why `OrderItem.InventoryItemId` exists because of it), the stricter-than-the-domain-entity service-level cancellation policy, why `Ship` is the one lifecycle step with a real stock consequence, and why `warehouses`/`inventory/*`/the four lifecycle action endpoints exist despite not being in the spec's literal endpoint list. All covered in [Design Decisions](#12-design-decisions) — worth reading in full for this phase.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx && dotnet test EnterpriseCommerce.slnx   # 0 errors, 87 passed

docker compose up -d
dotnet run --project src/EnterpriseCommerce.API
```
Then, as Admin/Manager and the seeded customer:
- Create a warehouse, a category, a product, then `POST /inventory/adjust` to give it stock — confirms up in `GET /inventory/{productId}` and `GET /inventory/movements`.
- Add the product to the customer's cart, `POST /orders` with an `Idempotency-Key` header → 201, cart is now empty, `GET /inventory/{productId}` shows the quantity reserved (not yet decremented from on-hand).
- Repeat the exact same `POST /orders` request with the same `Idempotency-Key` → same order id back, still only one order total.
- `POST /orders/{id}/confirm` → `/process` → `/ship` (Manager/Admin only — customer gets 403) → inventory now shows on-hand actually decremented and reserved back to zero.
- `POST /orders/{id}/cancel` on that same (now Shipped) order → 400, shipped orders can't be cancelled.
- A fresh order, cancelled while still Pending → 200, and the reservation is released (available stock goes back up).
- A different customer account fetching someone else's order → 404 (not 403); a Manager/Admin fetching it → 200.
- `POST /inventory/transfer` between two warehouses → stock moves atomically; `GET /inventory/{productId}` shows both warehouses' updated quantities.

I ran every one of these against a real containerized Postgres — including the `Ship` step specifically, since that's the exact flow where the `InventoryMovement` tracking bug lived, to confirm the fix holds outside of SQLite too.

### Phase 9 — Payments ✅

**What was built:**
- `IPaymentGateway` (Application) / `FakePaymentGateway` (`Infrastructure/ExternalServices` — the folder scaffolded back in Phase 1 for exactly this) — the swappable payment-processor boundary. Always succeeds; returns a fake provider reference.
- `IPaymentService`/`PaymentService` (Application, `IApplicationDbContext`) — the orchestrator `PaymentsController` calls: looks up the order (with the same ownership rule as `OrderService`), guards against paying a cancelled/refunded order or one already successfully paid, charges the order's server-computed `Total` via `IPaymentGateway`, records the outcome, and auto-confirms the order on success.
- `PaymentsController`: `POST /api/v1/payments` (`{ orderId }` only — no amount field), `GET /api/v1/payments/{id}`.
- 10 new tests (`PaymentServiceTests`), including a controllable `TestPaymentGateway` double that can simulate a failed charge — something the always-succeeding production fake can't exercise on its own. 97 tests total, all passing.

**Why:** The two-interface split (`IPaymentGateway` vs. `IPaymentService`) and why the fake gateway doesn't simulate failures itself are both in [Design Decisions](#12-design-decisions), along with why a successful payment auto-confirms the order — the one deliberate coupling point between this phase and Phase 8's order lifecycle.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx && dotnet test EnterpriseCommerce.slnx   # 0 errors, 97 passed

docker compose up -d
dotnet run --project src/EnterpriseCommerce.API
```
Then, as the seeded customer (with a Pending order from checkout):
- `POST /api/v1/payments` with that order's id → 201, `status: "Successful"`, `amount` equals the order's `Total`. `GET /api/v1/orders/{id}` right after → `status: "Confirmed"`.
- `POST /api/v1/payments` again for the same order → 409, already paid.
- `POST /api/v1/payments` for a cancelled order → 400. For a non-existent order → 404.
- `GET /api/v1/payments/{id}` as a different customer account → 404 (not 403); as Manager/Admin → 200.

I ran all of this against a real containerized Postgres, including confirming the order actually flips to `Confirmed` immediately after a successful charge, before writing this up.

### Phase 10 — Validation, Global Exception Handling & ProblemDetails ✅

**What was built:**
- FluentValidation validators (`Application/Validators/{Auth,Products,Categories,Cart,Orders,Inventory}`) for every high-value DTO: `RegisterRequest`/`LoginRequest`, `CreateProductRequest`/`UpdateProductRequest`/`ProductImageRequest`/`ProductQueryParameters`, `CreateCategoryRequest`/`UpdateCategoryRequest`, `AddCartItemRequest`/`UpdateCartItemRequest`, `CreateOrderRequest`/`AddressRequest`/`OrderQueryParameters`, `InventoryQueryParameters`/`InventoryMovementQueryParameters`. DataAnnotations stripped from each once its validator existed; the handful of simple DTOs deliberately kept on DataAnnotations are untouched.
- `ValidationFilter` (`API/Filters`, `IAsyncActionFilter`) — merges ModelState (leftover DataAnnotations + ASP.NET Core's implicit non-nullable-reference-type required checks) with FluentValidation results for any action argument that has a registered `IValidator<T>`, into one `{ title: "Validation failed", status: 400, errors: { camelCaseProperty: [...] } }` response. Registered globally via `AddControllers(options => options.Filters.Add<ValidationFilter>())`; `ApiBehaviorOptions.SuppressModelStateInvalidFilter = true` stops `[ApiController]`'s own automatic 400 from firing first.
- `services.AddValidatorsFromAssembly(...)` (Application `DependencyInjection`) registers every validator above with DI in one call.
- `NotFoundException.EntityName` (new public property) and `DomainExceptionHandler` upgraded to write through `IProblemDetailsService.TryWriteAsync` with a `CustomizeProblemDetails` callback (registered in `AddProblemDetails(...)`) that adds a `traceId` extension to every ProblemDetails response, error or not. 404s now say e.g. `"Product not found"` instead of the generic `"Not found"`.
- 26 new tests (`Unit/Validators`) covering the more interesting validation rules: `RegisterRequestValidator`'s password complexity (length/uppercase/lowercase/digit, tested individually), `CreateProductRequestValidator`'s SKU regex (valid vs. disallowed characters), and `ProductQueryParametersValidator`'s cross-field `minPrice <= maxPrice` rule. 123 tests total, all passing — not chasing exhaustive coverage of every validator, per the spec's own guidance.

**Why:** See [Design Decisions](#12-design-decisions) for the full reasoning — why FluentValidation over DataAnnotations, why a single global filter instead of per-action calls, why `CreateOrderRequestValidator` skips a redundant `NotNull()` on `ShippingAddress`, and why the exception handler moved to `IProblemDetailsService`.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx && dotnet test EnterpriseCommerce.slnx   # 0 errors, 123 passed

docker compose up -d
dotnet run --project src/EnterpriseCommerce.API
```
- `POST /api/v1/auth/register` with an invalid email, a weak password, and a blank first name in one request → 400, `errors` has all three keys (`email`, `password` with multiple messages, `firstName`) in one response.
- `POST /api/v1/products` (as Manager/Admin) with a SKU containing a space or `#` → 400, `sku: ["SKU may only contain letters, numbers, and hyphens."]`. A valid SKU → 201.
- `GET /api/v1/products?minPrice=100&maxPrice=10` → 400, cross-field error on `minPrice`. `?pageSize=500` → 400, range error on `pageSize`.
- `POST /api/v1/auth/refresh` with an empty body → 400, same `{ title, status, errors }` shape as the FluentValidation-driven examples above, proving the DataAnnotations path and the FluentValidation path converge on one response format.
- `GET /api/v1/products/{random-guid}` → 404 with `title: "Product not found"` and a `traceId` field.
- `POST /api/v1/orders` with an empty body (missing `shippingAddress`) → 400, exactly one message under `shippingAddress` (not two) — confirms the implicit-required/FluentValidation overlap was actually resolved, not just hidden.

I ran all of this against a real containerized Postgres + Redis, including a full happy-path checkout (category → product → warehouse → stock → cart → order with an `Idempotency-Key` header) to confirm the new filter doesn't interfere with valid requests anywhere in that chain, before writing this up.

### Phase 11 — Audit Logging ✅

**What was built:**
- `AuditingSaveChangesInterceptor` (`Infrastructure/Data/Interceptors`, an EF Core `SaveChangesInterceptor`) — automatically writes an `AuditLog` row for every Added/Modified/Deleted entity of type `Product`, `Category`, `Warehouse`, `Order`, or `Payment`, appended into the same `SaveChanges` call that persists the underlying change. Diffs only actually-changed properties (skipping `RowVersion`/`CreatedAt`/`UpdatedAt` as bookkeeping noise) and serializes them as JSON, with enums as their name rather than a bare number.
- `IAuditService`/`AuditService` (Application, `IApplicationDbContext` + `ICurrentUserService`) — the explicit-call counterpart for events the interceptor can't see: `AuthService` now calls `LogAsync(...)` on register, successful login, and failed login (both "no such account" and "wrong password"/"locked out"), including cases where nothing else is persisted to the database at all.
- `ICurrentUserService` gained an `IpAddress` property (`CurrentUserService`, Infrastructure — `HttpContext.Connection.RemoteIpAddress`), available even for the anonymous requests Auth's audit calls come from.
- `GET /api/v1/auditlogs` (`AuditLogsController`, Admin-only) — paginated, filterable by `entityName`, `entityId`, `userId`, `action`, and a `from`/`to` date range, backed by `AuditLogQueryParametersValidator`'s cross-field `from <= to` rule (same FluentValidation pattern as every other query-parameter DTO from Phase 10).
- `AppDbContext`'s registration switched to the service-provider-aware `AddDbContext<T>((sp, options) => ...)` overload specifically so the interceptor — itself scoped, so it can resolve the per-request `ICurrentUserService` — gets attached per DbContext instance rather than shared as a singleton.
- 12 new tests: `AuditingSaveChangesInterceptorTests` (`Unit/Infrastructure`) covering Created/Updated/Deleted capture, the changed-properties-only diff, and confirming `InventoryItem` is excluded; `AuditServiceTests` (`Unit/Application`) covering the current-user default, the explicit userId/userName override, JSON serialization, and query filtering; plus a small `AuditLogQueryParametersValidatorTests`. 135 tests total, all passing.

**Why:** See [Design Decisions](#12-design-decisions) for the full reasoning — why this is two mechanisms instead of one, why `InventoryItem` is deliberately excluded despite being just as much a `BaseEntity` as the others, why the audited-type list is a curated allowlist rather than a marker interface, and why `GET /auditlogs` is Admin-only rather than the `ManagerOrAdmin` every other management endpoint uses.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx && dotnet test EnterpriseCommerce.slnx   # 0 errors, 135 passed

docker compose up -d
dotnet run --project src/EnterpriseCommerce.API
```
- Register, then log in with a wrong password, then log in with a nonexistent email, then log in correctly — as Admin, `GET /api/v1/auditlogs` shows all four as separate rows (`Register`, `LoginFailed` ×2 with different `newValues.Reason`, `Login`), each with the right `userId`/`userName`/`ipAddress`, newest first.
- As Manager/Admin, create a category then a product then update its price — `GET /api/v1/auditlogs?entityName=Product` shows a `Created` row with a full field snapshot and a separate `Updated` row whose `oldValues`/`newValues` contain *only* `Price`, not every field.
- Create an order, then confirm it as Manager/Admin — the `Updated` row's diff is exactly `{"Status":"Pending"} → {"Status":"Confirmed"}`.
- Adjust inventory stock for a product — confirm no corresponding `AuditLog` row appears for `InventoryItem` (its own `InventoryMovement` history already covers it; `GET /api/v1/inventory/movements` is the right place to look instead).
- `GET /api/v1/auditlogs` as Manager → 403. As unauthenticated → 401. As Admin with `from` after `to` → 400 with the same `{ title, status, errors }` shape as every other validated query.

I ran all of this against a real containerized Postgres + Redis end-to-end, including a full checkout (category → product → warehouse → stock → cart → order → confirm) specifically to see the Order status-transition diff render correctly, before writing this up.

### Phase 12 — Background Services ✅

**What was built:**
- `IOrderService.CancelStaleOrdersAsync(TimeSpan olderThan, ...)` (Application) — finds every `Pending` order older than the threshold, cancels it, and releases its stock reservation via the same `ReleaseReservedStockAsync` helper `CancelOrderAsync` now also uses (extracted from it, not duplicated).
- `IMaintenanceService`/`MaintenanceService` (Application, `IApplicationDbContext` only) — `CleanupExpiredRefreshTokensAsync(TimeSpan retention, ...)` purges refresh tokens that have been expired *or* revoked for longer than the retention window, via a single `ExecuteDeleteAsync()` (no rows loaded into memory just to remove them).
- `StaleOrderCancellationService` / `RefreshTokenCleanupService` (`Infrastructure/BackgroundServices`, both `BackgroundService`) — thin hosted services: each creates a fresh DI scope per pass (`IServiceScopeFactory`), resolves the one scoped Application service it needs, calls one method, logs the result, and catches/logs any exception so a single failed pass doesn't kill the hosted service for good. Both use a `PeriodicTimer` and are individually configurable (`Enabled`, `CheckInterval`, plus `OrderTimeout`/`RetentionPeriod`) via `appsettings.json`'s new `BackgroundServices` section.
- `AppDbContext` registration was already on the service-provider-aware `AddDbContext` overload from Phase 11 — both new hosted services follow the same "scope per unit of work" pattern already established there for the audit interceptor.
- 7 new tests: `OrderServiceTests` gained cases for an old Pending order being cancelled with stock released, a recent one being left alone, and an old-but-already-Confirmed one being left alone (only `Pending` is eligible); `MaintenanceServiceTests` covers a long-expired token being deleted, a recently-expired one being kept, a still-active one being kept, and a revoked-well-before-natural-expiry token being deleted on its own timeline. 142 tests total, all passing.

**Why:** See [Design Decisions](#12-design-decisions) for the full reasoning — why this is two in-process `BackgroundService`s rather than a message broker, why the business logic lives in Application and not in the hosted service classes themselves, why every pass resolves its dependencies through a fresh DI scope instead of constructor injection, and why a revoked token doesn't wait for its original expiry before becoming eligible for cleanup.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx && dotnet test EnterpriseCommerce.slnx   # 0 errors, 142 passed

docker compose up -d
dotnet run --project src/EnterpriseCommerce.API
```
- Create an order and leave it `Pending` (don't pay it). After `OrderTimeout` + one `CheckInterval` have passed (5 min / 30 min by default — override both via `BackgroundServices__StaleOrderCancellation__OrderTimeout`/`CheckInterval` env vars to shrink the wait for a demo), `GET /api/v1/orders/{id}` shows `status: "Cancelled"` with `cancellationReason: "Automatically cancelled — payment was not received within the allotted time."`, and `GET /api/v1/inventory/{productId}` shows the reservation released back to `quantityAvailable`.
- As Admin, `GET /api/v1/auditlogs?entityName=Order&entityId={id}` shows the automatic cancellation as a second `Updated` row with `userId`/`userName`/`ipAddress` all `null` — an honest record that no HTTP request drove this change.
- Log in, then log out (revokes that refresh token). After `RetentionPeriod` + one `CheckInterval` have passed, the row is gone — verified directly against Postgres (`SELECT * FROM "RefreshTokens" WHERE ...`) since there's no dedicated endpoint for listing them.
- Set `BackgroundServices:StaleOrderCancellation:Enabled` (or the other service's) to `false` and confirm the API still starts normally and logs that the service is disabled, rather than looping anyway.

I ran all of this against a real containerized Postgres + Redis with both intervals temporarily shortened via environment variables (never touching the checked-in defaults), confirming both the order cancellation and the refresh-token purge actually happened — including the exact audit-log shape for the automatic cancellation — before writing this up.

### Phase 13 — Unit/Integration Testing Expansion ✅

**What was built:**
- `Integration/` (new): `CustomWebApplicationFactory` boots the real `Program.cs` — real DI container, real middleware pipeline — against a SQLite in-memory `AppDbContext` instead of Postgres, under a "Testing" environment so `Program.cs`'s Development-only migrate/seed block never runs (would fail against SQLite; `EnsureCreated()` + `DbInitializer.SeedAsync(...)` are called by hand instead). `ApiTestCollection`/`IntegrationTestBase` share one factory instance and one cached access token per seeded role across the whole collection.
- `AuthEndpointsTests`, `ValidationPipelineTests`, `ExceptionHandlingTests`, `OrderCheckoutFlowTests` (12 tests) — drive the API with real `HttpClient` requests, covering exactly the things no Application-layer unit test can: JWT authentication and role-based authorization actually enforcing 401/403 over HTTP, `ValidationFilter` producing the `{ title, status, errors }` shape from a real request body, `DomainExceptionHandler` producing an enriched 404 with a `traceId`, and one complete checkout (register → catalog setup → cart → order → confirm) verified end to end including the resulting audit trail.
- `InventoryServiceTests` (12 tests, `Unit/Application`) — a real coverage gap closed: `AdjustAsync`, `TransferAsync`, `GetByProductAsync`, and `GetMovementsAsync` had no dedicated tests at all before this phase, despite `Adjust`/`Transfer` being some of the more intricate domain-guarded logic in the app.
- A real bug found and fixed in the process: `InventoryService.TransferAsync` could leave a stray, empty `InventoryItem` behind at the destination warehouse when the transfer failed partway through (insufficient stock at the source) — see [Design Decisions](#12-design-decisions) for the root cause and fix (an explicit transaction, mirroring `CreateOrderAsync`'s existing pattern).
- 166 tests total, all passing (up from 142).

**Why:** See [Design Decisions](#12-design-decisions) for the full reasoning — why integration tests are a structurally different kind of test from everything before them in this project, the two-descriptor DbContext-swap gotcha, why "Testing" rather than "Development" as the test environment, why the two `BackgroundService`s are explicitly disabled here, and the full account of the `TransferAsync` bug.

**What to test:**
```bash
dotnet build EnterpriseCommerce.slnx && dotnet test EnterpriseCommerce.slnx   # 0 errors, 166 passed
```
No Docker/Postgres needed for any of this — that's the point of both the Application-layer SQLite substitution (existing) and the new integration-test one. Everything above runs via `dotnet test` alone. I additionally re-verified the `TransferAsync` fix specifically against a real containerized Postgres (a transfer exceeding available stock now leaves no destination `InventoryItem` row at all, and a normal successful transfer afterward still works correctly) before writing this up, since a fix motivated by a SQLite-run test deserved confirmation it holds against the database this app actually deploys on.

### Phase 14 — Docker ✅

**What was built:**
- `src/EnterpriseCommerce.API/Dockerfile` — a two-stage build: `dotnet publish` in the `mcr.microsoft.com/dotnet/sdk:10.0` image, copied into the much smaller `mcr.microsoft.com/dotnet/aspnet:10.0` runtime image (no SDK, no source, no NuGet cache in the final image), running as the base image's built-in non-root `app` user. Project files are copied and restored before application source, so a code-only change reuses the cached restore layer on rebuild.
- `docker-compose.yml` gained an `api` service, completing the stack alongside the `postgres`/`redis` services from earlier phases — `docker compose up` (or `up -d --build`) now brings up all three with one command, the `api` service waiting on both dependencies' health checks before starting. Reaches Postgres/Redis by Compose service name and container-internal port (`postgres:5432`, `redis:6379`), independent of whatever `POSTGRES_PORT`/`REDIS_PORT` remap them to on the host.
- `.dockerignore` (new) — keeps `bin/`/`obj/`/`.git/`/`tests/`/local secrets out of the build context.
- `.env.example` gained `API_PORT` (host-side port for the API container) and `ASPNETCORE_ENVIRONMENT` (defaults to `Development`, which is what makes the containerized stack self-initializing — see [Design Decisions](#12-design-decisions)).
- README §4/§5 rewritten: §4 ("How to Run Locally") now explicitly starts only `postgres redis` via Compose, since a bare `docker compose up` would otherwise also build and start a *second* API alongside one you're running locally via `dotnet run`, on the same port; §5 documents the fully-containerized path.

**Why:** See [Design Decisions](#12-design-decisions) for the full reasoning — why the container defaults to `Development` (and why that's specific to this being a local/dev Compose stack, not a statement about production), the two-stage/non-root Dockerfile choices, why the build context is the repo root, and why service-to-service addressing never uses the host-side port overrides.

**What to test:**
```bash
docker compose up -d --build
# wait for the api container to report healthy dependencies and start listening
```
- `docker logs enterprise-commerce-api` shows migrations applying and the dev accounts (admin/manager/customer) being seeded automatically — no manual `dotnet ef database update` step for this path.
- `curl http://localhost:8080/swagger/v1/swagger.json` (or `${API_PORT}`) → 200.
- Log in as a seeded account, create a category, list products — confirms the containerized API is really talking to the containerized Postgres *and* Redis (check `docker exec enterprise-commerce-redis redis-cli KEYS "*"` for the resulting cache keys) end to end, not degrading silently.
- `GET /api/v1/auditlogs` as Admin shows the category creation, proving the audit interceptor works inside the container too.
- `docker exec enterprise-commerce-api whoami` → `app`, not `root`.
- `docker compose restart api` (or a full `down` + `up` without `-v`, which keeps the named volumes) comes back up cleanly against the existing database — both the migration and the seeding are idempotent, so nothing errors or duplicates on a second run.

I ran all of this against the real, fully-containerized stack — build, fresh start, functional verification (auth, catalog, cache, audit), non-root confirmation, and a restart — before writing this up, then tore it down (`docker compose down -v`) and removed the throwaway image built for that verification.

### Phase 15 — GitHub Actions CI/CD ✅

**What was built:**
- `.github/workflows/ci.yml` — runs on every push to `master` and every pull request targeting it, with a concurrency group that cancels a still-running CI run when a newer commit supersedes it.
  - **Build & Test**: restore → build (Release) → run the full 166-test suite with coverage collection, on a bare `ubuntu-latest` runner — no service containers, since every test (unit and integration alike) already runs against SQLite in-memory (Phase 8/13). Uploads test results (`.trx`) and the coverage report as a build artifact.
  - **Docker Build**: depends on Build & Test passing, then builds `src/EnterpriseCommerce.API/Dockerfile` with GitHub Actions' layer cache (`docker/build-push-action` with `push: false`) purely as a "does the image still build" check on every change.
- No deployment workflow — deliberately. See [Design Decisions](#12-design-decisions) for why, and [Future Improvements](#14-future-improvements) for where it's tracked.

**Why:** See [Design Decisions](#12-design-decisions) for the full reasoning — why CI needs no service containers at all (a direct payoff of the Phase 13 testing architecture, not a separate CI-specific design goal), why coverage is collected but never gates the build, and why `docker-build` depends on `build-and-test` rather than running in parallel.

**What to test:**
```bash
# Every command the workflow runs, exactly as it runs them:
dotnet restore EnterpriseCommerce.slnx
dotnet build EnterpriseCommerce.slnx --no-restore --configuration Release
dotnet test EnterpriseCommerce.slnx --no-build --configuration Release --collect:"XPlat Code Coverage" --results-directory ./coverage --logger "trx;LogFileName=test-results.trx"
docker build -f src/EnterpriseCommerce.API/Dockerfile .
```
All four should succeed with 0 warnings/errors and 166 tests passing — I ran exactly these commands locally (this repository has no GitHub remote configured yet, so the workflow itself has never actually executed on GitHub's infrastructure; this is the closest verification available without one) before writing this up, and validated `ci.yml`'s YAML with a parser as an extra sanity check. Once this repo has a remote and a push reaches GitHub, the Actions tab is the next place to confirm the real thing.

*Later fix:* after the repository went to GitHub, the Actions tab showed no runs at all. The workflow listened for pushes to `master`, but the repository's branch is `main`, so it never triggered. It now targets `main`, and the same change added a vulnerable-package check to the build and patched the ASP.NET Core Identity and `Microsoft.Bcl.Cryptography` packages it flagged.

This phase specifically was always going to be constrained by something outside this repository's own control — a GitHub remote to actually run the workflow against. It went as far as it honestly could without one: a correct, locally-verified workflow definition, ready to run the moment this repo has somewhere to push to.

### Phase 16 — Demo Frontend ✅

**What was built:**
- `frontend/` — a new Vite + React 19 + TypeScript project (see `frontend/README.md` for full details), styled with Tailwind CSS v4 (`@tailwindcss/vite`, no separate config file needed), routed with React Router, and using TanStack Query for all server-state (loading/error states, cache invalidation on mutation).
- `lib/api.ts` (typed fetch client, bearer token + ProblemDetails-aware error handling) and `lib/auth.tsx` (`AuthContext`/`useAuth`) — the two pieces every page builds on.
- `types/api.ts` — hand-maintained TypeScript interfaces mirroring the backend's DTOs field-for-field.
- Pages: Login, Register, Products (search/category filter/pagination, Add to cart), New Product (Manager/Admin-only — inline category quick-create, then a follow-up "add initial stock" step with inline warehouse quick-create, so a freshly-created product can actually be ordered), Cart (quantity edit/remove, checkout with a generated `Idempotency-Key`), Orders (list), Order Detail (items/address/status, Cancel for the owner while cancellable, Confirm/Start processing/Ship/Deliver for Manager/Admin).
- `ProtectedRoute` (redirects to `/login`, optionally role-gated) and a `Layout` shell (nav with an auth-aware cart-count badge, role display, log out).

**Why:** See [Design Decisions](#12-design-decisions) for the full reasoning — why this is its own npm project rather than something the API serves, why TanStack Query instead of hand-rolled fetching, why the DTOs are hand-maintained instead of generated, why the "add initial stock" step exists at all, and why there's no silent token refresh.

**What to test:**
```bash
cd frontend && npm install && npm run build   # tsc -b && vite build — 0 errors
npm run lint                                    # oxlint — clean

docker compose up -d --build   # from the repo root — full backend stack
cd frontend && npm run dev
# http://localhost:5173
```
- Log in as `manager@enterprisecommerce.dev` / `Manager123!` → **+ New Product** appears in the nav (role-gated). Create a category inline, create a product, then add initial stock (creating a warehouse inline too) — all without leaving the UI.
- Log out, register a new account, search/filter the catalog, add the product to the cart, check out with a shipping address → lands on the order's detail page, status `Pending`, a **Cancel order** button visible (no lifecycle buttons — customers don't get those).
- Open that same order's URL as the Manager (privileged — Manager/Admin can view any order by id even without an "all orders" list) → **Confirm order** is visible instead; walking it through Confirm → Start processing → Mark shipped → Mark delivered updates the status badge and removes the action buttons once `Delivered`.
- A search with no matches shows an honest empty state; as Manager/Admin, an empty product catalog's empty state links straight to **New Product**.

## License

[MIT](LICENSE)

I drove all of this through a real headless-Chromium browser (Playwright, since this environment doesn't have `chromium-cli`) against the actual running frontend and a fully-containerized backend — not just `npm run build` type-checking — screenshotting every step and checking the console for errors throughout. That process caught a real gap on the first pass: a Manager could create a product but it showed 0 stock everywhere with no way to fix that in the UI, so no Customer could ever actually order it — fixed by adding the "add initial stock" step described above, then re-verified end to end including the full order lifecycle walk as Manager and a search/category-filter pass, before writing this up.
