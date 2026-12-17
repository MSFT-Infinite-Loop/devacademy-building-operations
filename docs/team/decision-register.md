# Team decision register

- **Status:** Active
- **Last updated:** 2026-12-15
- **Purpose:** Canonical record of live team decisions, proposals, and unresolved choices

The official DevAcademy requirements define the allowed and mandatory boundaries. This register records the team's choices and explicitly approved program exceptions without rewriting the static requirements.

## Status definitions

- **Decided:** A choice has been explicitly made.
- **Provisional:** The current direction is usable for planning but still requires team confirmation or supporting evidence.
- **Open:** No choice has been made.
- **Jury-dependent:** The team requires a jury or program decision.

Do not treat a provisional or open entry as approved.

## Decision register

| ID | Decision | Status | Current position | Evidence or follow-up |
|---|---|---|---|---|
| D-01 | Team size and members | Decided | Four members: Carlos Natera, Didier Gbenou, Petar Ivanov, and George Neagoe (`geneagoedev`) | `docs/team/charter.md` and organization membership |
| D-02 | Core and Advanced package ownership | Open | TBD | GitHub issue #2 |
| D-03 | Advanced package scope | Decided | Four-person scope requires FE Advanced, BE Advanced, DB Advanced, and OPS Advanced | 05 §3 and GitHub issue #2 |
| D-04 | Repository and board host | Decided | GitHub organization `MSFT-Infinite-Loop`, organization repository, and organization Project; repository visibility is governed by D-35 | GitHub issue #4; D-35 supersedes the original private-repository position |
| D-05 | Product name and branding | Provisional | `Infinite Loop Building Operations Platform` | Confirm in the Team Charter |
| D-06 | Frontend framework | Decided | Next.js 16+ App Router, React 19.2+, and strict TypeScript. Render data-dependent pages server-first and keep interactive parts in the browser. Use a typed API client and no shared cache for personalized data. | [Frontend Framework ADR](../adr/ADR-Frontend-Framework.md), [team agreement](#adr-acceptance-2026-12-15) |
| D-07 | API style | Decided | Minimal APIs with one endpoint group per module, versioned by URL segment under `/api/v1`; ProblemDetails errors | [ADR-API-Style](../adr/ADR-API-Style.md), pull request #20 |
| D-08 | Database engine | Decided | PostgreSQL, with PostgreSQL 16 as the local development and CI baseline. The logical data model, persistence conventions, and hosted PostgreSQL service and version (under D-11) remain open. | Team approval reported by Carlos Natera on 2026-12-14; [engine discussion in PR #29](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/29#discussion_r4915070715). The database ADR remains Proposed. |
| D-09 | Identity and authentication | Decided | ASP.NET Core Identity with dedicated endpoints and Secure, HttpOnly, SameSite=Lax session cookies. The browser signs in directly to the API through the same origin. The API enforces antiforgery, server-side session invalidation, and deny-by-default role, scope, and object-level authorization. Sign-in identifier, session settings, and rate-limit thresholds remain open. | [Authentication and Authorization ADR](../adr/ADR-Authentication-and-Authorization.md), [team agreement](#adr-acceptance-2026-12-15) |
| D-10 | Caching approach | Decided | ASP.NET Core HybridCache with in-process L1 and Valkey L2. Authorize before lookup, use scope-aware keys, and set explicit expiry and tag invalidation. Per-read TTLs and client package versions are implementation follow-ups. | [Caching ADR](../adr/ADR-Caching.md), [team agreement](#adr-acceptance-2026-12-15) |
| D-11 | Hosting and deployment | Decided | Azure Container Apps and Azure Container Registry for separate hosted Preview and Release environments. Use Key Vault for runtime secrets, run migrations before traffic, and gate Release promotion on smoke tests. Exact region, hosted database service/version, ingress, and additional environment reviewers remain open. | [Hosting and Deployment ADR](../adr/ADR-00N-hosting-and-deployment.md), [team agreement](#adr-acceptance-2026-12-15) |
| D-12 | CI/CD platform | Decided | GitHub Actions with Azure OIDC federation for deployments. Deploy Preview after merges; the release captain starts Release deployment manually after the approved release PR merges. Deployment workflows and branch checks require implementation evidence. | [Hosting and Deployment ADR](../adr/ADR-00N-hosting-and-deployment.md), [team agreement](#adr-acceptance-2026-12-15), GitHub issue #4 (runner test evidence) |
| D-13 | Local container engine | Open | Podman Desktop or Rancher Desktop | GitHub issue #8 |
| D-14 | Background-job host and mechanism | Decided | Run jobs and the transactional outbox dispatcher as API-hosted `BackgroundService`s, with `PeriodicTimer`, `TimeProvider`, and database leases. Use idempotent jobs and consumers, with at least one API replica running. | [Jobs, Outbox and Real-Time Push ADR](../adr/ADR-Jobs-Outbox-and-Real-Time-Push.md), [team agreement](#adr-acceptance-2026-12-15) |
| D-15 | Advanced real-time mechanism | Decided | Use SignalR for authorized per-user refresh hints; the client refetches through the API. Valkey is a backplane candidate, not an accepted implementation. The backplane and connection settings remain open pending compatibility and two-instance tests. | [Jobs, Outbox and Real-Time Push ADR](../adr/ADR-Jobs-Outbox-and-Real-Time-Push.md), [team agreement](#adr-acceptance-2026-12-15) |
| D-16 | Frontend component library | Decided | Use shadcn/ui as the starting point for editable shared controls. | [Frontend Framework ADR](../adr/ADR-Frontend-Framework.md), [team agreement](#adr-acceptance-2026-12-15) |
| D-17 | Weekly sync, release-captain rotation, and working agreements | Open | TBD | Team Charter |
| D-18 | Optional extensions | Provisional | None until Core and both signature scenarios work | Revisit after Core completion |
| D-19 | Requirements authority model | Decided | The repository pack is the canonical working specification; official DevAcademy requirements v1.4 remain the conflict-resolution authority | `docs/capstone-spec/PROVENANCE.md` |
| D-20 | Effort evidence model | Decided | Structured effort comments on leaf GitHub issues; `Completed Hours` stores the verified eligible total | GitHub issue #10 |
| D-21 | Pull-request readiness gate | Decided | Continue committing on the feature branch; create a PR only after the branch owner reviews the final diff and explicitly declares it ready | GitHub issues #4 and #10 |
| D-22 | Requirements-pack contact data | Decided | Retain necessary names and roles; remove personal email addresses before import | Pack-import review |
| D-23 | Requirements-pack templates | Decided | Maintain one canonical repository template set; reconcile pack requirements into it and omit duplicate active templates from the imported pack | Pack-import review |
| D-24 | Requirements-pack generated files | Decided | Commit `requirements.csv` as the static structured index; do not generate or commit `CAPSTONE-FULL.md` | Pack-import review |
| D-25 | Requirements-pack Scout references | Decided | Remove unsupported Scout and `/devacademy-capstone` references; rely on canonical repository Copilot instructions | Pack-import review |
| D-26 | Requirements-pack effort template | Decided | Preserve all effort-evidence options allowed by the requirements; omit the unused CSV template and point to the GitHub-native team decision | D-20 and pack-import review |
| D-27 | Pack file 19 integration | Decided | Keep the decision-option catalogue, jury questions, and reusable risks; remove live team state, contact details, worksheets, and draft addressed emails; link to this register | Pack-import review |
| D-28 | Requirements-pack mutability | Decided | Import README, files 00–19, and `requirements.csv` as an immutable validated v1.4 snapshot; omit validator and generation tooling | Pack-import review |
| D-29 | Requirements-pack authorship attribution | Decided | Credit Petar Ivanov prominently in `docs/capstone-spec/PROVENANCE.md`; Carlos authors the import commit; do not add a Petar co-author trailer without explicit consent | Pack-import review |
| D-30 | Copilot requirements routing | Decided | Add concise routing to the canonical repository Copilot instructions and load only relevant pack files per task; do not copy the full standalone pack instructions | Pack-import review |
| D-31 | Official requirements document storage | Decided | Store version/date/status metadata only; keep the official document in its approved external location | `docs/capstone-spec/PROVENANCE.md` |
| D-32 | Stale pack status snapshots | Decided | Remove team-specific snapshot statements from the imported pack and direct readers to the canonical team decision register | Pack-import review |
| D-33 | Weekly release PR template | Decided | Maintain the canonical release PR template at `.github/PULL_REQUEST_TEMPLATE/release.md` for GitHub-prefilled `preview` to `main` release PRs | Pack-import review |
| D-34 | Requirements-pack row integrity | Decided | Preserve all 234 validated requirement rows exactly during import; adapt only surrounding guidance and repository integration material | Pack-import review |
| D-35 | Public repository visibility exception | Decided | Public central monorepo to use GitHub Free public-repository governance features; exception covers only the private-repository clauses of GIT-01 and OPS-C01 | Alexandru-Razvan Olariu's meeting approval on 2026-11-20, reported by Carlos on 2026-11-27; written reference TBD; see below |
| D-36 | Official kick-off and effort eligibility | Decided | Official kick-off / Week 1: 2026-11-02. Actual team start: 2026-11-23; this does not reset the calendar or set the eligibility cutoff. Exclude work before the official kick-off from `Completed Hours` and the 40-hour requirement; retain any records for audit. | Carlos confirmed both dates and requested the exclusion on 2026-12-04 during the [PR #25](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/25) review follow-up. The exclusion is a chosen policy, not a claimed jury ruling. |
| D-37 | Application architecture | Decided | Use a modular monolith with seven logical M1-M7 modules. Keep web, application, domain, and persistence responsibilities separate. Modules use explicit contracts, and the module that owns the outcome leads each workflow. Business record history is distinct from the M7 audit trail. | [Application Architecture ADR](../adr/ADR-Application-Architecture.md), [team agreement](#adr-acceptance-2026-12-15) |

## D-35: Public repository exception

- **Approval and evidence:** Carlos reported on 2026-11-27 that Alexandru-Razvan Olariu approved public visibility in the team meeting on 2026-11-20 ("last Friday"). No written approval reference was supplied. Record a public-safe confirmation or meeting-note reference in [issue #4](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/4); that evidence remains pending.
- **Reason:** GitHub Free public repositories support [code-owner review requests](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/about-code-owners) and [protected branches](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches), unlike Free private repositories. A CODEOWNERS file alone does not enforce approval.
- **Verified on 2026-11-27:** GitHub reports this repository public, with an active `main` ruleset and `preview` unprotected. CODEOWNERS is absent on `preview`; required PR build/test status checks and Actions-run evidence are still missing. Secret-scanning and push-protection settings have not been verified.
- **Follow-up:** Complete and verify [GIT-06 protections](../capstone-spec/14-process-git-planning.md#3-branch-model-and-mandatory-branch-protection) and approved CODEOWNERS assignments through issue #4, required CI through [issue #9](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/9), and public-content review plus full-history secret-scan evidence through [issue #17](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/17).
- **Limits:** Only repository visibility is excepted. Jury access, review and release rules, security/privacy, and all other requirements remain in force. This does not approve the Charter, plan, or ADRs, or grant redistribution permission for the official requirements document or third-party material. Keep private communications, contact details, and secrets out of public content; application data must remain synthetic.

## ADR acceptance (2026-12-15)

Carlos Natera reported unanimous team agreement in Teams on 2026-12-15 to accept the Frontend Framework, Application Architecture, Authentication and Authorization, Caching, Hosting and Deployment, and Jobs, Outbox and Real-Time Push ADRs. D-06, D-09 through D-12, D-14 through D-16, and D-37 record their selected directions. This agreement does not accept the separate database ADR, resolve options the accepted ADRs leave open, or certify implementation or deployment verification.

## Maintenance

1. Update this register when a decision changes status.
2. Link material architecture decisions to the accepted ADR.
3. Link working-agreement decisions to the approved Team Charter.
4. Record superseded decisions instead of silently deleting their history.
5. Update repository AI instructions when a decision changes architecture, commands, security rules, or workflow.
