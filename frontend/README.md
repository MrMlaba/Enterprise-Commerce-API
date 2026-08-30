# Enterprise Commerce — Demo Frontend

A minimal React/TypeScript/Tailwind client that exercises the Enterprise Commerce API — not a
full storefront, just enough of one to demonstrate the API's core flows end to end: auth, RBAC,
catalog management, cart, checkout (with idempotency), and the order lifecycle.

## Stack

React 19, TypeScript, Vite, Tailwind CSS v4 (via `@tailwindcss/vite`, no separate config file
needed), React Router, and TanStack Query for server-state (caching, loading/error states,
invalidation on mutation — see `src/lib/`).

## Running it

Prerequisites: the backend API running somewhere reachable (see the repository root README —
either `dotnet run` against Docker Postgres/Redis, or the fully-containerized stack from
`docker-compose.yml`), and Node 20+.

```bash
npm install
npm run dev
# http://localhost:5173
```

The dev server port is pinned to `5173` (not left to Vite's "next free port" fallback) because
the backend's CORS policy (`Cors:AllowedOrigins` in `appsettings.Development.json`) is configured
for that exact origin.

By default the app points at `http://localhost:5271` (the port `dotnet run` assigns the API in
Development — see the backend's `Properties/launchSettings.json`). Copy `.env.example` to
`.env.local` and set `VITE_API_BASE_URL` to point elsewhere — `http://localhost:8080` for the
Dockerized stack, for instance.

## What it demonstrates

- **Auth** — register/login against real JWT endpoints; the access token and user profile are
  kept in `localStorage` (`src/lib/auth.tsx`, `src/lib/api.ts`).
- **Role-based UI** — the "+ New Product" nav link/route and an order's lifecycle action buttons
  (Confirm/Start processing/Ship/Deliver) only render for a Manager/Admin; a Customer only sees
  Cancel on their own order, and only while it's still cancellable.
- **Catalog browsing** — search, category filter, and pagination all drive real query parameters
  against `GET /api/v1/products`.
- **A self-sufficient demo loop** — a fresh database has no categories, warehouses, or products.
  The "New product" flow lets a Manager/Admin create a category inline, create the product, then
  create a warehouse and add initial stock inline too — everything needed to get from an empty
  database to a product a Customer can actually order, without ever leaving the UI or touching
  Swagger/curl.
- **Idempotent checkout** — placing an order generates an `Idempotency-Key` once per checkout
  attempt and reuses it across retries of that same attempt (`src/pages/CartPage.tsx`), matching
  the backend's documented idempotency support.

## Known simplifications

This is a demo client, not a production frontend — a few things are deliberately simple:

- **No silent token refresh.** The backend issues a refresh token, but this app doesn't use it —
  on a 401 (expired/invalid access token) it just signs the user out and sends them back to
  `/login`. Implementing rotation correctly (retry-the-original-request-after-refresh, concurrent-
  request coordination) is real complexity that a demo client doesn't need to take on.
- **No "all orders" admin view**, because the backend doesn't have one yet either (every role sees
  only their own orders — see the backend README). A Manager can still open any order directly by
  its URL (`GetOrderByIdAsync` treats Manager/Admin as privileged) and drive its lifecycle from
  there; there's just no list of every order to browse from.
- **No image upload** — `CreateProductRequest.images` is always sent empty. The backend supports
  product images (`ProductImageRequest`), this client just doesn't have a UI for adding any yet.

## Project layout

```
src/
  types/api.ts       TypeScript interfaces mirroring the backend's DTOs (kept in sync by hand —
                      see src/EnterpriseCommerce.Application/DTOs on the backend)
  lib/api.ts          Typed fetch client — attaches the bearer token, maps ProblemDetails errors
  lib/auth.tsx         AuthContext/useAuth — login/register/logout, role checks
  components/          Layout (nav shell), ProtectedRoute, and small shared UI pieces
  pages/                One file per route
```
