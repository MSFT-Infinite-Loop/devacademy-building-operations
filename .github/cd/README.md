# CD workflow scaffolding

These workflows implement the ADR-driven hosted delivery shape:

- **preview deploy on `preview` merge**
- **manual release deploy on `main`**
- **per-PR ephemeral preview + teardown**
- **scheduled advanced validation (load, DAST, chaos)**
- **release SBOM generation step**

All commands are placeholders in `.github/cd/commands.env`.
- `preview` and `release` workflows fail clearly until configured.
- The PR-ephemeral scaffold emits a notice and skips deploy/teardown steps until its `PR_PREVIEW_*` commands are configured.

## Why these workflows exist

They map to the currently proposed ADR decisions:

- hosted Preview and Release with Azure Container Apps + ACR,
- OIDC-based GitHub Actions auth for Azure,
- controlled migration before traffic,
- smoke-tested deploy/promotion,
- manual release deployment entrypoint,
- per-PR ephemeral previews with teardown.

## Configure commands

Edit `.github/cd/commands.env` and replace every `__SET_ME__` value.

Suggested implementation direction (adapt to your tooling/scripts):

- `PREVIEW_BUILD_AND_PUBLISH_COMMAND`: build + push commit-tagged web/api images
- `PREVIEW_MIGRATION_COMMAND`: run migration job before traffic
- `PREVIEW_DEPLOY_COMMAND`: deploy Preview revision
- `PREVIEW_SMOKE_TEST_COMMAND`: smoke test Preview endpoint(s)
- `RELEASE_BUILD_AND_PUBLISH_COMMAND`: build + push SemVer-tagged images
- `RELEASE_DEPLOY_CANDIDATE_COMMAND`: deploy candidate revision to Release
- `RELEASE_SMOKE_TEST_COMMAND`: smoke candidate before promotion
- `RELEASE_PROMOTE_COMMAND`: shift/promote traffic
- `RELEASE_ROLLBACK_COMMAND`: rollback traffic when smoke fails
- `PR_PREVIEW_*`: create/seed/test/report URL/teardown for PR-specific preview
- `WEEKLY_LOAD_TEST_COMMAND`: run k6/Azure Load Testing validation against Preview
- `WEEKLY_DAST_COMMAND`: run baseline DAST scan against Preview
- `WEEKLY_CHAOS_TEST_COMMAND`: run dependency/cache chaos scenario and assertions
- `RELEASE_SBOM_COMMAND`: generate SBOM artifact for release image set

## OIDC prerequisites

Before using these workflows, configure:

- `AZURE_CLIENT_ID`
- `AZURE_TENANT_ID`
- `AZURE_SUBSCRIPTION_ID`

in repository or organization secrets/variables, and create matching Azure federated credentials for this repository.

Scope federated credentials to the intended workflow context (for example environment- or branch-scoped subjects) instead of broad repository-wide subjects.

## Remaining release controls (follow-up work)

This scaffold does **not** mean release controls are complete yet. Track and implement these explicitly:

- **OPS-C07:** dependency/container vulnerability scanning and a fail gate for Critical/High findings before promotion.
- **OPS-C08:** automated release tags/notes/records and evidence links from release runs.
- **OPS-A06:** retained SBOM artifacts for every release (not just one-time generation).
