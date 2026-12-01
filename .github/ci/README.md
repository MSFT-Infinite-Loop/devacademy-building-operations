# CI command configuration

This repository includes a CI skeleton workflow for pull requests to `preview` and `main`:

- Backend build and tests
- Frontend build and tests
- API style contract checks
- Migration validation (against ephemeral PostgreSQL + Valkey services)
- One-command stack smoke checks (source and published images)
- Container build

The workflow fails intentionally until commands are configured in `.github/ci/commands.env`.

## Why this exists

This setup is the minimum scaffold for OPS-C03 style checks while application code is still being created. It allows the team to:

- keep required check names stable,
- wire real commands as soon as the walking skeleton exists,
- avoid pretending checks passed before commands are defined.

## Configure commands

Edit `.github/ci/commands.env` and replace each `__SET_ME__` with a real command.

Example placeholders (adjust to your actual project paths/scripts):

```bash
BACKEND_CI_COMMAND="dotnet restore && dotnet build --no-restore && dotnet test --no-build"
FRONTEND_CI_COMMAND="npm ci --prefix src/web && npm run --prefix src/web lint && npm run --prefix src/web test && npm run --prefix src/web build"
API_STYLE_CONTRACT_COMMAND="dotnet test tests/ApiStyle.ContractTests"
MIGRATION_VALIDATION_COMMAND="dotnet test tests/Database.Migrations.Tests"
STACK_SOURCE_SMOKE_COMMAND="docker compose up -d --build && ./ops/scripts/smoke-source.sh && docker compose down -v"
STACK_PUBLISHED_IMAGES_SMOKE_COMMAND="docker compose -f infra/compose.images.yml up -d && ./ops/scripts/smoke-images.sh && docker compose -f infra/compose.images.yml down -v"
CONTAINER_BUILD_COMMAND="docker build -f src/api/Dockerfile . && docker build -f src/web/Dockerfile ."
```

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

After first successful runs, add these jobs as required status checks on both `preview` and `main`:

- `Backend build and tests`
- `Frontend build and tests`
- `API style contract checks`
- `Migration validation`
- `One-command stack smoke`
- `Container build`
