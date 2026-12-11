---
name: acceptance-evidence-audit
description: "Use when: auditing requirement coverage, blocking items, Core/Advanced packages, deliverables, releases, hours, reviews, journals, specifications, ADRs, tests, security evidence, or final submission readiness."
argument-hint: "Audit scope: periodic, package, release, participant, or final"
user-invocable: true
disable-model-invocation: false
---

# Acceptance Evidence Audit

Build a traceable evidence matrix without auto-certifying missing or stale evidence.

## Scope

Use `docs/capstone-spec/requirements.csv` as the requirement index and topic files for full context.

The four-person team must cover:

- M1-M7;
- FE, BE, DB and OPS Core;
- FE, BE, DB and OPS Advanced;
- BLK-01 through BLK-10;
- all individual evidence obligations.

## Safeguards

- Start read-only.
- Classify evidence as `Verified`, `Partial`, `Missing`, `Unknown`, or `Not applicable with justification`.
- A document's existence does not prove its content or execution.
- Do not count unmerged implementation as delivered. Count independently evidenced eligible work, such as a submitted review on an unmerged PR, for individual effort. Never count inferred hours, unsubmitted reviews, unsent communications, or tests that were not run.
- Never close issues or certify release/final readiness automatically.

## Procedure

1. Select audit scope and evidence cutoff commit/release.
2. Load relevant requirement rows and acceptance guidance.
3. Inspect linked issues, specs, ADRs, code, tests, CI, scans, deployments, releases and documents.
4. Build requirement -> owner -> implementation -> tests -> evidence -> status traceability.
5. Audit each participant:
   - owned package(s);
   - total and qualifying evidenced hours from attributable entries, not the board total. Use the `Ledger calculation` in `.github/skills/log-effort/references/effort-policy.md` once Log Effort is available. If the policy or evidence is unavailable, mark the hours as `Unknown`. Report learning separately and cap qualifying learning at 25% of each participant's total logged hours (PRC-07), not per issue. Exclude unconfirmed or ineligible entries from qualifying hours; verify ≥40 qualifying hours at submission;
   - weekly merges and cross-track reviews;
   - ≥2 authored specs, with evidence of timing and PR links for major AI-assisted features;
   - ≥1 authored ADR;
   - ≥10 journal entries, weekly cadence and ≥3 failure analyses.
6. Audit release history, tags, images, Preview/Release smoke and Scenarios A/B.
7. For AI-01, verify use of the Microsoft-licensed Copilot and approval of any other AI tools. For AI-07 and BLK-10, verify the PR disclosures, individual journals, and the final team AI usage statement, including what worked, what did not, and how the team verified AI output.
8. Rank blocking gaps first, then other mandatory gaps (including applicable Advanced requirements), then SHOULD and optional gaps.
9. Identify stale or contradictory evidence and orphaned requirements.
10. Present corrective actions with owners only when confirmed.

## Output

Return:

- audit scope and cutoff;
- requirement evidence matrix;
- BLK-01..10 summary;
- package completion summary;
- per-participant evidence summary;
- release/deliverable summary;
- blocking, mandatory and recommended gaps;
- unknowns requiring human verification;
- prioritized remediation plan.
