---
name: test-evidence
description: "Use when: designing a risk-based test plan, generating test cases, reviewing test coverage by level, verifying test runs, or proving AI-generated tests detect defects."
argument-hint: "Plan or verify; work item, specification, and test scope"
user-invocable: true
disable-model-invocation: false
---

# Test Evidence

Plan and verify meaningful tests across every required level without inventing results or chasing an arbitrary coverage percentage.

## Required focus

Prioritize:

- object-level authorization and IDOR;
- state machines;
- exact money and rounding;
- lease/concurrency invariants;
- failure and rollback paths;
- accessibility;
- Scenarios A and B.

## Safeguards

- Default to a read-only plan. Draft proposed cases in chat; do not edit files or run commands with side effects in this mode.
- Never claim a test passed unless its command/result is known.
- Do not silently skip, disable, quarantine, or weaken failing/flaky tests.
- AI-generated tests require defect-detection evidence: deliberately break behaviour or use an equivalent mutation and confirm the test fails for the intended reason.
- Do not substitute mocks for a required real database or integrated path.
- No mandatory coverage percentage exists.

## Procedure

1. Read the work item, feature specification, requirements, permissions matrix, data changes, and accepted ADRs.
2. Build a risk-to-test matrix.
3. Assign tests to required levels:
   - unit;
   - API integration with real database;
   - database/migration;
   - UI component;
   - end-to-end;
   - authorization/IDOR;
   - accessibility;
   - post-deployment smoke.
4. Include positive, negative, boundary, concurrency, retry/idempotency, and failure-recovery cases.
5. Draft tests following repository conventions. Report planned coverage, CI placement and gaps; stop here if the user requested a plan.
6. For requested verification, identify existing commands and their effects. Present exactly what will run or change, including any test files, temporary changes or isolation, and get approval before making edits or running commands with side effects.
7. Run the smallest relevant tests and record exact results. For generated tests, use synthetic data in an approved disposable local worktree or equivalent isolation. Record a passing baseline, the intended failure with the temporary change, and a passing run after restoring only that change. Never apply temporary changes to shared branches or environments.
8. Check CI inclusion, unexplained skips and flaky-test handling. Report skipped, unrun or inconclusive tests honestly and do not leave temporary changes in the delivered diff.

## Output

Return:

- risk-to-test matrix;
- tests by required level;
- exact cases and expected outcomes;
- commands and actual results;
- defect-detection evidence;
- missing/blocked tests;
- CI integration requirements;
- files changed after approved implementation.
