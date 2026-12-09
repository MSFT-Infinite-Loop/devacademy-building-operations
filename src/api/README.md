# API

ASP.NET Core on .NET 10. The solution file is `InfiniteLoop.slnx` at the repository root.

## Run the stack

```
podman compose up -d --build
```

This starts PostgreSQL 16, Valkey 8.1, a one-shot `migrate` step (applies the migrations and seeds the synthetic data, then exits), the API, and a Caddy proxy that gives the browser **one local HTTPS origin: `https://localhost:8443`**.

- `/api/*` goes to the API. Everything else goes to the Next.js dev server on the host (port 3000).
- The proxy runs in a container, so the dev server must be reachable from it. `npm run dev` binds to `127.0.0.1` only, which the container cannot reach. Start Next with `npx next dev --hostname 0.0.0.0 --port 3000` in `src/web`, and if `host.containers.internal` is refused on your machine (it was on one Windows Podman setup), set `WEB_UPSTREAM` to your machine's IP before `podman compose up -d`, for example `WEB_UPSTREAM=10.0.0.5:3000`. Binding to `0.0.0.0` exposes the dev server to your network, so use it on a trusted network only.
- The browser must use `https://localhost:8443`. The auth cookies are `Secure` and the auth endpoints refuse plain HTTP (`400`, problem type `https-required`).
- Caddy signs the certificate with its own local CA, so the browser warns until you trust it:
  `podman cp infinite-loop-edge-1:/data/caddy/pki/authorities/local/root.crt .` and import that file as a trusted root. Or accept the warning once for local work.
- Stop it with `podman compose down -v`.

The API is also published without the proxy on `http://127.0.0.1:5080` for health checks. Sign-in does not work there, because it is not HTTPS.

PostgreSQL uses trust authentication and is reachable only from this machine, so the repository holds no database credentials.

## Seeded accounts (local only)

All four share one password, `ana-demo-local-only` (set in `compose.yaml`; synthetic data, never reuse it elsewhere). The name is a leftover from when only Ana existed and may be renamed later.

| Email | Person | Role and scope |
|---|---|---|
| `ana.demo@example.test` | Ana Demo | Resident, unit 4B at Aurora Residence (an active lease) |
| `mihai.demo@example.test` | Mihai Demo | Building Manager, Aurora Residence and Meridian Court |
| `ioana.demo@example.test` | Ioana Demo | Technician, Aurora Residence |
| `radu.demo@example.test` | Radu Demo | Administrator, whole platform |

Ana's unit comes from her lease, not from her role assignment. Data: buildings Aurora Residence and Meridian Court, units 4A and 4B (Aurora) and 1A and 1B (Meridian), and Ana's lease on 4B. Only Ana has a lease. Re-running the migrate step adds anything missing and changes nothing else, so an existing local database gets the new accounts when you restart the stack.

## Calling the auth endpoints from the browser

All paths are relative to `https://localhost:8443`. The browser calls the API directly; there is no Next.js relay.

1. `GET /api/v1/auth/antiforgery` sets an `HttpOnly` antiforgery cookie and a script-readable `XSRF-TOKEN` cookie. Returns `204`.
2. `POST /api/v1/auth/sign-in` with `{ "email", "password" }` and the header `X-XSRF-TOKEN: <XSRF-TOKEN cookie value>`. Returns `204` and sets the `HttpOnly` session cookie `__Host-session`. No token appears in the body.
3. `GET /api/v1/me` returns `{ personId, displayName, roles: [{ role, scope: { type, id, name } }] }`. For Ana: role `Resident`, scope type `Unit`, name `4B`.
4. Before **sign-out**, call `GET /api/v1/auth/antiforgery` again **with the session cookie**, because a token fetched before sign-in is not valid for the signed-in identity. Then `POST /api/v1/auth/sign-out` with the new `X-XSRF-TOKEN`. Returns `204` and ends only that session.

### Role endpoints

Each needs a signed-in user with that role, otherwise `401` (no session) or `403` (wrong role). Lists use the conventions' envelope `{ items, page, pageSize, totalCount }` with `page` (from 1) and `pageSize` (default 25, maximum 100) query parameters.

| Endpoint | Role | Returns |
|---|---|---|
| `GET /api/v1/admin/overview` | Administrator | `{ buildings, units, accounts }` counts |
| `GET /api/v1/manager/buildings` | Building Manager | Assigned buildings `{ id, name }` |
| `GET /api/v1/resident/units` | Resident | Units with a lease in effect on which they are a tenant `{ id, number, type, buildingId }` |
| `GET /api/v1/technician/assignments` | Technician | `{ buildings: [...], workOrders: [] }` (work orders do not exist yet) |
| `GET /api/v1/units/{unitId}` | role and relationship | The unit, or `403` for a caller with no unit role (a Technician), or `404` for a unit the caller has no relationship to **or that does not exist** |

A lease is **in effect** on a date when it is Active or Terminated, the date is on or after its start, and the date is before its end (periods are half-open: start included, end excluded; no end date means open-ended). For a Terminated lease the end date holds the termination's effective date. Draft, Cancelled and Ended leases never grant access. This is the database owner's rule from the data model (#39).

A Resident's units come **only** from leases like this (ownership and household records will join them later). A Resident role assignment stores no unit and grants no access on its own, so a former tenant's retained lease record grants nothing either. `GET /api/v1/me` lists one `Resident` entry per unit the person currently has access to, and none when they have none.

For server-rendered pages, the Next.js server forwards the user's `Cookie` header to `/api/v1/me` and does not cache the response (every `/api` response is `Cache-Control: no-store`).

### Errors

All errors are ProblemDetails with a `correlationId`. The `type` field is a stable short identifier for these cases:

| Status | `type` | Meaning |
|---|---|---|
| 400 | `antiforgery-invalid` | Token missing or invalid on sign-in or sign-out. No session is started or ended. Fetch a fresh token and retry. |
| 400 | `https-required` | The request did not arrive over HTTPS. |
| 400 | (validation) | Body missing or malformed, with an `errors` map by field. |
| 401 | `sign-in-failed` | Wrong password, unknown email, locked or inactive account. One generic answer for all of them. |
| 429 | `rate-limited` | Too many sign-in attempts. The `Retry-After` header gives the seconds to wait. Limits: 5 per minute for one address and account, 20 per minute for one address, each counted per API replica. |
| 401 | (default) | No valid session, including a signed-out, expired or deactivated one. |

`antiforgery-invalid` is a working name until the `type` convention in `docs/architecture/api-conventions.md` is decided.

## Contract

`src/api/InfiniteLoop.Api/openapi/v1.json` is regenerated on every build and committed with the code. It declares the `sessionCookie` security scheme, marks which operations need it, and lists the `X-XSRF-TOKEN` header on the two auth writes. Enums are PascalCase strings. A contract change shows up in the diff of that file.

## Develop and test

- API only: `dotnet run --project src/api/InfiniteLoop.Api` (Development; uses the PostgreSQL from `podman compose up -d db`). Apply the schema and seed first: set the environment variables `ASPNETCORE_ENVIRONMENT=Development`, `Seed__DemoAccounts__Enabled=true` and `Seed__DemoAccounts__Password` (any password of 12 or more characters), then run `dotnet run --project src/api/InfiniteLoop.Api -- migrate --seed`.
- Tests: `dotnet test`. They use a real PostgreSQL and create and drop a throwaway database per test class, so start the database first (`podman compose up -d db`). CI points `TEST_POSTGRES_ADMIN` at its own PostgreSQL service.
- New migration: `dotnet tool restore`, then `dotnet tool run dotnet-ef migrations add <Name> --project src/api/InfiniteLoop.Api --output-dir Persistence/Migrations`.

## How it fits together

- **Persistence:** EF Core and Npgsql on PostgreSQL. Migrations live in `Persistence/Migrations` and are applied by the one-shot `migrate` command, never at API startup.
- **Sign-in:** ASP.NET Core Identity (`Account`, with a required, unique `PersonId` to `Person`). Failed sign-ins count towards a lockout of 5 attempts for 5 minutes.
- **Sessions:** each sign-in writes a `UserSession` row, and the cookie carries its id. Every request checks that the row exists, is not revoked or expired, and that the account is active. There is no cache, so sign-out and deactivation take effect on every API replica at once. Cookie encryption keys are stored in the database for the same reason.
- **Deny by default:** every endpoint under `/api/v1` needs a signed-in user unless it calls `.AllowAnonymous()`. A test lists the anonymous endpoints, so adding one is a visible change.
- **Forwarded headers:** `X-Forwarded-For` and `X-Forwarded-Proto` are trusted only from loopback and from the networks in `ForwardedHeaders:KnownNetworks`. Compose trusts the private ranges of its own network.
- ProblemDetails, `X-Correlation-Id` and `Cache-Control: no-store` follow the API style ADR and `docs/architecture/api-conventions.md`. Throw `DomainConflictException` (409) or `DomainRuleViolationException` (422) for business-rule failures; their messages are returned to the caller, so keep them safe.

## Adding a module

Implement `IApiModule`, map your own `MapGroup` under the `/api/v1` group, and register it in `ApiHost.AddApiServices` with `AddSingleton<IApiModule, YourModule>()`.

## Provisional, to confirm

- **Database schema and names:** provisional, for the database owner to review (database ADR, #29; data model v0, #39). No naming convention is set yet, so the tables use EF Core's defaults. Keys are `Guid` (UUIDv7 for new rows).
- **Sign-in limits (5 and 20 per minute), today's date being the UTC date (the building time zone is open), how a Terminated lease stores its effective date (the end date column for now), and the name of the second building** (`Meridian Court` is a placeholder; PX-08 only asks for two buildings).
- **Session and password values:** an 8-hour absolute session lifetime, a 12-character minimum password and the lockout numbers above are placeholders for the team to confirm in the authentication ADR.
- **`antiforgery-invalid`** as a problem type name (see above).
- The first migration was created before any shared database existed and may be regenerated until the schema is reviewed.

## Not built yet

Ownership and household access to units (only leases so far), a shared rate limiter across replicas, the account-lockout and rate-limit metrics for the BE-A06 dashboard, ETag and `Idempotency-Key` handling, and password reset.
