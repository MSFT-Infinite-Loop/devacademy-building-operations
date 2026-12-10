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
    USER_ACCOUNT ||--o{ USER_SESSION : has
    USER_ACCOUNT ||--o{ ROLE_ASSIGNMENT : receives
    BUILDING ||--o{ FLOOR : contains
    FLOOR ||--o{ UNIT : contains
    FLOOR ||--o{ COMMON_AREA : contains
    FLOOR ||--|| FLOOR_LAYOUT : has
    PERSON ||--o{ OWNERSHIP : holds
    UNIT ||--o{ OWNERSHIP : "has dated"
    UNIT ||--o{ LEASE : "has dated"
    LEASE o|--o{ LEASE : "renewed from"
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
    WORK_ORDER ||--o{ TECHNICIAN_ASSIGNMENT : history
    PERSON ||--o{ TECHNICIAN_ASSIGNMENT : technician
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
    ANNOUNCEMENT ||--o{ ANNOUNCEMENT_TARGET : targets
    USER_ACCOUNT o|--o{ AUDIT_RECORD : "may act"
```

| Module | Other concepts and boundaries not fully shown above |
| --- | --- |
| M1 Identity | A role assignment has an appropriate building, unit or platform scope. An assignment alone does not establish residence or authorize access. |
| M2 Buildings | FloorLayout holds geometry, not manually maintained occupancy or live work-order status. |
| M3 Occupancy | Ownership, lease tenants and household membership contribute to occupancy history. LeaseHistory records point-in-time lease versions. |
| M4 Maintenance | SlaPolicy determines targets; a work order can have an eligible assigned technician, status history and separate public and internal comments. TechnicianAssignment retains reassignment history. |
| M5 Billing | TariffHistory and StatementHistory retain point-in-time versions. Adjustments or credit notes correct issued statement content. |
| M6 Communication | AnnouncementTarget represents targeting by building, floor or role; the concrete association and audience-combination rules remain open. Notifications are per account. |
| M7 Audit | AuditRecord records actions and outcomes, with a user or system actor, and references the affected entity by type and ID. It is distinct from M3/M5 record versions; the grouping states logical ownership, not physical placement. |

## Walking-skeleton dictionary

This covers only the proposed first slice in PR #34. Physical types, nullability,
column names, Identity mapping and deployment details remain to be agreed.
An identifier below means a proposed stable key, not a selected generation
algorithm. Credentials must be managed by the selected identity mechanism,
not stored as plaintext.

| Concept | Proposed information and purpose | Access | Retention | Relationships and rules |
| --- | --- | --- | --- | --- |
| Person | Identifier and proposed display name for "My access" (M3-01, SEC-13). No additional contact field is proposed for this slice. | Residents can view their own personal data; other access follows the permission matrix. | Period is TBD. Document anonymization of personal fields while preserving required financial and audit integrity. | May exist without an account; can be a tenant and have multiple roles (M1-03). |
| UserAccount / Account | Identifier, sign-in identity, active/deactivated state and provider-managed authentication data. Email is only proposed if chosen as the sign-in identifier; its field placement remains open. | The person can view their own data; authentication secrets are accessible only to the identity service. Authorized administrators may manage account state but cannot read credentials. | Never hard-delete an account (M1-04). Retention and anonymization of personal sign-in identifiers remain to be defined. | Every Account has one required, unique `PersonId`; a Person may have no Account (M1-03). This matches #34's current required-reference proposal. Identity mapping and activation-state placement still need team confirmation. |
| UserSession | Proposed session identifier, account reference, creation and expiry instants, and optional revocation instant. No IP address or device data is proposed. | Restricted to the authentication/session service; not exposed as a user-facing record. | Expire or revoke according to the agreed session policy; cleanup timing is TBD. | PR #34 proposes a server-side session record so sign-out revokes one session without ending other sessions for the same account. The database and backend owners still need to agree the mechanism and table. |
| RoleAssignment | Account, role and applicable scope. | Restricted to authorized administrators and authorization services. | Retain changes as required for audit; exact period is TBD. | Support the four roles and appropriate platform/building/unit scope (M1-02). Scope representation and constraints require review; grants do not replace resource authorization. |
| Building | Identifier and name for the slice. | Not personal data in this slice. | Per business-record retention policy. | Owns units; the full module also needs address, contact and status (M2-01). |
| Unit | Identifier, building, unit number and type for the slice. | Access follows role and current relationship to the unit. | Per business-record retention policy. | PR #34 proposes uniqueness of number within a building. The full model also needs floor, area and rooms (M2-01); how floor 4 is represented in the first slice is open. |
| Lease | Identifier, unit, lifecycle state, start/end business dates, rent, currency, deposit and notes. | Managers manage leases in assigned buildings; residents read only leases where they are a party; technicians have no access (M3-07). | Retain history under PX-06; apply the documented anonymization approach without breaking financial or audit integrity. | States are Draft, Active, Ended, Cancelled and Terminated (M3-03). Only Active or Terminated leases can grant access, and only while in effect. Business-date intervals are proposed as half-open: `startDate <= d < endDate`; the termination effective date is the exclusive end. M3-03 lists both a start and end date; whether a missing end date is permitted and whether open-ended leases are in scope for the walking skeleton remain unresolved and require team confirmation. A renewal creates a new Draft linked to its predecessor, distinct from LeaseHistory versions. Active leases for a unit must not overlap, including under concurrent activation (M3-04). |
| LeaseTenant | Lease and Person references. | A tenant can read their own lease; managers manage leases in assigned buildings (M3-07). | Retain occupancy history under PX-06; apply the documented anonymization approach when required. | Associates tenants with a lease; duplicate membership must be prevented. This relationship contributes to resident access but does not itself grant every action. |

The skeleton proposal uses Aurora Residence and unit 4B, four synthetic
personas/accounts, a second building and a small set of supporting units and
leases. This is **partial** seed data, not the full PX-08 dataset. The seed must
be repeatable and restricted to approved development, test and demo environments.
Domain-seed ownership and Identity account creation are still under discussion.
The proposed split is for the database owner to prepare domain data and the
backend to create accounts through Identity; neither ownership nor the split is
an accepted decision.

The proposed session check must reject a revoked session on the next protected
request, including on another API replica, while preserving other sessions.
An in-process cache could return stale state after sign-out; invalidation or
revalidation across replicas, or another mechanism satisfying that behavior,
needs agreement and a cross-replica test.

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
- **SEC-13 / DB-A06:** inventory personal fields with purpose, access and
  retention. Anonymization must cover the Person display name and any Account
  personal sign-in identifier (including email if selected), while preserving
  the financial and audit references required by M7 and PX-06.

The ADR proposes JSONB for floor geometry and financial snapshots in issued
records as deliberate embedding/denormalization candidates. These are not
accepted choices; validate their design and integrity before implementation.
Money precision, rounding policy, physical keys, indexes, isolation levels,
retention periods and constraints remain to be specified and tested.

## Review questions and next steps

1. Confirm the Identity mapping, sign-in identifier and activation-state
   placement with the backend owner. The draft requires each Account to have
   one Person; a Person may exist without an Account, as M1-03 requires.
2. Confirm how floor 4 and unit 4B are represented in the first slice and
   whether Floor belongs in its first migration.
3. Agree the split and ownership of domain seed and Identity-created accounts.
4. Confirm the database/provider versions, required extensions and migration
   process; PostgreSQL 16 is proposed for initial local/CI use, not an accepted
   hosting decision. If using the M3-04 PostgreSQL exclusion-constraint
   proposal, verify that `btree_gist` is available and permitted on the
   selected hosting target; a concurrency-safe transaction remains an
   alternative to confirm.
5. Agree and test the proposed version-increment mechanism, including updates
   outside EF Core and changes to related data in a versioned representation.
6. Agree field-level access and retention periods, the anonymization procedure,
   and the open-ended-lease scope; then review the model and DB-C02 evidence
   with the team.
7. Agree the session-record design and immediate cross-replica revocation
   strategy with the backend owner, including how it will be tested.

## AI assistance

GitHub Copilot drafted this model from the linked proposals and working
requirements. It remains subject to human review; no schema, migration, seed,
test or team approval is implied.
