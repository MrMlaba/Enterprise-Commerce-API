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
  Cancel on their own order, and only while it's still cancellable. A Manager/Admin also gets a
  "My Orders" / "All Orders" toggle on the Orders page (`GET /api/v1/orders/all`, its own
  Manager/Admin-only endpoint) — everyone else only ever sees their own orders, with no toggle at
  all, matching what the API actually lets them do.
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
- **Per-product currency** — every product carries an ISO 4217 currency code (`src/types/api.ts`'s
  `SUPPORTED_CURRENCIES`, mirroring the backend's `Domain.Constants.Currencies` allowlist); `New
  Product` exposes a currency picker, and prices format with the right symbol/decimal places via
  `Intl.NumberFormat` (`src/lib/format.ts`) wherever they're shown. There's no conversion between
  currencies anywhere in the *transaction* — a cart may only ever hold items priced in one currency,
  and trying to add a second currency's product is rejected with the backend's exact error message.
- **Display-currency switcher** — a currency picker in the nav (`src/lib/displayCurrency.tsx`, a
  per-viewer preference kept in `localStorage`, not synced to the backend) lets you browse every
  product converted into one currency of your choice, using a small static rate table
  (`src/lib/currency.ts`). This is *display only*: the `<Price>` component (`src/components/Price.tsx`)
  always shows the converted amount, but appends "(≈, priced in USD)" whenever the displayed
  currency differs from the product's real one, so it's never mistaken for "you'll be charged in
  this currency" — checkout still happens in the product's actual currency, same as always. See
  Design Decisions in the repository root README for why this stopped at display-only rather than
  letting a customer actually check out in a converted amount.

## Known simplifications

This is a demo client, not a production frontend — a few things are deliberately simple:

- **No silent token refresh.** The backend issues a refresh token, but this app doesn't use it —
  on a 401 (expired/invalid access token) it just signs the user out and sends them back to
  `/login`. Implementing rotation correctly (retry-the-original-request-after-refresh, concurrent-
  request coordination) is real complexity that a demo client doesn't need to take on.
- **No customer identification beyond a raw id** in the "All Orders" view — each row shows a
  truncated `userId`, not the customer's name or email. Domain/Application deliberately never
  reference Identity (see the backend README), so there's no email to hand back on `OrderDto`
  without either joining across that boundary or snapshotting an email onto each order the way
  `AuditLog` snapshots one for its own purposes — both real options, just not built yet.
- **No image upload** — `CreateProductRequest.images` is always sent empty. The backend supports
  product images (`ProductImageRequest`), this client just doesn't have a UI for adding any yet.
- **Display-currency conversion rates are a small static table, not live market rates.** `src/lib/currency.ts` says so directly in a comment. A real version would pull from a live FX API on a schedule; this is enough to demonstrate the interaction without pretending to be a trading desk.

## A real bug this project caught

`src/lib/api.ts`'s error handling originally only parsed a response body as JSON when its
`Content-Type` header contained `application/json`. Every error response the backend sends —
whether from `DomainExceptionHandler` or `ValidationFilter` — is actually `application/problem+json`
(RFC 9457), which doesn't match that check. The practical effect: every error shown anywhere in
this app, from the day it was built through the currency feature's first pass, was the generic
HTTP status text ("Bad Request", "Not Found") instead of the backend's actual message — silently,
with no console error, since the fetch call itself still succeeded.

It surfaced only once this project deliberately went looking for it: driving the mixed-currency
rejection through a real browser and checking that the *exact* backend message rendered, not just
that *some* error appeared. The fix was a one-line broadening of the content-type check (matching
`json` generally instead of `application/json` specifically) — small, but a good example of why
"the UI didn't crash" and "the UI shows the right thing" are different bars, and why click-through
verification in a real browser catches a category of bug that `npm run build` and a passing test
suite both miss entirely.

## Project layout

```
src/
  types/api.ts       TypeScript interfaces mirroring the backend's DTOs (kept in sync by hand —
                      see src/EnterpriseCommerce.Application/DTOs on the backend)
  lib/api.ts          Typed fetch client — attaches the bearer token, maps ProblemDetails errors
  lib/auth.tsx         AuthContext/useAuth — login/register/logout, role checks
  lib/displayCurrency.tsx  DisplayCurrencyProvider/useDisplayCurrency — the viewer's chosen browsing
                            currency, persisted to localStorage
  lib/currency.ts      Static illustrative exchange-rate table + convertPrice()
  lib/format.ts         formatPrice() — Intl.NumberFormat wrapper
  components/          Layout (nav shell, incl. the currency switcher), ProtectedRoute, Price
                        (converted-amount display with an honest "priced in X" annotation), and
                        other small shared UI pieces
  pages/                One file per route
```
