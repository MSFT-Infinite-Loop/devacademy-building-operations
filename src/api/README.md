# API

ASP.NET Core on .NET 10. The solution file is `InfiniteLoop.slnx` at the repository root.

## Run

- Whole stack (API, PostgreSQL 16, Valkey 8.1): `podman compose up -d --build` from the repository root. Stop it with `podman compose down -v`. The API image is built from `infra/api.Dockerfile`.
- API only: `dotnet run --project src/api/InfiniteLoop.Api`
- Tests: `dotnet test`

Everything listens on `127.0.0.1:5080`. The local PostgreSQL uses trust authentication and is reachable only from the local machine, so the repository holds no credentials.

| Path | Purpose |
|---|---|
| `GET /health/live` and `/health/ready` | Liveness and readiness (anonymous) |
| `GET /api/v1/system/info` | API name and build version, for smoke checks (anonymous) |
| `GET /openapi/v1.json` | OpenAPI document, Development only (the compose stack runs in Development) |

## Contract

`src/api/InfiniteLoop.Api/openapi/v1.json` is regenerated on every build and committed with the code. It is the contract a typed client is built from, so a contract change shows up in the diff of that file.

## Conventions in place

These implement the API style ADR and `docs/architecture/api-conventions.md`.

- Every failure is RFC 9457 ProblemDetails with a `correlationId`, in every environment. Throw `DomainConflictException` (409) or `DomainRuleViolationException` (422) for business-rule failures; their messages are returned to the caller, so keep them safe.
- `X-Correlation-Id` is accepted or generated, returned on every response, and added to the JSON logs.
- Every `/api` response is `Cache-Control: no-store` unless the endpoint calls `.AllowCaching()`.

## Adding a module

Implement `IApiModule`, map your own `MapGroup` under the `/api/v1` group, and register it in `ApiHost.AddApiServices` with `AddSingleton<IApiModule, YourModule>()`.

## Status

This is a foundation, not the walking skeleton. Authentication, authorization, persistence, rate limiting, ETag and `Idempotency-Key` handling are not built yet and wait for the matching ADRs.
