# ADR-00N: Database Engine, Data Model and Persistence Conventions

- **Status:** Proposed
- **Date:** 2026-11-26
- **Author(s):** George Neagoe
- **Requirement IDs:** DB-C01, DB-C02, DB-C03, DB-C04, DB-C05, DB-C06, DB-C07, DB-C08, DB-C09, DB-A01, DB-A02, DB-A03, DB-A04, DB-A05, DB-A06, M3-04, M5-02, M5-06, M5-07, M5-09, ARC-07
- **Supersedes:** None
- **Superseded by:** None

## Context

The DevAcademy 2026-2027 Capstone Requirements require a data model covering Identity and Access (M1), Buildings (M2), Occupancy and Leases (M3), Maintenance (M4), Utilities and Billing (M5), Communication (M6), and Audit (M7).

The domain has strongly related records, concurrent updates, date-effective leases and tariffs, and financial calculations that must reconcile exactly. Important rules include no overlapping active leases for a unit, one meter reading per period, immutable issued financial content, and idempotent payments that cannot exceed the outstanding balance.

The four-person team must deliver all Core and Advanced packages. This makes historical data, reporting and retention relevant to the model. Hosting Preview and Release is also required, but the choice of hosting service belongs in the separate Hosting ADR. The [Team Charter](../team/charter.md) records frontend and Azure/telemetry experience but no database-engine, SQL or EF Core experience; do not infer database skills from those entries. Team members must confirm relevant experience before it is used as a decision driver.

This ADR records the selected database engine and the persistence questions that depend on that choice. The logical M1-M7 model, relationship diagram and initial data dictionary are maintained separately in [data model v0](../architecture/data-model-v0.md), which remains a draft rather than an accepted schema.

PostgreSQL 16 is selected as the database engine for local and CI development. EF Core and Npgsql 10.x are the confirmed backend persistence stack and code-first migrations are the shared migration approach. Hosting, the local container runtime and API authorization policy remain separate decisions. This ADR does not approve the logical or physical schema, and implementation details still require reviewed migrations and tests.

## Decision drivers

- Enforce integrity under concurrent requests, not only through UI validation.
- Support joins, exact decimal calculations, effective-date queries and audit history.
- Meet the Core and Advanced database requirements using allowed technologies.
- Keep the engine choice independent of hosting and local execution tools.
- Version and review the data model and database changes in GitHub.
- Minimize personal data collection and preserve financial and audit integrity.
- Use stable API identifiers and explicit business-date and UTC timestamp semantics.
- Detect lost updates and support conditional API updates with consistent ETags.
- Make development/demo seeding repeatable, synthetic-only and environment-restricted.
- Establish accountable ownership and independent human review for database changes.

## Options considered

### Option 1 - PostgreSQL with a relational model (proposed)

- Advantages: Foreign keys, joins, exact numeric arithmetic and transactions fit this domain. Range types and exclusion constraints support the no-overlapping-active-leases rule directly. JSONB can accommodate floor geometry without turning the operational model into a document database.
- Disadvantages: The required temporal history needs explicit history tables and triggers rather than SQL Server-style system-versioned tables. The team must be comfortable maintaining PostgreSQL-specific SQL.
- Risks: Incorrect range boundaries or concurrency handling could weaken business invariants. Extension availability and engine/provider compatibility must be coordinated with the hosting and backend decisions.

### Option 2 - SQL Server with a relational model

- Advantages: Strong relational integrity, exact numeric types, .NET integration and built-in system-versioned temporal tables that directly address DB-A01.
- Disadvantages: Lease-overlap protection requires a concurrency-safe design rather than PostgreSQL-style exclusion constraints. The team would use SQL Server-specific SQL and operational tooling instead.
- Risks: Unsafe transaction design could allow overlapping leases or payment races. Service/edition suitability and costs require separate hosting evaluation; Azure SQL is a hosting/service option, not the reason to choose the relational model.

### Option 3 - A document database, such as MongoDB Community Server, DocumentDB or Azure Cosmos DB

- Advantages: Flexible documents and aggregate-oriented access patterns; permitted options under the PDF's technology rules.
- Disadvantages: Cross-entity relationships, exact billing and occupancy invariants need more explicit modeling without conventional relational foreign keys and joins.
- Risks: Transaction boundaries, partitioning and consistency differ by engine and deployment. They cannot be treated as interchangeable; the extra complexity needs a clear domain benefit that this proposal has not identified.

### Migration approach considered

Petar and the database owner confirmed EF Core with Npgsql 10.x and code-first migrations in the backend persistence project. The API applies migrations through one-shot migration/seeding commands and does not migrate itself on startup. The database owner reviews each migration and its generated SQL. The short-term process is documented in the API README; a separate data-access/migrations ADR may record later detail.

Hand-written SQL with a standalone migration tool is an alternative if the selected backend makes it more appropriate. It gives explicit DDL control but requires the application model and deployed schema to be kept consistent manually. Select one shared migration authority; do not let competing tools independently evolve the same tables.

## Decision

**Select PostgreSQL 16 as the database engine.** George Neagoe, Petar Ivanov and Carlos Natera explicitly supported this engine choice in PR #29; Carlos also verified PostgreSQL 16 with a local walking-skeleton sign-in, `/me` and sign-out smoke test. The relational M1-M7 model and its persistence conventions remain Proposed and are not approved by the engine decision.

PostgreSQL fits the relational domain and provides a direct mechanism for enforcing lease overlap. SQL Server remains a valid alternative, particularly if team experience or the cost of implementing temporal history favors it. PostgreSQL is not proposed because of Azure or Podman: neither is the database engine choice.

PostgreSQL 16 is the local and CI baseline. This does not select the Preview or Release service, freeze the hosting version, or establish that a required extension is available on an unselected host.

### Related decisions and boundaries

| Topic | Boundary and coordination |
| --- | --- |
| Preview and Release hosting | Didier can evaluate Azure Database for PostgreSQL Flexible Server and other permitted hosting options in the [Hosting ADR](ADR-00N-hosting-and-deployment.md), including cost, availability, network access, backups and supported extensions. This ADR does not select Azure hosting. |
| Local development setup | Reference the separate **local setup decision** for how developers run PostgreSQL. Podman would run a PostgreSQL container on a laptop; it is a container tool, not the database engine or a shared always-on host. This ADR does not approve the runtime or container configuration. |
| Backend data access and table changes | Use EF Core with Npgsql 10.x and code-first migrations in the backend persistence project. Apply them through a one-shot `migrate` command; the API does not migrate on startup. The database owner reviews each migration and its generated SQL. |
| Authorization | The [Authentication and Authorization ADR](ADR-Authentication-and-Authorization.md) covers how the API combines roles, scope and resident-unit relationships. The logical data model records those relationships, not the access policy. |

The Hosting ADR and local/backend decisions must coordinate a compatible PostgreSQL major version, required extensions and provider versions. [D-08](../team/decision-register.md) records PostgreSQL 16 as the engine decision while the logical/physical model and hosted database remain separate.

### What GitHub stores

GitHub is the source of truth for the database **definition and change history**, not a continuously running database server.

Commit the ADR, ERD, data dictionary, migrations and synthetic seed generator. Configuration and infrastructure definitions established by the related decisions also belong in version control. Never commit credentials, connection strings containing passwords, database volumes, real resident data, or sensitive database dumps.

GitHub is not the always-on Preview or Release database host. Secret management and runtime deployment belong to the relevant hosting and setup decisions; commit only secret-free configuration examples.

Versioned migrations keep schema changes reviewable and repeatable. The exact commands, ordering and deployment mechanics belong in the backend data-access/migrations ADR. Sharing migration files does not synchronize records between developers' databases. Use reproducible synthetic seed data rather than copying real resident data.

### Logical model boundary

The [data model v0](../architecture/data-model-v0.md) is the source for the current M1-M7 entity inventory, cross-module ERD, walking-skeleton dictionary and proposed domain invariants. It is an inception-level draft, not a complete physical schema, accepted model or evidence that DB-C02 is complete. Keep field-level purposes, access and retention in that dictionary; keep this ADR focused on engine alternatives, decision consequences and persistence questions that depend on the engine. The model proposes relational normalization where appropriate and documents limited denormalization for floor geometry and issued financial snapshots. Those choices remain unaccepted.

### Identity and supporting persistence records

The working model requires each Account to reference one Person through a required, unique `PersonId`; a Person may exist without an Account (M1-03). The backend proposal maps `UserAccount` to the ASP.NET Core Identity user row with `PersonId` and an `IsActive` flag for deactivation (M1-04). The mapping and placement of account state remain to be confirmed in the authentication and backend designs.

The walking-skeleton migration proposal remains the smaller set in [PR #34](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/34). Later persistence work must trace supporting records to the accepted backend and jobs designs before adding them. Candidates include transactional outbox and consumer-deduplication records, a payment idempotency store keyed by user/endpoint/key with request hash, stored response and expiry, job lease/run history, and unique deduplication keys for notifications that must not be sent twice. These are not approved first-migration tables.

`FOR UPDATE SKIP LOCKED` is a PostgreSQL candidate for concurrent outbox/job claiming, not an exactly-once guarantee. A design using it must also define transaction boundaries, lease expiry/recovery, ordering where required and idempotent processing; coordinate the final choice with the backend and [jobs/outbox ADR](ADR-Jobs-Outbox-and-Real-Time-Push.md), whose idempotency-store proposal remains open.

### Requirement coverage and evidence boundary

The team has four members, so DB Core and DB Advanced are both required. Every item below remains in scope; this ADR records proposals and follow-up evidence, not completed implementation or acceptance.

| Requirement | Proposal or required follow-up | Evidence status |
| --- | --- | --- |
| DB-C01 | Compare relational and document options, consistency/query needs, team skills, engine and hosting. | PostgreSQL 16 is recorded as the engine decision in D-08. Team database skills and hosting remain to be confirmed separately. |
| DB-C02 | Maintain the M1-M7 ERD and data dictionary in [data model v0](../architecture/data-model-v0.md), with justified normalization and denormalization. | Draft only; not a complete physical schema or DB-C02 evidence. |
| DB-C03 | Enforce row and cross-row invariants, especially concurrent M3-04 lease overlap, in the database or a concurrency-safe transaction. | Mechanisms are proposals; migration scripts and competing-transaction tests remain required. |
| DB-C04 | Versioned migrations, disposable-database CI validation, naming/review rules and reproducible synthetic PX-08 seed data. | EF Core/Npgsql 10.x and the migration/seed ownership split are confirmed; generated SQL review, migration-drift CI and full seed evidence remain outstanding. |
| DB-C05 | Index the ten highest-value query patterns and justify them; include before/after plans for at least two. | Dedicated indexing note and measured plans remain follow-up work. |
| DB-C06 | Deliver and automatically test at least two SQL functions/procedures, one view and one trigger. | History triggers and reporting views are candidates, not completed objects or tests. |
| DB-C07 | Identify atomic operations, choose and justify isolation levels, then test the implementation. | Transaction/locking concerns are identified; the isolation-level design note and tests remain open. |
| DB-C08 | Define backups and complete a fresh-environment restore drill with counts/checksums and an application smoke test. | Hosting and operations runbook/drill evidence remain outstanding. |
| DB-C09 | Use a least-privilege application login, secret-store credentials and TLS where supported; prefer a separate migration identity. | Required design boundary only; grants, secret configuration and TLS evidence remain outstanding. |
| DB-A01 | Maintain lease, tariff and statement history with deterministic as-of queries. | Trigger/history approach is proposed; scripts and tests remain outstanding. |
| DB-A02 | Build a reporting layer refreshed by a job and window-function trends. | Materialized views or summary tables are candidates; refresh job and trend evidence remain outstanding. |
| DB-A03 | Run the required million-reading/100,000-work-order performance lab, including plans, tuning and offset-vs-keyset comparison. | Required measured report remains future implementation evidence. |
| DB-A04 | Reproduce and correct a race and investigate a deadlock, with report and tests. | Required demonstration remains future implementation evidence. |
| DB-A05 | Demonstrate a zero-downtime expand-and-contract change with rollback or forward-fix through the pipeline. | Required migration and pipeline evidence remains future implementation evidence. |
| DB-A06 | Anonymize former residents while preserving financial/audit integrity and run retention cleanup. | Privacy approach is proposed; retention periods, job, scripts and tests remain outstanding. |

### Integrity and concurrency

- Use foreign keys, `NOT NULL`, unique constraints and checks for row-local invariants. Index referencing keys according to actual access patterns; PostgreSQL does not automatically create every useful foreign-key index.
- Enforce M3-04 with a PostgreSQL exclusion constraint on Unit and lease date range, conditional on Active status. Evaluate the `btree_gist` extension for UUID equality in the GiST constraint and verify availability in every environment. The constraint must run when a lease is activated or its dates change, and concurrent conflicting activations must not both succeed.
- Confirm whether the lease end date is inclusive before defining the range. If inclusive, convert it consistently to an exclusive upper bound for half-open range comparisons. Define termination-date handling consistently.
- Require a unique `(meter_id, billing_period)` for readings. Serialize or otherwise concurrency-protect validations involving previous readings and corrections; a uniqueness constraint alone does not establish monotonic readings.
- Enforce exclusive Unit/CommonArea WorkOrder targets and exclusive Unit/Building Meter targets. Validate that all referenced locations and building-scoped records agree; independent foreign keys alone do not prove this.
- Give BillingRun a unique building/period identity and Statement a unique run/unit identity. Preview regeneration must replace draft results transactionally without touching issued financial content. Pin the applicable tariffs and allocation inputs used for issuance.
- Store issued line descriptions, quantities, applied rates and amounts as historical financial snapshots. Issued financial content is immutable; payment/overdue/cancellation state may follow M5-08 without rewriting issued charges. Corrections use reasoned adjustments or credit notes.
- Apply each Payment in a transaction that locks the target Statement before reading the outstanding balance. Require a unique, documented idempotency key/reference scope, reject overpayments, and return a consistent result for retries. Concurrent payments must not both consume the same outstanding balance.
- Validate work-order transitions and actor eligibility transactionally; update current state and append history atomically. Use an explicit concurrency version on contested mutable records where appropriate.
- Use constraints and transactional coordination for multi-row invariants. Detailed isolation levels, lock strategies and retry behavior belong in implementation design rather than being fixed by the engine selection alone.

### API concurrency and ETags

- Add an explicit non-null `long Version` concurrency token to API-mutable entities that require lost-update protection; use PostgreSQL `bigint` for the persisted value.
- Compare the expected version and increment it atomically in the same successful update. Use a generic PostgreSQL `BEFORE UPDATE` trigger that sets the explicit `bigint` version to its previous value plus one; attach it per API-mutable table in a reviewed migration and configure EF Core to treat the database-generated value as its concurrency token. This is the confirmed approach, but the implementation and competing-update test remain outstanding.
- Derive a strong ETag from the persisted version, for example `"17"`, only where that version changes whenever the selected API representation changes. An aggregate or representation containing related data needs a version strategy covering those changes.
- Require `If-Match` for conditional updates selected by the [API Style ADR](ADR-API-Style.md). A stale precondition returns HTTP `412 Precondition Failed`; a missing precondition returns `428 Precondition Required`.
- Preserve the [API Style ADR](ADR-API-Style.md) idempotency contract for payments: same key and same request replays the prior result; same key with a different request returns `422`; a concurrent duplicate still being processed returns `409`. Persist the key's scope and a request hash with enough result data to replay safely. The proposed [jobs/outbox ADR](ADR-Jobs-Outbox-and-Real-Time-Push.md) defines the store's shape; the physical schema and expiry period remain backend implementation work.
- Define aggregate-specific concurrency boundaries. Append-only or immutable entities, and entities protected by a documented transaction-level strategy, do not automatically require version columns.
- Version checks complement database constraints and transaction locks; they do not replace the multi-row protection needed for leases, payments and other domain invariants.

### Schema and migration ownership

- Keep the EF Core model, Npgsql configuration and migrations in the backend persistence project under source control.
- Generate migrations from reviewed model changes. Review both generated migration code and resulting PostgreSQL SQL before merge; code-first does not remove the need for SQL, index and performance design.
- Do not use ad hoc production schema edits. Apply migrations through one controlled, one-shot `migrate` command in the development, test and deployment processes; the API must never apply migrations during startup. Add CI model/migration drift validation.
- Backend and database package owners share responsibility for model and migration correctness. Confirm named owners in the Team Charter; another human must review database changes before merge.
- AI-assisted review may supplement, but never replace, independent human approval.

### Synthetic development and demo seeding

- Define one idempotent seed path for the four required role accounts and the complete reproducible PX-08 domain dataset. Verify the role definitions and dataset against the official requirements before implementation; a four-account or walking-skeleton seed alone is not the full requirement.
- Use synthetic data only. Never seed real personal data, production credentials, access tokens or secrets.
- Use one `migrate --seed` entry point with two idempotent seeders in a fixed order. The database seeder creates the four required Person rows and the approved domain fixtures, including Buildings, Units, Leases and LeaseTenants. The backend Identity seeder then creates the Accounts and RoleAssignments for fixed Person IDs so password hashing and Identity fields remain in the Identity path. No duplicate Person or Account creation is permitted, and later PX-08 domain fixtures reference the same stable IDs.
- The operations owner restricts seeding to development, automated test and explicitly enabled demo environments. Demo credentials must be development-only, documented as such, and absent or disabled in production.
- An independent human reviewer verifies authorization boundaries, environment controls and absence of sensitive or production data. Named owners and reviewers remain TBD; no team assignment is implied here.
- Review seed changes through the same pull-request process as schema and code changes, and include them in the PR database checklist.

### Deliberate exceptions to normalization

1. **Floor geometry:** permit a versioned JSONB payload in FloorLayout for coordinates and shapes. Keep identity, occupancy, maintenance and billing data relational. Validate payload shape and referenced Unit/CommonArea IDs, including floor membership; JSONB is not a substitute for foreign keys. Live status is not duplicated into geometry.
2. **Financial snapshots:** duplicate applied tariff/rate and allocation facts into issued financial records intentionally, so later tariff changes do not change past statements. Use deterministic rounding and leftover-cent allocation consistent with M5-07, including a documented tie-breaker.
3. **Reporting summaries:** use materialized views or job-refreshed summary tables for DB-A02. Document refresh cadence and staleness; these are derived data, not the authoritative source for payment acceptance or other integrity decisions.
4. **Generic audit references:** AuditRecord's entity type/ID references multiple possible tables and therefore cannot be one conventional foreign key. Validate targets when writing audit records and retain useful historical references under the approved retention policy. Do not copy unnecessary personal data into audit payloads.

### History, privacy and security

Maintain Lease, Tariff and Statement history with database triggers, validity intervals and deterministic as-of queries. Separate business-effective dates from the time a database version was recorded. Define trigger capture, interval boundaries and behavior under repeated updates in one transaction during implementation.

Use a least-privilege application identity that is not an owner or administrator and a separate migration identity. Coordinate connectivity, TLS and credentials with the Hosting ADR and shared migration process. Keep personal data out of ordinary logs. Database keys establish relationships; the Authorization ADR specifies how the backend enforces access to them.

Define an anonymization procedure for former residents that preserves financial and audit integrity, including PII-bearing history and attachment metadata. Agree retention periods before implementing deletion jobs. Keep only the personal fields justified by the requirements. Development and CI use synthetic data only.

## Consequences

- Positive: A relational model makes the domain's relationships explicit; PostgreSQL supports exact numeric calculations, transactional workflows and direct lease-overlap constraints. Hosting and local execution remain separate choices. The clarified resident-unit links support a consistent discussion with the Authentication and Authorization ADR.
- Negative: The team must maintain PostgreSQL-specific SQL and explicit temporal history. Extension and provider compatibility depend on the selected host and version. The linked model remains a draft and still needs a complete data dictionary. A shared migration process must be coordinated with the backend rather than assumed from the engine choice. Development/demo seed behavior must remain strictly separated from production.
- Follow-up actions:
  - Record the PostgreSQL engine decision and confirm authors, package owners and independent reviewers.
  - Coordinate hosting and local setup separately; record the EF Core/Npgsql migration process in implementation ADR/detail and wire the one-shot commands into CI.
  - Confirm the official requirements, four demo roles, technology/licence policy, PostgreSQL and provider versions, required extensions and UUIDv7 support.
  - Complete the physical model, date boundaries, numeric precision, indexes, representation-level version strategy and retention rules.
  - Track the implementation checks below in the walking skeleton and delivery work. They are not completed evidence or prerequisites for accepting this proposal.

## Evidence and verification

The engine/model draft cites the supplied DevAcademy Capstone Requirements v1.4 Markdown and the clearer page 24 conceptual diagram. The source references below are carried forward from that draft; the primary requirements document was not independently rechecked during this consolidation. The requirements remain authoritative and do not establish measured engine performance or operational suitability for a chosen host.

| Source | Relevance |
| --- | --- |
| Page 7 and page 40, section 7.4 | PostgreSQL is a permitted engine; technology and licensing constraints apply. |
| Page 18, M3-02-M3-05 | Ownership, leases and household records establish occupancy; active leases must not overlap. |
| Pages 20-21, M5 | Exact billing, unique readings, immutable issued financial content and idempotent payments drive consistency needs. |
| Pages 24-25 | Conceptual entities and relationships across M1-M7; explicitly a starting point, not a schema. |
| Pages 26-27, section 5.2 | A four-person team delivers Core and Advanced packages; hosting is coordinated separately. |
| Pages 33-35, section 6.3 | Engine comparison, model normalization, integrity and the Advanced history/reporting requirements. |

### Technical references

These references support design investigation; they do not prove compatibility with an unselected hosting service or replace implementation tests.

| Source | Relevance |
| --- | --- |
| [PostgreSQL 16 range types](https://www.postgresql.org/docs/16/rangetypes.html), [exclusion constraints](https://www.postgresql.org/docs/16/ddl-constraints.html#DDL-CONSTRAINTS-EXCLUSION), and [`btree_gist`](https://www.postgresql.org/docs/16/btree-gist.html) | Candidate database enforcement for overlapping lease ranges. |
| [PostgreSQL 16 locking clauses](https://www.postgresql.org/docs/16/sql-select.html#SQL-FOR-UPDATE-SHARE) | `SKIP LOCKED` is a candidate for worker claiming; it does not provide exactly-once processing. |
| [PostgreSQL 16 triggers](https://www.postgresql.org/docs/16/trigger-definition.html) and [JSON types](https://www.postgresql.org/docs/16/datatype-json.html) | Candidate history/version triggers and floor-geometry representation. |
| [PostgreSQL 16 date/time types](https://www.postgresql.org/docs/16/datatype-datetime.html) and [Npgsql date/time mappings](https://www.npgsql.org/doc/types/datetime.html) | Distinguish business dates from instants and verify the provider's UTC mapping. |
| [EF Core concurrency handling](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) and [Npgsql EF Core provider](https://www.npgsql.org/efcore/) | Backend proposal references; supported versions and behavior must be checked against the selected .NET/provider versions. |
| [Azure Database for PostgreSQL Flexible Server extensions](https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/concepts-extensions) | Extension support is service/version dependent. Although `btree_gist` is listed for Flexible Server, no host is selected; verify the exact target and PostgreSQL version before relying on it. |

### Decision review

Before acceptance, the team must verify the requirements mapping, technology/licence policy, team skills, engine rationale, proposed backend integration and compatibility assumptions, then resolve or explicitly defer the remaining ownership and design questions. No experiment, benchmark, prototype or deployment measurement is claimed as supporting evidence.

### Implementation verification

After selecting the stack and building the walking skeleton, add focused checks for:

- migration generation, reviewed SQL, application and rollback/recovery on local PostgreSQL;
- required extensions, constraints and concurrent lease activation;
- UUID generation and UTC timestamp round-trips, distinct from business-date behavior;
- lost-update protection, version increments and stale `If-Match` responses, including changes to related data represented by an ETag;
- exact billing and allocation, issued-content immutability, idempotency-key replay/hash behavior and concurrent payments;
- temporal history capture, interval boundaries and deterministic as-of queries;
- repeated full PX-08 seed execution without duplicates, plus environment controls preventing production seeding and confirming the team-agreed Identity/domain-seed split.

These checks are implementation work, not reported results or an ADR acceptance condition. Exact test commands remain TBD until the implementation exists.

## AI assistance

GitHub Copilot drafted the options comparison and relational modeling proposal, then revised the document using the supplied template and review feedback. This consolidation moves the logical entity inventory and relationship diagram to the linked data-model draft, distinguishes proposed backend integration from an approved stack, maps all required DB Core and Advanced items to follow-up evidence, and separates proposals from completed implementation tests.

The supplied human feedback informed this revision; a completed independent technical verification of the full ADR has not been recorded. Team review of the requirements mapping and proposed decision remains pending. No approval or completed implementation verification is implied.
