# ADR-00N: Authentication and authorization

- **Status:** Accepted
- **Date:** 2026-11-25
- **Accepted:** 2026-12-15; [team agreement](../team/decision-register.md#adr-acceptance-2026-12-15)
- **Author(s):** Petar Ivanov
- **Requirement IDs:** ARC-07, BE-C04, SEC-02, SEC-03, SEC-05, SEC-12, ARC-05, ARC-10, AI-06, M1-04, M1-05, M1-06, BE-A06, BE-A04
- **Supersedes:** None
- **Superseded by:** None
- **Depends on:** [Frontend Framework ADR](ADR-Frontend-Framework.md) (Next.js App Router, server-first rendering, and direct API sign-in), [Hosting and Deployment ADR](ADR-00N-hosting-and-deployment.md) (HTTPS, domains, and reverse proxy), and [Jobs, Outbox and Real-Time Push ADR](ADR-Jobs-Outbox-and-Real-Time-Push.md) (real-time connection revocation)

## Context

- BE-C04: ASP.NET Core Identity or OIDC; role AND policy authorization; resource-based handlers for object-level checks; deny by default.
- ARC-05: the browser never stores access tokens in localStorage or sessionStorage; use HttpOnly, Secure, SameSite cookies, directly or through a BFF.
- M1-04: no public self-registration. Administrators invite or create users, and Building Managers invite residents of their buildings. Accounts are never hard-deleted.
- M1-05 and M1-06: object-level authorization, with the API as the enforcement point.
- SEC-02: lockout or throttling and defined session and token lifetimes. **The spec gives no numbers; the team must choose and record them here.**
- SEC-03: deny by default, with IDOR tests. SEC-05: CSRF defence and a CORS allow-list. SEC-12: sign-in rate limiting.
- The team is now four people, and BE Advanced is mandatory for a team of four. That makes two Advanced items part of this decision:
  - BE-A06: rate limiting on sign-in, password reset and other abuse-prone endpoints, with `429` and `Retry-After`, plus OpenTelemetry metrics and a dashboard.
  - BE-A04: server-to-client push (SignalR or SSE) authorised per user and per building, so authentication must also work on the real-time connection.
- Allowed identity providers: ASP.NET Core Identity, Entra ID, Keycloak, OpenIddict.
- DEL-02 and OPS-C04: the jury must start the whole stack with one command and demo accounts for every role.

## Decision drivers

1. No self-registration surface (M1-04); no tokens in browser storage (ARC-05).
2. The stack must run offline from one command, with no external tenant dependency.
3. A deactivated account must lose access promptly and demonstrably.
4. Object-level checks must run after the resource is loaded.
5. Resistance to brute force, account enumeration and CSRF.
6. Low complexity, and licence compliance (ARC-10, AI-06).

## Options considered

### Option 1: ASP.NET Core Identity with cookie authentication and our own endpoints (no `MapIdentityApi`)

- **Advantages:** Self-contained. Cookies satisfy ARC-05. Built-in lockout, PBKDF2 hashing and security stamp. Admin-created and invited users are straightforward to model.
- **Disadvantages:** We write sign-in, sign-out, invitation and reset endpoints ourselves. Cookies make CSRF defences mandatory.
- **Risks:** Defaults that must be overridden: `SecurePolicy` is `SameAsRequest`; the security stamp is only revalidated every 30 minutes; the cookie lasts 14 days sliding; lockout only counts failures when the sign-in call asks for it.

### Option 2: `MapIdentityApi<TUser>` as provided

- **Advantages:** Very little code.
- **Blockers:** It maps an unauthenticated `POST /register`, which conflicts with M1-04. It is documented for simple scenarios, and its bearer tokens are proprietary and would need to live somewhere in the browser (ARC-05).
- **Risks:** Disabling or replacing endpoints defeats its purpose.

### Option 3: External OIDC provider (Entra ID, Keycloak or OpenIddict)

- **Advantages:** Standards-based, SSO, token features. Keycloak and OpenIddict can be self-hosted.
- **Disadvantages:** More moving parts in the one-command stack. Entra ID needs a tenant and network. OpenIddict (Apache-2.0) needs significant setup.
- **Risks:** Uses time needed for Core features. Reasonable only as a deliberately chosen Advanced item.

## Decision

**Decision:** Option 1, with the rules below.

### Session and cookie

- Cookie authentication via Identity. `HttpOnly`, and `SecurePolicy = Always`.
- `SameSite=Lax`. The browser reaches the API on the same site as the web app, through the topology in the next section. If the API must be cross-site, the decision is revisited, because `SameSite=None` would raise CSRF exposure.
- Values proposed in the table below.

### Sign-out and session invalidation (M1-01, SEC-02)

Clearing the cookie only stops one browser from sending it; another copy of the same cookie would still be accepted until it expires. SEC-02 says sign-out invalidates the session, so the expected behaviour is:

- **Once sign-out succeeds, the API rejects the signed-out session on the next protected request, even if its cookie has not expired. A separate sign-in for the same user, for example on another device, keeps working.**
- The API therefore checks the session on the server, not only the cookie's signature and expiry. Updating the user's security stamp would end every session of that user, so it is reserved for deactivation and for changes of role or scope (below), not for ordinary sign-out.
- The mechanism is chosen during implementation (for example a server-side session record that sign-out revokes and cookie validation checks, or a server-side ticket store). It must not depend on the Next.js server clearing a cookie.
- Acceptance test: sign in, keep a copy of the cookie, sign out, replay the copy on a protected endpoint and expect `401`; a second session for the same user still gets `200`.
- Live connections opened with the signed-out session are closed (see Real-time connections).

### Frontend topology (Next.js)

The Frontend Framework ADR selects Next.js with server-first rendering, so pages are rendered by a Next.js server that fetches data from this API on the user's behalf, while interactive parts run in the browser. That shapes the auth design:

1. **Single origin.** The browser sees one origin. The ingress or reverse proxy sends `/api` and the real-time hub path to the API, and everything else to Next.js. This gives SignalR a WebSocket path without relying on Next.js as a proxy. Whether Azure Container Apps ingress can provide the necessary path routing, WebSocket support, forwarded headers, and session affinity without an extra proxy container is **not verified**. The session cookie stays `HttpOnly` and is not readable by browser code (ARC-05).
2. **Server-side calls forward identity.** When the Next.js server calls the API for a page render, it forwards the user's session cookie. It never uses a shared service credential, so the API still authorises as the real user (M1-05, M1-06). The walking skeleton does not forward the client address on `GET /api/v1/me` because the API does not use it for that read. If a future server-side call needs the address for an API policy, forward only the proxy-established address after verifying the proxy path and configuring the API to trust the Next.js hop. Next.js must not cache personalised responses across users, and the API sends `Cache-Control: no-store` on authenticated responses (see the API style ADR).
3. **Trusted forwarding.** The API honours forwarded-address headers only from configured proxy hops (`KnownProxies` or `KnownNetworks`). For direct sign-in, that hop is the same-origin proxy. Without trusted forwarding, direct sign-in requests share the proxy's address-based rate limit. The address-plus-username limit and account lockout remain separate protections.
4. **CSRF.** Antiforgery validation and origin checks stay at the API for every unsafe cookie-authenticated request. For writes that the Next.js server relays (for example from a Server Action), it forwards the antiforgery cookie and `X-XSRF-TOKEN` header. Whether Next.js Server Actions' own origin check can stand in for the browser-side token is **not verified** and is raised with the frontend owner. The API does not rely on it.
5. **Sign-in flow.** This follows the frontend ADR ([#26](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/26)). Next.js renders the sign-in page, but the browser submits the sign-in request directly to the API through the same-origin proxy. The API validates the antiforgery token and sets the session cookie itself, so the Next.js server neither relays the form submission nor passes a `Set-Cookie` header back. After sign-in, Next.js only forwards the user's session cookie when it fetches data to render a protected page (point 2). Sign-in and CSRF enforcement therefore stay at the API. How the sign-in page obtains its antiforgery token is verified during implementation.

### Deactivation (M1-04)

- Deactivating a user sets `IsActive = false` **and** updates the user's security stamp.
- The sign-in path refuses inactive users.
- The security-stamp validation interval is set short, so an existing cookie stops working within that bound. Ordinary sign-out is covered in its own section above and ends only the signed-out session.
- An integration test must prove that a deactivated user's existing session is rejected within the chosen bound.

### Authorization

- Deny by default: every `/api/v1` route group requires an authenticated user unless an endpoint is explicitly marked anonymous, and a convention test fails when an endpoint has no authorization metadata. A global fallback policy is not used, because it would answer unknown URLs with `401` instead of `404`.
- Role policies, plus `AuthorizationHandler<TRequirement, TResource>` invoked imperatively through `IAuthorizationService` **after** the resource is loaded. Attribute-only checks run before data loading and cannot do object-level checks.
- Every object-level endpoint gets an IDOR test (SEC-03).
- **Source of truth:** the [roles and permissions matrix](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/blob/preview/docs/capstone-spec/04-product-scenarios-roles-domain.md#4-roles-and-permissions-matrix) in the working specification defines what each role may do, and authorization tests are generated from it (BE-C11, SEC-03).
- An action is allowed only when all three hold: the role assignment permits it, that assignment's scope covers the resource (for example the building), and any relationship the matrix requires is true (for example "own" or "assigned"). Each assignment is evaluated on its own and they are never merged: someone who is a Building Manager at Aurora and a Resident in another building has manager rights at Aurora only.
- The same rules apply to lists, counts, dashboard totals and CSV exports, not just single records. The query applies the scope and relationship filter, so results never include or reveal records the user could not open. Where the matrix limits what a resident sees (for example no other residents' personal data on the floor map), the response omits those fields.
- A resident's relationship to a unit comes from the ownership, lease and lease-tenant, or household-member records proposed in the database ADR, and the role assignment supplies the account's role and building scope. The resource-based handlers read these relationships and the API enforces them (M1-05, M1-06).

### Real-time connections (BE-A04)

The same cookie authenticates the SignalR connection (or an SSE stream if that were chosen instead). The jobs, outbox and real-time ADR defines the mechanism, and this ADR constrains it:
- Because SignalR does not revalidate the user during a connection, the connection must load the user's current `IsActive` state and assignments from the database when it is established, and record which session it was opened with.
- Deactivation and changes of role or building scope publish a revocation event to every API instance, and each instance aborts that user's connections.
- **Sign-out** publishes the same kind of event for the signed-out session only. Connections opened with that session are closed, and the same user's other sessions stay connected.
- Recipients are resolved server-side, and push is addressed to `user:{id}` only; there are no client-chosen groups.
- The browser's `Origin` is checked when the connection opens, whether or not the negotiation step is used (the jobs ADR considers a mode that skips negotiation). Antiforgery applies to the negotiation request when it is used.

### Anonymous endpoints (the full list)

Sign-in, invitation redemption, password-reset request and completion, antiforgery-token issuance, and explicitly designated health checks. Everything else requires authentication through its route group.

### Sign-in hardening (SEC-02, SEC-12, BE-A06)

- Sign-in calls `PasswordSignInAsync(..., lockoutOnFailure: true)`, so failed password checks count towards a per-account lockout that is stored in the database and therefore shared by every API replica.
- Three controls apply, each covering a different attack (proposed values are in the table below):
  1. **Address plus username.** The limiter partitions on the trusted client address combined with a hashed, normalised username. It limits that *pair* (one source guessing one account), not the address or the account on its own.
  2. **Address alone.** One source trying many usernames.
  3. **Account lockout.** Many addresses attacking one account.
- **Shared across replicas?** No, not for the first two. The built-in ASP.NET Core rate limiter keeps its counters in each process's memory, so those limits apply per API replica and the effective ceiling grows with the replica count (the hosting ADR sets up to 3 for the v1 baseline). Thresholds are chosen as per-replica values and recorded with that caveat. Only the lockout is shared. A shared limiter (for example backed by Valkey) is not part of this design; revisit it if the replica count or evidence of abuse requires it.
- `429` rejections set `Retry-After` explicitly from the lease metadata in `OnRejected`.
- **Password reset (proposed decision: implement it, after the walking skeleton).** BE-A06 names password reset as an endpoint to protect, and it reuses the invitation token design below, so accounts can be recovered without an administrator. It is not part of `v0.1.0`. Reset request and completion are anonymous, antiforgery-protected and covered by the same limiter family (address plus hashed email for requests, address plus token for completion). Email delivery stays demo-safe: an isolated local development mailbox (smtp4dev or Mailpit, per the architecture policy), with no real mail in the one-command stack. Reset tokens, reset links and message bodies are never written to application or diagnostic logs (SEC-10), so a log sink is not an acceptable stand-in. Invitation redemption and any other abuse-prone endpoint use the same family, and rejections and lockouts are exported as OpenTelemetry metrics for the BE-A06 dashboard.
- **Responses.** Every *failed* sign-in returns the same generic ProblemDetails, with the same shape and similar timing, whether the username is unknown, the password is wrong, or the account is inactive or locked. A *successful* sign-in is, of course, distinct. A password-reset request responds the same way, with similar timing, whether or not the account exists. Targeted-lockout abuse is a known trade-off, bounded by the rate limits.

### Invitations (M1-04)

Invite tokens are high-entropy and single-use, expire, and are revocable. They are stored only as hashes and scoped to the invited email, role and building. They are excluded from logs. The redemption page sets a no-referrer policy. Resending an invite revokes the previous one.

### CSRF (SEC-05)

- Antiforgery validation is required on every unsafe-method cookie-authenticated endpoint, including sign-in and sign-out. The `XSRF-TOKEN` cookie and `X-XSRF-TOKEN` header carry it.
- Minimal API JSON endpoints do not validate antiforgery automatically, so a group-level endpoint filter calls `IAntiforgery.ValidateRequestAsync`. To be confirmed during implementation.
- Origin or `Sec-Fetch-Site` checks are added as defence in depth.
- CORS is an explicit origin allow-list; no wildcard with credentials.

### Values to be chosen by the team (SEC-02)

The last column shows what the first implementation (issue #12) uses so far. These values are provisional placeholders for the team to confirm. Accepting this ADR does not confirm them.

| Setting | .NET default (reference) | Provisional value in the first implementation |
|---|---|---|
| Cookie lifetime / sliding expiration | 14 days, sliding | 8 hours absolute, not sliding. Each sign-in creates a server-side `UserSession` record, and every request checks that it is not revoked or expired |
| Security-stamp validation interval | 30 minutes | Not relied on for ordinary sessions. Every request checks the session record and the account's `IsActive`, so sign-out and deactivation take effect immediately |
| Lockout threshold / duration | 5 attempts / 5 minutes | 5 consecutive failures / 5 minutes (the default) |
| Password policy | min. length 6 | Minimum length 12, no composition rules |
| Sign-in limit: address plus username | none | 5 attempts per minute, per replica, with the email hashed in the limiter key. Over the limit returns `429` with `Retry-After` |
| Sign-in limit: address alone | none | 20 attempts per minute, per replica |
| Password-reset request limit | none | Not implemented, because password reset is not built yet. The proposal of 3 requests per 15 minutes per address plus hashed email stays open |
| `RequireUniqueEmail` | false | true |

## Consequences

### Positive

- No self-registration surface, and the stack runs fully offline.
- Object-level authorization is explicit and testable.
- Deactivation behaviour is defined, bounded and testable.

### Negative

- More custom endpoints to write and test (sign-in, sign-out, invite, reset).
- Email delivery for invites and resets needs a demo-safe design.
- Cookie authentication makes CSRF handling mandatory in the frontend too.
- A very short security-stamp interval costs a database read per request.

### Follow-up actions

1. Confirm how the hosted ingress or reverse proxy implements the agreed single-origin cookie topology, including trusted forwarding.
2. Fill in the table above and record the reasoning.
3. Verify during implementation (**not yet done**): deactivation within the bound; a replayed copy of a signed-out session's cookie is rejected while another session for the same user still works; antiforgery on JSON endpoints; generic responses and `Retry-After` on `429`; a Next.js server-side render that forwards the session cookie and does not forward client address headers for `GET /api/v1/me`.
4. Design the invite and reset flow, plus demo accounts for every role (DEL-02).
5. Package licences: `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15 is MIT, read from its NuGet metadata on 2026-11-27 (via the Microsoft package feed proxy). Re-check any package added later.
6. Verify during implementation (**not yet done**): cookie authentication on a SignalR connection, including the `Origin` check on a direct WebSocket connection (with and without negotiation), aborting connections on deactivation across two instances and closing only the signed-out session's connections on sign-out (see the jobs, outbox and real-time ADR), and OpenTelemetry metrics for rate-limit rejections.
7. Team to confirm the proposed numbers in the table above (SEC-02, SEC-12) and the password-reset decision.

## Evidence and verification

- No code was built or run for this draft. Sources are documentation and source reading.
- Microsoft Learn (links resolve, `view=aspnetcore-10.0`):
  - https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity
  - https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie
  - https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resourcebased
  - https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery
  - https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit
- Source: `MapIdentityApi` in dotnet/aspnetcore, branch release/10.0 (`src/Identity/Core/src/IdentityApiEndpointRouteBuilderExtensions.cs`), which maps an unauthenticated `/register`. The defaults in the table were read from the Identity documentation and source.
- Licences read from repositories: dotnet/aspnetcore is MIT; OpenIddict is Apache-2.0. The licence of `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15 (MIT) was read from NuGet package metadata on 2026-11-27; other packages are not verified.
- Requirement wording (M1-04, SEC-02, ARC-05, BE-C04) was re-confirmed against capstone requirements v1.4.

## AI assistance

GitHub Copilot (Claude) researched the cited documentation and repositories and drafted this ADR. A second AI review pass critiqued earlier versions and its findings were fixed; later edits (four-person scope, alignment with the frontend, architecture, hosting and database drafts) were not separately reviewed. The claims about platform behaviour come from documentation and source reading, and no code was built or run for this ADR, so none is verified by experiment. Team acceptance is recorded above. Verification is tracked as implementation follow-up (see Follow-up actions).
