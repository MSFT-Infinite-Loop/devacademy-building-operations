# CI command configuration

This repository includes a CI skeleton workflow for pull requests to `preview` and `main`:

- Backend build and tests
- Frontend build and tests
- API style contract checks
- Migration validation (against ephemeral PostgreSQL + Valkey services)
- One-command stack smoke checks (source and published images)
- Container build

The workflow is scaffold-first: when a command is still `__SET_ME__`, the job emits a clear "not implemented yet" notice and skips that command.

## Why this exists

This setup is the minimum scaffold for OPS-C03 style checks while application code is still being created. It allows the team to:

- keep required check names stable,
- wire real commands as soon as the walking skeleton exists,
- keep visible placeholders without pretending an implementation exists.

## Configure commands

Edit `.github/ci/commands.env` and replace each `__SET_ME__` with a real command.

Example placeholders (adjust to your actual project paths/scripts):

```bash
BACKEND_CI_COMMAND="dotnet restore && dotnet build --no-restore && dotnet test --no-build"
FRONTEND_CI_COMMAND="npm ci --prefix src/web && npm run --prefix src/web lint && npm run --prefix src/web test && npm run --prefix src/web build"
API_STYLE_CONTRACT_COMMAND="dotnet test tests/ApiStyle.ContractTests"
MIGRATION_VALIDATION_COMMAND="dotnet test tests/Database.Migrations.Tests"
STACK_SOURCE_SMOKE_COMMAND="podman compose up -d --build && ./ops/scripts/smoke-source.sh && podman compose down -v"
STACK_PUBLISHED_IMAGES_SMOKE_COMMAND="podman compose -f infra/compose.images.yml up -d && ./ops/scripts/smoke-images.sh && podman compose -f infra/compose.images.yml down -v"
CONTAINER_BUILD_COMMAND="podman build -f src/api/Dockerfile . && podman build -f src/web/Dockerfile ."
```

### Current backend/stack wiring

The backend and source-stack commands are now aligned with Petar's local workflow:

- backend: `dotnet build && podman compose up -d db && dotnet test && podman compose down -v`
- source stack smoke: `podman compose up -d --build && podman compose down -v`

In `commands.env`, both are temporarily gated on required files (`InfiniteLoop.slnx` / `compose.yaml`) so `preview` keeps scaffold-safe behavior until backend files are merged.

## Migration validation connection details

The migration-validation job exposes:

- `DATABASE_URL=postgresql://app:app@localhost:5432/app`
- `DB_HOST=localhost`
- `DB_PORT=5432`
- `DB_NAME=app`
- `DB_USER=app`
- `DB_PASSWORD=app`
- `VALKEY_HOST=localhost`
- `VALKEY_PORT=6379`
- `VALKEY_URL=redis://localhost:6379`

Use these values in your migration validation command.

## Branch protection

After each command is truly implemented and has successful PR-run evidence, add these jobs as required status checks on both `preview` and `main`:

- `Backend build and tests`
- `Frontend build and tests`
- `API style contract checks`
- `Migration validation`
- `One-command stack smoke`
- `Container build`

Keep placeholder-backed checks out of required status checks until they execute real commands. For issue `#9` evidence, record unavailable checks as pending rather than complete.

## Related controls not covered by this scaffold

- Code scanning and code quality gates are separate controls and must be configured independently.
- Lint/static analysis and secret-scanning jobs are also separate from this starter file and should be added explicitly.
