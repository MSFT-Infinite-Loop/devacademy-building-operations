# Changelog

All notable changes to this project will be documented here.

## Unreleased

### Week 6 checkpoint - scaffold and CI (7 to 13 December)

This entry records work merged into `preview` after the documentation checkpoint. It is
not a compliant capstone release. No tag or GitHub Release exists, no runnable backend is
included, and the `v0.1.0` target for 10 December was not met.

- Added the PR CI skeleton and the Preview, ephemeral-preview and Release deployment
  workflows (#32). The commands they run are still `__SET_ME__` placeholders, so the
  jobs skip their checks instead of testing anything, and `Deploy - Preview` fails at
  placeholder validation on each push to `preview`.
- Scaffolded the Next.js frontend for the walking skeleton (#44). Real authentication was
  not tested.
- Added the planning, governance, assurance, readiness, delivery and audit skills
  (#36, #37, #38).
- Added the cross-module data model v0 as a draft, not an accepted schema decision (#39).
- Replaced the project plan with the updated draft for team review (#31).

#### Known gaps

- No backend is in `preview`. The sign-in and role endpoints exist only on feature
  branches. The walking-skeleton specification (#34) was merged on 15 December, after
  this checkpoint closed, and the implementation pull requests have not been opened.
- CI, migration validation and the one-command stack smoke are not wired (#65 is open),
  and secret scanning with full-history coverage is not in place (#64, issue #17).
- No Preview environment, published images or smoke evidence exist.

### v0.1.0 candidate - documentation and governance checkpoint

This entry records a documentation and governance checkpoint, not a compliant
capstone release. It does not establish that a release PR, version tag, or
GitHub Release has been created. `v0.1.0` remains a candidate until the runnable
versioned-image and smoke-test requirements of OPS-C04 and OPS-C05 are met, or
an applicable jury-approved exception is linked. No runnable application is
included in this checkpoint.

- Created the initial repository governance and documentation scaffold.
- Imported the canonical v1.4 capstone working specification, requirement index,
  source provenance, and repository requirements routing.
- Added the team decision register, a draft Team Charter with package ownership
  and release-captain proposals, and the weekly release PR template.
- Accepted the Minimal APIs style ADR and added initial API conventions.
- Added proposed ADRs for application module boundaries, the frontend framework,
  authentication and authorization, caching, jobs/outbox/real-time push, and
  hosting/deployment. Merged proposals are not automatically accepted decisions.
- Added GitHub-native work-item update and effort-logging skills with evidence
  and human-confirmation safeguards.
- Prepared the [captain close-out and handover status note](docs/team/meetings/2026-12-07.md)
  for the 30 November to 6 December captain period.

### Known gaps

- CI and the repository-history secret scan are deferred at the captain's
  request, not reported as passing. History cleanliness remains unverified;
  no authorized requirements exception is linked.
- Application implementation, migrations/seed data, container images,
  deployment, and runtime smoke evidence are not included.
- Team Charter approval, the updated project plan, and remaining foundational
  decisions are still outstanding. This release preparation does not certify
  capstone release readiness or complete those work items.
