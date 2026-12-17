# ADR-00N: Application Architecture - Module Boundaries and Workflows

- **Status:** Accepted
- **Date:** 2026-11-23
- **Accepted:** 2026-12-15; [team agreement](../team/decision-register.md#adr-acceptance-2026-12-15)
- **Author(s):** Carlos Natera
- **Requirement IDs:** `ARC-01` to `ARC-04`, `ARC-06`, `M1-02`, `M1-03`, `M1-04`, `M1-05`, `M2-02`, `M3-01`, `M3-05`, `M6-05`, `M7-01` to `M7-05`, `BE-C06`, `BE-A03`, `DB-A01`
- **Supersedes:** None
- **Superseded by:** None

## Context

The capstone sets a modular monolith as the baseline. This ADR defines the logical boundaries inside it: what each module owns, how modules depend on one another, and who leads workflows that cross those boundaries. The backend owns business rules, and the web app, including server-rendered code, accesses persistent data only through the API.

This ADR does not choose the backend stack, project or folder structure, API style, database, authentication approach, caching, worker placement, real-time mechanism, or hosting.

## Decision drivers

- Keep Core requirements easy to trace to code and evidence.
- Give each business fact and rule one authoritative owner.
- Support cross-module workflows without circular dependencies or duplicated business rules.
- Preserve scoped access, auditable changes, reliable notifications, and exact billing.

## Options considered

| Question | Preferred option and advantage | Alternative and trade-off |
|---|---|---|
| Module boundaries | Keep seven logical modules, one per Core area, for straightforward traceability. Keep Audit and Reporting distinct inside M7 so the shared boundary does not hide their different responsibilities. | Split Audit and Reporting into separate modules. That makes their dependency direction clearer but adds a boundary. The spec does not prohibit the split. |
| Person ownership | Keep person identity and contact details in M1, separate from accounts and grants. One module can correct those details even for people who never sign in. | Put person records in M3, close to occupancy workflows. That would make account onboarding depend on M3 rather than keeping person details and account management together. |
| Cross-module dependencies | Allow one-way lookups through module contracts and coordinate multi-module reads where needed. Simple lookups stay simple, but the dependency direction needs review. | Coordinate every cross-module interaction outside the modules. That makes dependencies visible but adds indirection even to simple lookups. |
| Workflow ownership | Let the module that owns the outcome lead. Share audit and outbox mechanics without sharing business logic. | Put every cross-module write in a separate handler. That can clarify workflows with no obvious owner, but it moves straightforward actions away from the modules that own them. |

## Decision

Use seven logical modules mapped one-to-one to M1-M7. These are ownership boundaries, not seven services, databases, or projects.

**Keep technical responsibilities separate (`ARC-02`).** The web app presents the UI, API handlers receive requests and delegate to application use cases, and domain code owns business rules. Persistence, integration adapters, and shared functions such as audit recording support those use cases without owning their business rules.

| Module | Owns |
|---|---|
| **M1 - Identity and Access** | Person records, accounts, and role grants as distinct concepts. A person need not have an account. Accounts are deactivated, never hard-deleted, so their history is preserved. |
| **M2 - Buildings and Map** | Buildings, floors, units, layouts, and manager-set availability. M2 owns the rules that combine those with M3 occupancy and M4 work-order facts into map status. There is no separately editable map status. |
| **M3 - Occupancy** | Ownership, leases, household membership, occupancy history, and point-in-time lease versions. Person-management workflows use M1 rather than maintaining a second person record. |
| **M4 - Maintenance** | Work orders, assignments, transitions, SLA rules, and work-order history. |
| **M5 - Billing** | Meters, readings, tariffs, billing runs, statements, simulated payments, and point-in-time tariff and statement versions. |
| **M6 - Communications** | Announcements and the durable notification inbox. |
| **M7 - Audit and Reporting** | The append-only record of business actions, dashboards, and exports. Reporting may consume authorized audit summaries; audit capture and inspection do not depend on reporting. |

**Keep record history distinct from audit.** M3 and M5 own the point-in-time versions of their business records (`DB-A01`), even if the database captures those versions. M7's audit trail records who did what, when, and with what outcome (`M7-01`); it is not the source for those versions.

**Use explicit contracts and avoid circular dependencies.** The table shows the allowed calls for the workflows described here. Modules do not reach into one another's internal code or storage.

| Caller | Module contracts | Purpose |
|---|---|---|
| M3 - Occupancy | M1 person management | Use the authoritative person record. |
| M3 - Occupancy | M2 unit lookup | Resolve a unit for occupancy workflows. |
| Floor-map use case (application layer) | M2 layout, availability, and map-status rules; M3 occupancy facts; M4 work-order facts | Gather the facts and apply M2's rules without making M2 call M3 or M4. |
| Authorization handlers (application layer) | M1 account and scoped role grants; M2 unit and building scope; M3 resident relationships through ownership, leases, or household membership | Check access to the requested resource. |

**Enforce access at the API boundary.** The API invokes shared application-layer authorization handlers outside M1. They use the contracts above as needed to check the role, scope, and relationship to the requested resource. A Resident role grant alone does not establish that relationship, and M1 does not need to depend on M2 or M3. The [Authentication and Authorization ADR](ADR-Authentication-and-Authorization.md) covers how the API implements these checks.

**Let the module that owns the primary business action lead the workflow.** If it needs another module's result to finish, use that module's contract. If a separate action can happen afterward, the originating workflow need not wait for it. For the 4B leak, M4 leads the work-order action. Shared mechanics commit the work order, required history, audit record, and outbox entry together. After commit, M6 creates the manager's inbox notification, and delivery can be retried without creating duplicates (`M6-05`). Use a separate coordinator when there is no clear workflow owner or when a direct call would create a cycle, not merely because the workflow involves audit or notifications.

Scheduled jobs follow the same rule: the module that owns the outcome owns the job logic, while scheduling, job leases, and outbox dispatch are shared infrastructure (see the [Jobs, Outbox and Real-Time Push ADR](ADR-Jobs-Outbox-and-Real-Time-Push.md)).

## Consequences

- **Positive:** Each rule has a clear home, and workflows reuse audit and outbox mechanics without sharing a central business handler.
- **Negative:** Cross-module work needs explicit contracts and dependency discipline. M3 relies on M1 for person operations, even for people who never sign in.
- **Follow-up actions:**
  - Agree how the backend and database ADRs will enforce the boundaries and atomic writes.
  - Confirm logical record-history ownership with the [database ADR author](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/29#discussion_r4743119041), without prescribing where the tables live.
  - Once the module layout exists, add a CI architecture test for the allowed calls and dependency cycles. Check any new test tooling against `ARC-10` before adopting it.
  - For `ARC-06`, track the C4 views, deployment view, and Scenario A sequence in [issue #33](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/33) and the data model in [issue #7](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/7).

## Evidence and verification

- The proposal was checked against the [architecture requirements](../capstone-spec/10-architecture-tech-policy.md), [backend requirements](../capstone-spec/07-track-backend.md), and [signature scenarios](../capstone-spec/04-product-scenarios-roles-domain.md) in the working specification.
- **Pending:** Review the dependency map for cycles. For the 4B leak, prove that a failed write leaves no partial change and a delivery retry produces one manager inbox entry. For month-end billing, verify that totals reconcile exactly and retrying a simulated payment does not apply it twice. No implementation tests were run.

## AI assistance

GitHub Copilot helped compare alternatives, draft this record, and incorporate [PR #27 review feedback](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/27). The changes were checked against the working specification and the linked ADR proposals. Team acceptance is recorded above; the listed implementation checks remain follow-ups.
