---
name: "Feature Specification"
description: "Use when drafting a requirements-traceable feature specification before implementation."
argument-hint: "Feature name, work item, and requirement IDs"
agent: "ask"
---

Draft one feature specification using the [feature specification template](../../docs/templates/feature-spec-template.md). Return the draft in chat with a proposed path under `docs/specs/`.

Before drafting:

1. Identify the feature, users, work item, and requirement IDs.
2. Read the [capstone specification README](../../docs/capstone-spec/README.md), the relevant topic files, and the [requirement index](../../docs/capstone-spec/requirements.csv).
3. Check `docs/team/decision-register.md`, the Team Charter, and accepted ADRs.
4. Mark missing facts as `TBD` or open questions; do not invent decisions.

The specification must include:

- problem and affected users;
- scope and exclusions;
- Given/When/Then acceptance criteria;
- negative, validation, and object-level authorization cases;
- proposed API contract and errors;
- data changes, migrations, constraints, and indexes;
- security, privacy, accessibility, and operability considerations;
- edge cases and failure modes;
- risk-based test plan;
- dependencies and open questions;
- requirement and work-item traceability;
- AI assistance and verification notes.

Do not edit files, implement the feature, or write to GitHub. Present the draft for human review; saving it is a separate approved action on the work branch.
