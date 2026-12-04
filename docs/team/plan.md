# Infinite Loop Project Plan

- **Product:** Infinite Loop Building Operations Platform
- **Status:** Draft for team review; not approved.
- **Last updated:** 2026-12-04
- **Work item:** [#3 - Approve the project plan](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/3) (PRC-05). **Issue assignee:** Carlos Natera.
- **Official Week 1:** Started 2 November 2026. **Actual team start:** 23 November 2026 (official Week 4).
- **Release day:** Thursday. **Targets:** `v0.1.0` on 10 December 2026 and `v1.0.0` on 21 January 2027, both conditional on passing release checks.
- **Submission:** End of official Week 12 (18-24 January 2027 if weeks run consecutively). Aim to submit by 22 January; the exact cutoff time and time zone still need confirmation. No break, waiver, or extension is assumed.

The [working specification](../capstone-spec/README.md) guides this plan; the official DevAcademy requirements take precedence. This draft follows the [Team Charter proposal (PR #30)](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/30), tracked in [#2](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/2). It does not record approval of the Charter, plan, or any architecture choice.

This is a living document. Expect it to change, especially over the next few weeks as decisions, dependencies, and team capacity become clearer. Propose further updates through pull requests to `preview` so the team can review the changes and their rationale.

## Repository status

**27 November snapshot.** [PR #18](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/18) merged the requirements pack and governance templates into `preview` on 25 November, not the completed Charter or plan. The 26 November release slot passed without a release PR. At this snapshot, `preview` (`af9698e`) had no runnable application and `main` (`37afe63`) was still the initial scaffold. GitHub reported the repository as public and `main` as protected by a ruleset requiring two approvals and merge commits. The snapshot did not show CODEOWNERS on `preview`, required PR build/test checks, or repository Actions runs.

**4 December update.** `preview` is protected by an active [ruleset](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/rules/28428513) requiring squash merges, one approval, resolution of all review threads, and CodeQL and code quality gates. The active ruleset does not list a merge queue, and build and test status checks are not yet required. The available GitHub status for [#19](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/19) does not identify CodeQL as a merge blocker. If a PR is blocked, verify the reason shown in its merge box before recording the cause. The 10 December release target remains at risk.

## Repository visibility exception and follow-up

Alexandru-Razvan Olariu approved public visibility at the 20 November meeting, as reported by Carlos on 27 November. The exception to the private-repository clauses of GIT-01 and OPS-C01 is recorded as D-35 in [Charter/governance PR #30](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/30), which carries the [decision register](decision-register.md), README, and provenance corrections. A public-safe written approval reference remains pending. Merge that governance record before treating the plan's exception evidence as complete; this does not approve the Charter, plan, or any ADR.

The previous Free private-repository feature limitation no longer blocks code-owner review requests and branch protection. Complete and verify enforcement in [#4](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/4), required CI in [#9](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/9), and public-content review, scanner settings, and full-history secret-scan evidence in [#17](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/17). [Hosting PR #19](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/19) must also reflect public-repository feature availability; adding an environment approval gate remains a separate team decision. No other requirement or release deadline is waived.

## Scope and package ownership

Deliver M1-M7, both signature scenarios as automated end-to-end tests on Release, and all four Core and four Advanced packages. OPS Advanced makes hosted Preview and Release mandatory. Defer optional extensions; the revised schedule does not remove mandatory scope.

| Track | Core and Advanced owner in the Charter draft | Main deliverables and dependencies |
|---|---|---|
| Frontend | Carlos Natera | Role-specific screens, accessible map and list, forms and rendering strategy, streaming and live interactions. Depends on API contracts, seed and layout data, and the agreed auth and deployment topology. |
| Backend | Petar Ivanov | Modular API, resource authorization, domain workflows, jobs, audit, caching, and OpenAPI. Depends on data contracts and on the agreed deployment, telemetry, and real-time design. |
| Data | George Neagoe | Data model, migrations, synthetic seed, integrity constraints, reporting, historical queries, performance and restore evidence. Depends on API use cases and CI migration checks. |
| DevOps | Didier Gbenou | Branch policies, CI, containers, image publishing, scans, hosted environments, release and rollback automation, monitoring, and runbook. Depends on runnable artifacts and documented health and migration behavior. |

These are package assignments, not assignments to lead a cross-track milestone, risk, or escalation. Record the approved assignments in the [Team Charter](charter.md) and `CODEOWNERS`. Frontend and Backend have reported weekly capacity, and Petar has confirmed his usual working window. Carlos's usual working window and Data and DevOps availability are still open. Confirm release and technical coverage in Teams without publishing personal scheduling details.

## Key pull requests for `preview`

This table tracks proposals and PR status, not the accepted stack. A merged proposal is not an accepted decision. Record accepted choices in the [decision register](decision-register.md) with their ADRs.

| Decision or workflow | PR | Proposal and status |
|---|---|---|
| Team Charter | [#30](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/30) | Draft work agreements, package assignments, daily meetings, and Thursday captain rotation. Capacity, coverage, journal locations, and four sign-offs remain open. |
| Frontend framework | [#26](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/26) | Next.js 16+ App Router, React 19.2+, and strict TypeScript. |
| Application boundaries | [#27](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/27) | Seven logical modules in a modular monolith, not seven services. |
| API style and conventions proposal | [#20](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/20) | Merged 27 November with the ADR marked Proposed: versioned ASP.NET Core Minimal APIs by module and shared error conventions. |
| API style and conventions acceptance | [#35](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/35) | Approved in review but still open; proposes marking the ADR Accepted. |
| Database and data model | [#29](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/29) | PostgreSQL and a consolidated relational model for M1-M7. Review the initial schema and seed scope before the skeleton. |
| Authentication and authorization | [#23](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/23) | ASP.NET Core Identity with cookie sessions and API resource-level authorization. Align the cookie and request flow with FE and hosting. |
| Caching | [#22](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/22) | .NET HybridCache with Valkey as the distributed tier. |
| Jobs, notifications, and push | [#28](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/28) | API-hosted background jobs, a transactional outbox, and real-time updates; resolve the cache and hosting dependencies together. |
| Hosting and deployment | [#19](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/19) | Azure Container Apps and Azure Container Registry for hosted environments, retaining one-command local startup. GitHub shows an approving review; the PR is open and the ADR still says Proposed. |
| PR CI skeleton | [#32](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/32) | Open; proposes a starter CI workflow for pull requests into `preview` and `main`. |
| Walking-skeleton specification | [#34](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/34) | Open for review; proposes seeded sign-in and the personalized "My access" page. |
| Work-item and effort workflow | [#24](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/24), [#25](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/25) | Updates to work-item and effort skills; not product or release-pipeline evidence. |

## Official calendar and milestones

The actual start does not restart the course clock. The Charter's four-week captain rotation starts on 30 November (official Week 5) and repeats through the final release. Swaps, reviewers, and cross-track milestone leads are **TBD** unless confirmed in weekly notes. For a missed slot, record what happened and why. Do not backdate tags or skip required approvals.

| Official week | Thursday slot / draft captain | Milestone or outcome |
|---|---|---|
| 1: 2-8 Nov | No release due | Original inception window passed; Charter, plan, backlog, and governance are still in progress. |
| 2: 9-15 Nov | 12 Nov | Original `v0.1.0` milestone missed before the actual start. |
| 3: 16-22 Nov | 19 Nov | Weekly release slot missed before the actual start. |
| 4: 23-29 Nov | 26 Nov | Team started. Requirements pack merged into `preview` and ADRs opened for review; no release PR. |
| 5: 30 Nov-6 Dec | 3 Dec / Carlos | Checkpoint outcome pending confirmation. Record the status of initial ADRs, the walking-skeleton spec, data model v0, branch protection, and CI. Start the slice only once its prerequisites are met. |
| 6: 7-13 Dec | 10 Dec / Petar | At-risk `v0.1.0` target: seeded sign-in, one working UI-to-API-to-DB flow, one-command startup, published images and smoke evidence. |
| 7: 14-20 Dec | 17 Dec / Didier | Integrate identity, map and occupancy foundations and a thin maintenance path. Prove exact-money rounding in domain tests, target hosted Preview, and agree handoffs and holiday coverage. |
| 8: 21-27 Dec | 24 Dec / George; backup captain TBD | Extend maintenance, announcements and audit as capacity allows. Two non-author reviewers TBD. |
| 9: 28 Dec-3 Jan | 31 Dec / Carlos; backup captain TBD | Extend billing, overdue jobs, notification reliability and reporting as capacity allows. Two non-author reviewers TBD. |
| 10: 4-10 Jan | 7 Jan / Petar | Integrate the remaining Core paths and Advanced work, run both scenarios on Preview, and rehearse deployment to Release. Two non-author reviewers TBD. |
| 11: 11-17 Jan | 14 Jan / Didier | Target a release candidate with automated Scenarios A and B on Release, a restore drill, Advanced evidence, and a full acceptance review. |
| 12: 18-24 Jan | 21 Jan / George | Target `v1.0.0` on `main`, verify the deployed build and evidence, and submit by the official deadline. Coverage and exact cutoff still need confirmation. |

## Build order and release checks

1. **Approve the starting point.** Review the frontend, API, database and authentication ADRs ([#6](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/6)) and data model v0 ([#7](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/7)). Confirm local environments ([#8](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/8)), complete GIT-06 enforcement on both branches and approved CODEOWNERS assignments ([#4](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/4)), required CI ([#9](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/9)), and public-content/history review ([#17](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/17)). Track caching and hosting in separate ADRs; resolve deployment assumptions early.
2. **Ship the smallest real slice.** The [walking-skeleton spec (PR #34)](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/34) is still under review. It proposes seeded sign-in for all four roles and a personalized "My access" page backed by the API and database. Use the spec for the proposed scope and authorization checks; [#12](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/12) tracks delivery and acceptance. Verify allowed and denied access, use reproducible seed data, and prove one-command startup from source and published images. For `v0.1.0`, link passing CI (including migration and container checks), the release PR and tag, versioned images, and post-deployment smoke results.
3. **Build by dependency.** Establish scoped identity (M1), buildings and units (M2), and occupancy and leases (M3) first. Use these for the accessible 2D floor map and its equivalent list (M2) and the maintenance workflow (M4). Build reliable notifications (M6) and append-only audit (M7) alongside their first producers. Add metering, deterministic billing and idempotent simulated payments (M5); finish targeted announcements (M6), dashboards and scoped CSV exports (M7). Link stories and acceptance checks to the seven epics in [#5](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/5).
4. **Build Advanced foundations in parallel.** Agree the FE/BE/DB interfaces for concurrency, live updates, outbox, and history, and the OPS deployment and rollback path. Measure each claimed performance improvement against a baseline. Do not leave authorization, accessibility, migration safety, telemetry, or hosting to the last week.
5. **Prove the release.** Use reproducible synthetic seed data for both [signature scenarios](../capstone-spec/04-product-scenarios-roles-domain.md#5-signature-scenarios): the leak in 4B through assignment, notification and resolution, and month-end at Aurora Residence through exact allocation, statement issue, partial payment and overdue handling. Run both end to end on Release and retain keyboard and screen-reader evidence. Verify BLK-01 through BLK-10 and the [submission deliverables](../capstone-spec/15-deliverables-assessment-acceptance.md), including the demo video, runbook, team AI statement, retrospective and individual reflections.

## Open decisions, risks and escalation

The checkpoints are proposed review dates, not promises or evidence that a decision was made. Issue assignments identify who follows up on that work item; the team must separately confirm any broader risk ownership and follow-up dates. Raise a blocker in Teams with its issue link and escalate to the full team by the next working day if there is no path forward.

| Open item | Follow-up owner | Checkpoint and response |
|---|---|---|
| Public-repository governance is incomplete: `preview` is protected, but required CI and CODEOWNERS enforcement are outstanding ([#4](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/4), [#9](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/9)) | Didier Gbenou (issue assignee) | Record the 3 Dec checkpoint findings once confirmed. Verify remaining GIT-06 settings on both branches, approved CODEOWNERS assignments, and required CI with actual settings and run evidence. Escalate gaps; a protected-branch flag alone does not prove compliance. |
| Public content/history may expose secrets, private information, or material without redistribution approval ([#17](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/17)) | Didier Gbenou (#17 issue follow-up) | Review now, verify scanner/push-protection settings, and retain a full-history scan result and redacted evidence. Rotate any exposed secret immediately. Keep the official source document external and obtain a public-safe written visibility-approval reference in #4; do not claim these checks are already complete. |
| Missed November release slots; official calendar details and jury access | Didier Gbenou ([#11](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/11) jury-access follow-up only); broader owner TBD | Confirm what guidance to request on missed slots, official breaks and the exact submission cutoff. Verify access and communication evidence separately in #11. No program response or waiver is recorded. |
| First release at risk from outstanding foundational decisions, spec review, CI, or security evidence | Petar Ivanov (planned 10 Dec release captain) | Confirm and record the 3 Dec checkpoint outcome and remaining blockers. Agree a smaller scope only if it can be verified and still meets all required release checks. If the checks cannot be met for 10 Dec, record the missed slot and blockers in the weekly notes rather than tag a partial release. Keep full-history scan evidence in [#17](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/17). |
| Holiday and final release coverage | TBD | By 17 Dec, confirm technical backups, backup captains for 24 and 31 Dec, and two eligible non-author reviewers for each holiday slot (24 Dec, 31 Dec, and 7 Jan). Verify 21 Jan coverage before final promotion. Record agreed coverage in the weekly notes. Escalate gaps; do not assume a swap or waive review. |
| Compressed schedule and unconfirmed FE/DB handoffs | TBD | Check capacity at the 3 Dec checkpoint and record backups by the 17 Dec handoff. Escalate if either signature scenario, Advanced scope, or individual evidence becomes infeasible. |
| Hosted environments may be late or inaccessible to the jury | TBD | Review hosting on 3 Dec, target hosted Preview by 17 Dec, and prove Release deployment, rollback, access and smoke by the 14 Jan candidate. Escalate if either date slips. |

## Cadence, evidence and approval

- **Meetings:** The team meets every morning from **10:30 to 11:30 GMT**. Keep one dated notes file per weekly check-in under `docs/team/meetings/` with decisions, risks, blockers, owners, dates, and agreed captain swaps.
- **PRs and releases:** Short-lived branch to `preview`: squash merge, one non-author approval. Weekly `preview` to `main`: merge commit, two non-author approvals, no rebase merges. Both require passing CI. The captain uses the [weekly release PR template](../../.github/PULL_REQUEST_TEMPLATE/release.md) to report what shipped versus this plan, what slipped and why, and to link checks, images, smoke evidence, and the rollback plan.
- **Individual evidence:** Record real work through [#10](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/10) and agree on journal locations during Charter review. Each person needs at least 40 evidenced hours, one merge and one cross-track review weekly, at least two authored major-feature specs before AI-assisted implementation, one authored ADR, and a weekly AI Engineering Journal with at least ten entries and three genuine failure analyses. Do not infer effort, reviews, or journal entries.
- **Approval and changes:** The plan coordinator and cross-track action owners are **TBD**. Record all four dated sign-offs before calling the plan approved. For each material change, record the old and new target, reason, consequences, follow-up owner, and decision date in the weekly notes and plan PR. A team approval cannot change official DevAcademy deadlines or requirements.

| Date | What changed | Approval status |
|---|---|---|
| 2026-11-10 | Initial 12-week outline | Draft |
| 2026-11-23 | Updated scope and governance for four participants | Included in PR #18, merged 25 Nov; not plan approval |
| 2026-11-24 | Standalone draft set out the official calendar, actual start, package assignments, build order and release targets | Draft |
| 2026-11-27 | Reconciled the Charter draft and open PR evidence, marked the missed Week 4 release and unresolved owners, and added the 3 Dec checkpoint | Pending team review |
| 2026-11-27 | Recorded private-to-public visibility to unlock GitHub Free governance, updated the branch-policy snapshot, and added enforcement and public-content follow-ups; action owners remain TBD | Visibility exception approved at the 20 Nov meeting as reported by Carlos; written reference pending; plan remains draft |
| 2026-12-01 | Aligned captains with the Charter rotation starting 30 Nov and identified holiday coverage gaps; release targets are unchanged | Captain order confirmed by Carlos; coverage and plan approval pending |
| 2026-12-04 | Addressed the [PR #31 review](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/31#pullrequestreview-6135950645): updated branch and PR status, clarified first-release feasibility and the proposed slice, recorded existing assignments, and made follow-up plan changes reviewable through PRs | Pending team review |
