# DevAcademy Building Operations

Public monorepo for the DevAcademy 2026-2027 Building Operations Platform capstone.

Public visibility follows the approved exception to the private-repository clauses of GIT-01 and OPS-C01 recorded in [decision D-35](docs/team/decision-register.md#d-35-public-repository-exception). Branch protection, CODEOWNERS, CI, and security evidence still require implementation and verification; public visibility does not approve the Team Charter or other open decisions.

## Status

This repository is in pre-inception setup.

- Team: Carlos Natera, Didier Gbenou, Petar Ivanov, and George Neagoe (provisional until the Team Charter is approved)
- Repository workflow: GitHub-first proposal, pending team confirmation
- Package ownership: TBD
- Advanced packages: TBD
- Product branding: TBD
- Application architecture and technology choices: see the [team decision register](docs/team/decision-register.md) for accepted and open decisions
- Kick-off and release dates: TBD

The official capstone requirements document is authoritative. Derived summaries and AI packs must not replace it.

## Fixed project scope

The team must deliver the seven Core modules:

1. Identity, accounts, scoped roles, and authorization
2. Buildings, floors, units, and an accessible data-driven 2D floor map
3. Persons, ownership, occupancy history, and leases
4. Maintenance requests and work orders
5. Meters, readings, tariffs, billing, and simulated payments
6. Announcements and reliable in-app notifications
7. Audit, role dashboards, and CSV reporting

## Repository layout

```text
.github/       GitHub templates, Copilot instructions, prompts, and later workflows
docs/          Team, architecture, feature, AI, security, testing, and operations evidence
infra/         Containers, deployment, and infrastructure as code
src/           Product source code
tests/         Automated tests
```

See [docs/README.md](docs/README.md) for the documentation index.

## Local development

See the [web README](src/web/README.md) for the standalone frontend scaffold. The scaffold does not connect to the API. Commands for the complete stack are not yet available on this branch.

CI workflow scaffolding is already in place for pull requests to `preview` and `main`. Configure actual CI commands in `.github/ci/commands.env` (see `.github/ci/README.md`).

## Contribution workflow

The requirements prescribe short-lived branches into `preview`, followed by weekly release pull requests from `preview` to `main`. Detailed branch rules, review requirements, and release responsibilities will be confirmed in the Team Charter before implementation begins.

## Requirements material

The canonical repository working specification is in [`docs/capstone-spec/`](docs/capstone-spec/README.md).

- The official DevAcademy requirements remain the conflict-resolution authority.
- [`docs/capstone-spec/PROVENANCE.md`](docs/capstone-spec/PROVENANCE.md) records source version, authorship and repository adaptations.
- [`docs/team/decision-register.md`](docs/team/decision-register.md) records live team choices and unresolved decisions.
- Requirement IDs, levels and scopes must remain traceable in issues, specifications, ADRs and pull requests.
