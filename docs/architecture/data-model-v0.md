# Data model v0

**Status:** Draft for team review; not an approved schema or implementation.

**Work item:** [#7](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/7).
**Inputs:** [database ADR proposal #29](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/29),
[walking-skeleton spec proposal #34](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/34),
and [domain requirements](../capstone-spec/04-product-scenarios-roles-domain.md).
Those proposals can change; the official requirements remain authoritative.

This is an inception-level logical model for M1-M7 (DB-C02), followed by an
initial dictionary for the walking skeleton. It is not a complete data
dictionary, a physical schema, or evidence that DB-C02 is finished. Names,
types, cardinalities and constraints are proposals unless stated as requirements.

## Cross-module relationships

The diagram omits supporting associations and does not specify physical tables.
In particular, work orders have either a unit or a common-area location, and
meters have either a unit or a building scope. The diagram does not enforce
those exclusive choices.

```mermaid
erDiagram
    PERSON ||--o| USER_ACCOUNT : "may have"
    USER_ACCOUNT ||--o{ ROLE_ASSIGNMENT : receives
    BUILDING ||--o{ FLOOR : contains
    FLOOR ||--o{ UNIT : contains
    FLOOR ||--o{ COMMON_AREA : contains
    FLOOR ||--|| FLOOR_LAYOUT : has
    PERSON ||--o{ OWNERSHIP : holds
    UNIT ||--o{ OWNERSHIP : "has dated"
    UNIT ||--o{ LEASE : "has dated"
    LEASE ||--o{ LEASE_TENANT : includes
    PERSON ||--o{ LEASE_TENANT : "is tenant"
    PERSON ||--o{ HOUSEHOLD_MEMBER : "may be"
    UNIT ||--o{ HOUSEHOLD_MEMBER : houses
    UNIT o|--o{ WORK_ORDER : "may locate"
    COMMON_AREA o|--o{ WORK_ORDER : "may locate"
    PERSON ||--o{ WORK_ORDER : reports
    WORK_ORDER ||--o{ STATUS_CHANGE : has
    WORK_ORDER ||--o{ COMMENT : has
    WORK_ORDER ||--o{ ATTACHMENT : has
    UNIT o|--o{ METER : "may scope"
    BUILDING o|--o{ METER : "may scope"
    METER ||--o{ METER_READING : has
    BUILDING ||--o{ TARIFF : has
    BUILDING ||--o{ COMMON_EXPENSE : has
    BUILDING ||--o{ BILLING_RUN : has
    BILLING_RUN ||--o{ STATEMENT : produces
    UNIT ||--o{ STATEMENT : receives
    STATEMENT ||--o{ STATEMENT_LINE : contains
    STATEMENT ||--o{ PAYMENT : receives
    USER_ACCOUNT ||--o{ NOTIFICATION : receives
```

| Module | Other concepts and boundaries not fully shown above |
| --- | --- |
| M1 Identity | A role assignment has an appropriate building, unit or platform scope. An assignment alone does not establish residence or authorize access. |
| M2 Buildings | FloorLayout holds geometry, not manually maintained occupancy or live work-order status. |
| M3 Occupancy | Ownership, lease tenants and household membership contribute to occupancy history. LeaseHistory records point-in-time lease versions. |
| M4 Maintenance | SlaPolicy determines targets; a work order can have an eligible assigned technician, status history and separate public and internal comments. |
| M5 Billing | TariffHistory and StatementHistory retain point-in-time versions. Adjustments or credit notes correct issued statement content. |
| M6 Communication | Announcements target buildings, floors and roles; association and audience-combination details are open. Notifications are per account. |
| M7 Audit | AuditRecord records actions and outcomes. It is distinct from M3/M5 record versions; the grouping states logical ownership, not physical placement. |

## Walking-skeleton dictionary

This covers only the proposed first slice in PR #34. Physical types, nullability,
column names, Identity mapping and deployment details remain to be agreed.
An identifier below means a proposed stable key, not a selected generation
algorithm. Credentials must be managed by the selected identity mechanism,
not stored as plaintext.

| Concept | Proposed information and purpose | Relationships and rules |
| --- | --- | --- |
| Person | Identifier and minimum identity/contact information needed for the agreed sign-in and resident workflows. Each personal field and its purpose still need review (M3-01, SEC-13). | May exist without an account; can be a tenant and have multiple roles (M1-03). |
| UserAccount / Account | Identifier, sign-in identity, active/deactivated state and provider-managed authentication data. | Linked to a Person; never hard-deleted (M1-04). The relationship to ASP.NET Core Identity and where `PersonId` and activation state live are open. |
| RoleAssignment | Account, role and applicable scope. | Support the four roles and appropriate platform/building/unit scope (M1-02). Scope representation and constraints require review; grants do not replace resource authorization. |
| Building | Identifier and name for the slice. | Owns units; the full module also needs address, contact and status (M2-01). |
| Unit | Identifier, building, unit number and type for the slice. | PR #34 proposes uniqueness of number within a building. The full model also needs floor, area and rooms (M2-01); how floor 4 is represented in the first slice is open. |
| Lease | Identifier, unit, lifecycle state, start/end business dates, rent, currency, deposit and notes. | Has one or more tenants by activation; active leases for a unit must not overlap even under concurrent activation (M3-03, M3-04). Date boundaries and initial-slice fields need review. |
| LeaseTenant | Lease and Person references. | Associates tenants with a lease; duplicate membership must be prevented. This relationship contributes to resident access but does not itself grant every action. |

The skeleton proposal uses Aurora Residence and unit 4B, four synthetic
personas/accounts, a second building and a small set of supporting units and
leases. This is **partial** seed data, not the full PX-08 dataset. The seed must
be repeatable and restricted to approved development, test and demo environments.
Domain-seed ownership and Identity account creation are still under discussion.

## Invariants to carry into later design

- **M1-05 / SEC-03:** check both role and relationship in the API; no role or
  foreign key alone proves a user may access a record.
- **M2-02:** derive occupancy and operational state from source records, except
  manager-set Unavailable with a reason; do not make a map color the source of truth.
- **M3-04:** enforce non-overlapping active leases using a database constraint
  or a concurrency-safe transaction, and test competing activations.
- **M4-06 / M4-07:** retain status history and keep internal notes out of
  resident-facing responses at the API boundary.
- **M5-02 / M5-06 / M5-07 / M5-09:** constrain readings per meter and period;
  reconcile allocations exactly using decimal amounts and currency; protect
  issued content; prevent overpayment and duplicate payment application.
- **M6-05:** commit notifications with the triggering change or use a
  transactional outbox.
- **M7-01 / M7-02 / DB-A01:** audit actions append-only, separately from
  point-in-time history for leases, tariffs and statements.
- **PX-04 / PX-05 / PX-06:** distinguish business dates from UTC instants;
  record explicit currency; retain historical records through deactivation or
  archival except for documented deletion and privacy cases.
- **BE-A01:** protect contested updates with a concurrency strategy; an ETag
  based on a version must change whenever its representation changes.

The ADR proposes JSONB for floor geometry and financial snapshots in issued
records as deliberate embedding/denormalization candidates. These are not
accepted choices; validate their design and integrity before implementation.
Money precision, rounding policy, physical keys, indexes, isolation levels,
retention periods and constraints remain to be specified and tested.

## Review questions and next steps

1. Agree the Person-to-Identity account mapping, sign-in identifier, scoped
   role representation and unit authorization with the backend owner.
2. Confirm how floor 4 and unit 4B are represented in the first slice and
   whether Floor belongs in its first migration.
3. Agree the split and ownership of domain seed and Identity-created accounts.
4. Confirm the database/provider versions, required extensions and migration
   process; PostgreSQL 16 is proposed for initial local/CI use, not an accepted
   hosting decision.
5. Agree and test the proposed version-increment mechanism, including updates
   outside EF Core and changes to related data in a versioned representation.
6. Expand the dictionary and diagram for every module, agree field purposes and
   retention, then review the model and DB-C02 evidence with the team.

## AI assistance

GitHub Copilot drafted this model from the linked proposals and working
requirements. It remains subject to human review; no schema, migration, seed,
test or team approval is implied.
