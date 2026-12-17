# Feature specification: Walking skeleton - sign in and "My access"

- **Status:** Draft
- **Author:** Petar Ivanov (backend); cross-track sections are proposals for the FE, DB and OPS owners to confirm
- **Work item:** #12 (Define and start the walking skeleton)
- **Requirement IDs:** M1-01, M1-02, M1-03, M1-04 (seeded accounts only, no self-registration), M1-05, M1-06, FE-C01, FE-C02, BE-C01, BE-C04, BE-C10, BE-C11, DB-C01, DB-C02, OPS-C03, OPS-C04, SEC-02, SEC-03, SEC-05, SEC-12, PX-08 (partial), OWN-04, AI-03
- **Package owner:** Cross-cutting (package ownership is not yet agreed; owners below are proposals)

Status of the ADRs this spec relies on (7 December): the API style ADR is Accepted. The authentication, frontend, application architecture, hosting, caching and jobs ADRs are merged into `preview` but still marked Proposed, so they are not yet accepted decisions. The database ADR (#29) is still an open pull request, and the data model v0 draft (#39) is merged into `preview` as a draft, not an accepted schema decision. Where it relies on one, the dependency is named. If an ADR changes, this spec changes with it. No implementation is opened for review until the required ADRs are accepted and a compliant feature branch exists (issue #12).

## Problem and users

The team needs the smallest real vertical slice that proves the whole stack works together and can be released as `v0.1.0` at the end of Week 2: a user signs in, a personalised page is rendered by the web app from data the API reads from the database, and every role is already subject to server-side authorization.

Users: the four seeded personas (Administrator Radu, Building Manager Mihai, Resident Ana in unit 4B, Technician Ioana), the four developers, and the jury starting the stack with one command.

The slice is deliberately not the Scenario A path (floor map, maintenance request). It is the foundation every later slice needs: identity, roles with scope, object-level authorization, the database, seed data, and one-command startup.

## Goals

- Sign in and sign out with a seeded account for each of the four roles. Sign-out ends that session on the server, not only in the browser.
- One personalised server-rendered page ("My access") showing who the user is, their roles and scope, read from the database through the API.
- One protected endpoint per role, plus one object-level endpoint that proves access depends on the relationship to the resource, not only the role.
- Safe, consistent failure responses (`401`, `403`, `404`, `429`) as ProblemDetails with a correlation ID.
- A database created and seeded by a repeatable process, started with one command together with the API and web app.
- CI green on the slice, and a `v0.1.0` release with smoke-test evidence.

## Non-goals

- Floor map, units management, leases UI, maintenance, billing, announcements, notifications, audit viewer, dashboards.
- Invitations, password reset (proposed in the authentication ADR for after the walking skeleton), profile page, MFA (M1-04, M1-07, M1-08); accounts are seeded only and there is no self-registration.
- Caching with Valkey, background jobs, outbox, real-time push, rate-limit dashboards (later slices; the Compose file stays extensible).
- The full seed data set of PX-08 (60 units, 300 work orders, and so on). The slice seeds only what it needs.
- Hosting the slice in Preview or Release (depends on the hosting ADR and issue #8/#9); local and CI first.

## Acceptance criteria

Numbered for traceability from tests.

1. **Given** the stack is started with the documented command, **when** a user opens the web app, **then** the sign-in page loads and the API and database report ready.
2. **Given** a seeded account, **when** the browser submits valid credentials straight to the API's sign-in endpoint through the same-origin proxy, **then** the API sets a session cookie that is `HttpOnly` and `Secure` with no token visible to browser code, and the user lands on "My access".
3. **Given** wrong credentials, an unknown user, a locked account or a deactivated account, **when** the user signs in, **then** the response is the same generic failure, with no hint which condition applied.
4. **Given** repeated failed sign-ins, **when** the limit is exceeded, **then** the API returns `429` with a `Retry-After` header and the page shows a safe message.
5. **Given** a signed-in user, **when** they open "My access", **then** the page shows their display name, their roles, and for each role its scope (platform, buildings, or units; a Resident's units are derived from current leases, see the authorization rules), rendered on the server from `GET /api/v1/me`.
6. **Given** a signed-in user, **when** they sign out, **then** "My access" redirects to sign-in, and a copy of the signed-out session's cookie replayed against a protected endpoint returns `401` even though the cookie has not expired, while a second session for the same user still works.
7. **Given** no session, **when** any protected endpoint or page is requested, **then** the API returns `401` and the page redirects to sign-in.
8. **Given** a user without the required role, **when** they call another role's endpoint, **then** the API returns `403`.
9. **Given** Ana (resident of 4B), **when** she requests the unit she is a party to, **then** she gets `200`; **when** she requests a unit she is not a party to, **then** the API returns `404`.
10. **Given** a deactivated account with an existing session, **when** the user makes a request, **then** access is refused within the interval chosen in the authentication ADR.
11. **Given** any error, **when** the API responds, **then** the body is ProblemDetails with a correlation ID and no internals, in Development and Production configuration.
12. **Given** an empty database, **when** the migration and seed run twice, **then** the second run changes nothing.
13. **Given** a missing or invalid antiforgery token, **when** the browser calls sign-in or sign-out, **then** the API returns `400` ProblemDetails with the problem type `antiforgery-invalid` and a correlation ID, and no session is started or ended.
14. **Given** a lease that is not in effect (Draft, Cancelled or Ended; Active on or after its end date; or Terminated on or after its effective date, where the current business date is compared with the exclusive end), **when** its tenant requests their unit list or the unit, **then** the list omits the unit and the unit request returns `404`, even though the lease record and the person's Resident role assignment remain.

## API contract

Conventions follow the API style ADR (Accepted) and `docs/architecture/api-conventions.md`: Minimal APIs, `/api/v1`, ProblemDetails with a correlation ID, `Cache-Control: no-store` on authenticated responses, OpenAPI document committed with the code.

| Endpoint | Who | Success | Failures |
|---|---|---|---|
| `GET /api/v1/auth/antiforgery` | anonymous | `204`; sets an `HttpOnly` antiforgery cookie and a script-readable `XSRF-TOKEN` cookie that carries the request token | - |
| `POST /api/v1/auth/sign-in` `{ email, password }` | anonymous | `204` + session cookie | `400` validation, `400` antiforgery missing or invalid (problem type `antiforgery-invalid`), `401` generic, `429` + `Retry-After` |
| `POST /api/v1/auth/sign-out` | authenticated | `204`; the signed-out session is invalidated on the server | `400` antiforgery missing or invalid (`antiforgery-invalid`), `401` |
| `GET /api/v1/me` | any authenticated | `200` `{ personId, displayName, roles: [{ role, scope: { type, id, name } }] }` | `401` |
| `GET /api/v1/admin/overview` | Administrator | `200` `{ buildings, units, accounts }` (counts) | `401`, `403` |
| `GET /api/v1/manager/buildings` | Building Manager | `200` own buildings | `401`, `403` |
| `GET /api/v1/resident/units` | Resident | `200` own units (in this slice: units with a lease in effect on which the resident is a tenant) | `401`, `403` |
| `GET /api/v1/technician/assignments` | Technician | `200` `{ buildings: [...], workOrders: [] }` | `401`, `403` |
| `GET /api/v1/units/{unitId}` | role and relationship | `200` `{ id, number, type, buildingId }` | `401`, `403` (Technician), `404` (no relationship) |
| `GET /health/live`, `GET /health/ready` | anonymous | `200` (ready checks the database) | `503` |

Authorization rules for `GET /api/v1/units/{unitId}`: Administrator any unit; Building Manager a unit in an assigned building; Resident a unit where they are a party. In this slice that means a lease in effect on which they are a tenant (Lease and LeaseTenant). A lease is in effect on a date `d` when its state is Active or Terminated, `startDate <= d`, and the end is absent or `d < endDate` (whether a lease may have no end date is unresolved, see question 12): business-date periods are half-open, start included and end excluded. For a Terminated lease the end is the termination's effective date, which grants no access on or after it. Draft, Cancelled and Ended leases never grant access. This is the database owner's rule (data model v0, #39). A Resident's units come only from these relationships: the Resident role assignment stores no unit and grants no unit access on its own, so a stale assignment cannot keep access after the relationship ends. `GET /api/v1/me` lists one Resident entry per unit the person currently has access to, and none when they have none. A former tenant, whose lease record is retained but no longer in effect, gets no access through it: the unit is omitted from `GET /api/v1/resident/units`, and `GET /api/v1/units/{unitId}` returns `404` when no other assignment grants access (M1-05, SEC-03). Ownership and household membership are in the permissions matrix but are deferred to the M3 slice, which adds their tables and real-database authorization tests. The handler reads relationships behind a small interface, so adding them later changes no endpoint contract; Technician never (the permissions matrix gives Technicians no unit access). Unmatched relationships return `404` so the API does not confirm the unit exists (proposed; see open questions). Role-gated endpoints return `403`. The rules come from the [roles and permissions matrix](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/blob/preview/docs/capstone-spec/04-product-scenarios-roles-domain.md#4-roles-and-permissions-matrix): the role permits the action, the assignment's scope covers the resource, and any required relationship holds.

Sign-in flow (follows the authentication ADR and the frontend ADR): Next.js renders the sign-in page. Script on that page (not a plain HTML form post) calls `GET /api/v1/auth/antiforgery`, then sends `POST /api/v1/auth/sign-in` as JSON through the same-origin proxy, with the `XSRF-TOKEN` cookie value in the `X-XSRF-TOKEN` header, as the authentication ADR describes. This is a proposal for the frontend owner to confirm, because the frontend ADR does not say how the sign-in form submits. The API validates the token and sets the cookie itself, so the Next.js server neither relays the form nor passes `Set-Cookie` back. After sign-in, the Next.js server only forwards the user's cookie when it fetches data to render a protected page.

Antiforgery on auth writes (the frontend owner's plan, from the review comments): the browser calls `GET /api/v1/auth/antiforgery` before each auth write, anonymously before sign-in and with the current session before sign-out, and sends the fresh `XSRF-TOKEN` value as `X-XSRF-TOKEN`. A token can be tied to the signed-in identity, so a token fetched before sign-in is not reused for sign-out; a test confirms this. A missing or invalid token on either write returns `400` ProblemDetails with the problem type `antiforgery-invalid` and a correlation ID, and neither starts nor ends a session. Unauthenticated sign-out stays `401`. The client offers an explicit retry and never resends a write silently.

Local origin: for local use and as the integration gate for this slice, the browser reaches everything through one HTTPS origin. `/api/*` goes to ASP.NET Core, and pages and `/_next/*` go to Next.js, so the Secure session cookie works without a Next.js relay or a cross-origin workaround. The local routing (for example a small proxy container in Compose) is confirmed with the DevOps owner. Whether Azure Container Apps ingress can provide the same origin is a hosting question for Preview and Release, not for the local slice (open question 7).

Request and response bodies are exactly the fields above; no further fields without a spec update. Examples and the cookie security scheme are included in the OpenAPI document.

## Data changes

Minimum tables for the slice (names and conventions follow the database ADR, which is still an open pull request, #29, with the data model v0 draft merged into `preview` in #39):

- **Person** (identity and contact data, separate from the account, M1-03), **Account** (sign-in identity, `IsActive`, never hard-deleted), **RoleAssignment** (account, role, scope type and scope id; a Resident assignment carries no unit, its units are derived from leases), **Building**, **Unit**, **Lease** (states Draft, Active, Ended, Cancelled, Terminated; start and end dates, half-open) and **LeaseTenant** (links Ana to unit 4B). Ownership and HouseholdMember are not part of this slice (see the resident rule above); they arrive with the M3 slice.
- **UserSession** (proposal, added after review feedback from the database owner): session id, account id, created and expiry times, and a revoked time. The session cookie carries the session id, and every request checks that the session exists, is not revoked and has not expired, so sign-out ends only that session and works across every API replica (the hosting ADR allows up to three). There is no in-process session cache in this slice: every request reads the session row, so a revoked session is refused by every replica at the same moment. A cache with an invalidation or revalidation strategy can come later. The alternatives are weaker here: a ticket store in the cache ties sign-in to the cache being available and persistent, and the security stamp would end every session of the user. The backend owner confirms the mechanism; the table is listed now so the first migration can include it.
- **Identity and Person** (proposal, aligned with data model v0, #39): the Identity user table is the Account table. Each Account references exactly one Person through a required, unique `PersonId` foreign key. A Person can still exist without an Account (M1-03), for example a tenant who never signs in. This does not decide whether sign-in uses email or username (open question 4). The database owner confirms table and column names.
- Constraints: foreign keys, a unique sign-in identifier per account (email or username, open question 4), unique unit number within a building, role from the four allowed roles.
- Migrations: created by the migration process agreed between the backend and database owners (proposal: EF Core code-first, applied by a one-shot migrate step). The migration is validated against an ephemeral database in CI (OPS-C03).
- Seed (synthetic data only): the four personas, buildings Aurora Residence and a second building (name TBD), unit 4B and a small number of other units, Ana's lease on 4B, Mihai assigned to both buildings, Ioana assigned to Aurora Residence. The seed is idempotent. Demo passwords come from configuration, are documented for local use only, and are never reused for hosted environments (secrets).
- Negative authorization cases (a building a manager is not assigned to, a unit another tenant leases) are created by the tests as fixtures, not added to the demo seed.
- Indexes: only those implied by the unique constraints.
- Concurrency and transactions: none needed for reads. Sign-in updates lockout counters through the Identity store and creates a UserSession row; sign-out sets its revoked time.

## Security and privacy

- Authentication follows the authentication ADR (merged, status Proposed): ASP.NET Core Identity with cookie sessions and our own endpoints; no self-registration; deny-by-default fallback policy; resource-based handler for `units/{unitId}`.
- Sign-out invalidates the session on the server (SEC-02) without ending the same user's other sessions. The proposed mechanism is the UserSession table described under Data changes.
- Anonymous endpoints are only sign-in, antiforgery, health. Everything else requires a session.
- CSRF: antiforgery validation on sign-in and sign-out and every unsafe cookie-authenticated request; origin checks as defence in depth.
- Rate limiting on sign-in: the address-plus-username pair and the address alone, both per API replica, plus a database-backed account lockout shared by all replicas. Failed sign-ins return one generic response whatever the account state.
- The server-side `GET /api/v1/me` read forwards the user's session cookie, not a shared service credential or a client address. The API validates the session and returns the account's roles and scopes.
- Sign-in and sign-out go from the browser straight to the API through the same-origin proxy. Sign-in rate limiting uses the proxy-established client address. Server-side client address forwarding is deferred until an API policy needs it and the proxy trust path is configured and verified.
- Error responses carry a correlation ID and no internals. Logs contain no passwords, tokens or personal data beyond ids.
- Privacy: synthetic personas only; no real names, emails or phone numbers.
- Session lifetime, security-stamp interval, lockout and rate-limit values are the team's SEC-02 choices; the authentication ADR proposes starting values for the team to confirm (open question).

## Accessibility

Sign-in and "My access" target WCAG 2.2 AA: labelled fields, visible focus, keyboard-only operation, error messages announced and associated with fields, sufficient contrast in both themes if themes exist, no reliance on colour. An automated accessibility check runs on both pages; a manual keyboard pass is recorded.

## Operability

- Health: liveness and readiness endpoints (readiness checks the database once persistence exists); containers use a non-root user and a minimal base (OPS-C04). The API image is chiseled and has no shell, so its health is probed from outside (Compose or the platform) against `/health/ready` rather than by an in-image command.
- Structured JSON logs with correlation IDs, propagated from the web app to the API.
- One command starts database, migration and seed, API and web app on Podman or Rancher Desktop, from source. Starting from published images is part of the `v0.1.0` release.
- Telemetry: console and Aspire-style local inspection is optional in this slice.

## Edge cases and failure modes

- Database unavailable at start: readiness fails (`503`), the web app shows a safe error, nothing crashes silently.
- Migration or seed fails: the migrate step exits non-zero and the API does not start.
- Cookie present but account deactivated or removed: the request is refused as unauthenticated.
- Account with several role assignments (for example an owner who is also a manager): "My access" shows every role with its scope.
- A role assignment with no scope (data error): the page shows the role without scope; the API does not widen access.
- A Resident with no lease in effect (for example a former tenant): `GET /api/v1/me` has no Resident entry, the resident unit list is empty and any unit request is `404`.
- Two sign-ins in parallel, double submit of the sign-in form, or an expired antiforgery token: handled safely with a retry path.
- Expired session while on "My access": redirect to sign-in, then back.
- Server-side render when the API is slow or down: error boundary with a retryable message; no stack traces.

## Test plan

- **Unit:** the unit authorization handler for each role and relationship; sign-in failure mapping to one generic response.
- **Integration (real database, for example `WebApplicationFactory` with a throwaway PostgreSQL container, BE-C11):** every endpoint above for every role, including `401` and `403`; ProblemDetails shape with correlation ID in Development and Production configuration; deactivation takes effect within the chosen interval; a replayed cookie from a signed-out session is rejected while a second session still works, including when sign-out happens on one API instance and the copied cookie is replayed against a second instance on the same database; a missing or invalid antiforgery token on sign-in and on sign-out returns `400` and neither starts nor ends a session; a former tenant's unit list and unit request; `429` with `Retry-After` after the sign-in limit.
- **Database:** migration applies to an empty database; seed runs twice with no change; constraints reject duplicates.
- **Component:** sign-in form validation and error display; "My access" rendering for each role from fixture data.
- **E2E (Playwright):** for each of the four roles, sign in, see their own roles and scope, sign out; one negative path (wrong password).
- **Authorization:** a test generated from the roles-and-permissions matrix rows relevant to this slice (users, buildings and units, own records).
- **Accessibility:** automated scan of both pages; manual keyboard pass.
- **Post-deployment:** smoke script that calls the health endpoints and signs in as one seeded user against the started stack (local now, Preview later).

## Work breakdown

Proposed child issues (owners are suggestions from the ADR table, not agreed):

| Area | Task | Proposed owner |
|---|---|---|
| BE | Solution skeleton (modular monolith, API host), ProblemDetails, OpenAPI, health endpoints, local Compose stack. The author has prepared this foundation locally; it is opened as small, separate pull requests once this spec and the API style ADR are accepted | Petar |
| BE | Identity, sign-in/out with server-side session invalidation, antiforgery, rate limiting, deny-by-default policy | Petar |
| BE | `/me`, role endpoints, unit handler with tests | Petar |
| DB | Schema for the slice, migration process, idempotent seed | George |
| FE | Next.js app, sign-in page that submits directly to the API, "My access" personalised SSR route, sign-out, role-adaptive shell | Carlos |
| FE | Server-side `GET /api/v1/me` using the user's session cookie | Carlos |
| OPS | Dockerfile for the web app and the published-images Compose file; wire the API Dockerfile and Compose file already prepared for the API, PostgreSQL and Valkey; one-command start | Didier |
| OPS | CI: restore, build, lint, tests, migration validation, container build (issue #9) | Didier |
| Test | Integration, E2E, authorization and accessibility tests (shared across owners) | each owner |
| Security | Review of the sign-in, cookie, CSRF and rate-limit implementation | cross-review |
| Docs | README start instructions, demo accounts for local use, OpenAPI, release notes | each owner |

## Completion criteria for `v0.1.0` (end of Week 2)

- All fourteen acceptance criteria pass locally and in CI; CI is green on `preview`.
- The stack starts with one documented command from source; versioned images are published and the same command works from them.
- Seeded demo accounts for all four roles are documented (local use).
- Release PR `preview` to `main`, merge commit, tag `v0.1.0`, release notes and `CHANGELOG.md` updated, smoke-test evidence attached.
- Week 1 completion for issue #12 means this spec is reviewed, the work is split into issues and implementation has started on compliant branches; it does not mean `v0.1.0` is released.

## Dependencies

- ADRs for the local slice: authentication and authorization, database, frontend framework and application architecture. They are currently Proposed (the database ADR is still open as #29). Proposal, for the team to confirm: implementation starts on feature branches against these proposals and is revised if acceptance changes them. The hosting ADR is needed only for Preview and Release deployment, not for the local slice, which is gated by the local single-origin setup above. The API style ADR is already Accepted. The caching and jobs ADRs are not needed for this slice.
- Repository governance and the branch workflow approved (issue #4); development environments ready (issue #8): .NET 10 SDK, Node, Podman or Rancher Desktop.
- CI skeleton merged (issue #9, PR #32). Its backend and stack commands are being wired in PR #65; the other jobs still have placeholder commands.
- Database decisions from the database owner, confirmed on 14 December (#29, #34): PostgreSQL 16 as the local and CI baseline; EF Core code-first migrations in the backend persistence project, with the generated SQL reviewed by him; a PostgreSQL trigger that increments the `bigint` version, which still needs a real migration and a competing-update test; and the seed split in question 11. The database ADR (#29) stays open. The engine decision (D-08) is being recorded separately in #66.

## Open questions

1. `404` versus `403` for object-level denial on identifier-addressed resources (this spec proposes `404`; role-level denial stays `403`).
2. Name and data of the second seeded building (PX-08 needs at least two); PX-08 says "Aurora Residence" and the personas must exist.
3. How the Identity user links to the Person record (M1-03): proposed above and aligned with data model v0 (#39). Each Account has a required, unique `PersonId` foreign key to Person, and a Person may have no Account. Confirmed by the database owner on 14 December: the Identity user table is `Account`, `PersonId` is required and unique, and `IsActive` stays on `Account`. Any remaining table and column names are settled in the first migration review (#61). The sign-in identifier is a separate question (4).
4. Sign-in identifier: email or username. The sign-in request in the API contract uses `email` only as a working assumption until this is decided; it is independent of the `PersonId` link in question 3.
5. SEC-02 values: session lifetime, security-stamp interval, lockout and rate limits. The authentication ADR proposes starting numbers for the team to confirm.
6. Proposal: the Compose file includes the Valkey container from the start, since OPS-C04 asks for "database, cache and seed data included". The API does not use it until the caching slice. To confirm with the DevOps owner.
7. Single origin behind a reverse proxy: both the authentication and frontend ADRs assume it. Locally, a proxy in Compose gives one HTTPS origin (see Local origin; the DevOps owner confirms the routing). For Preview, the open point is whether Azure Container Apps ingress can provide it (path routing, WebSockets, forwarded headers) or a proxy container is needed (hosting owner).
8. Which checks become required on the first pull requests, given the merged CI skeleton (#32) still has placeholder commands for most jobs (backend and stack commands are in #65).
9. Who authors the first two specs per participant (AI-03 requires at least two each); this spec counts for the author only.
10. Antiforgery and sign-out. The frontend owner's plan (review comments, 8 December) matches the script-driven flow above. The database owner confirmed the UserSession table on 14 December (session id, account, created, expiry and revoked times); the cross-replica sign-out test is still required. Still to confirm: the `antiforgery-invalid` problem type name until the `type` convention in the API conventions is decided.
11. Seed ownership, agreed with the database owner on 14 December (#29, #34): the database side owns the domain fixtures (Persons, Buildings, Units, Leases and LeaseTenants), and the backend creates the four Accounts and their role assignments through Identity so password hashing stays there. Persons are created before Accounts, because `PersonId` is required. One `migrate --seed` entry point runs both idempotent seeders in that order, limited to development, test and demo environments. This slice's seed is partial and is not the full PX-08 dataset. Until the database side's seeder exists, the backend seed includes a minimal set of these fixtures so the slice runs.
12. Representation details, confirmed by the database owner on 14 December for this first slice: a Resident assignment uses the `Derived` scope type with no scope id, a Terminated lease stores its effective date as its end date, and "today" is the UTC date. The rules themselves are settled in #39. Whether a lease may have no end date remains unresolved and is not decided here.

## AI assistance and verification

GitHub Copilot (Claude) drafted this specification from issue #12, the capstone requirements as recorded in the repository's working specification, and the proposed ADRs, then updated it after review feedback on the authentication and frontend ADRs (#23, #26) and review points from the database owner on 7 and 14 December (resident relationships, antiforgery, stale ADR status, session records, seed split and representation choices). Requirement IDs and the permissions-matrix rows were taken from the requirements; the endpoint design, status-code choices, seed content and task split are proposals. No code for this feature was written or run. The backend foundation mentioned in the work breakdown was built and tested separately and is not part of this specification's evidence. Human review by the track owners is pending, and any claim here that depends on an unaccepted ADR may change.
