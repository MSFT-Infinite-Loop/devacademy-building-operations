---
name: pr-readiness
description: "Use when: deciding whether a feature branch is ready for a pull request, validating branch/spec/test/evidence compliance, or preparing an exact PR proposal before creation."
argument-hint: "Branch name and linked work item"
user-invocable: true
disable-model-invocation: false
---

# PR Readiness

Audit a completed branch and prepare a compliant PR to `preview`. By default, return the proposal without writing to GitHub.

## Safeguards

- Start read-only.
- A PR is created only after the branch owner explicitly declares the final branch ready.
- Do not merge, force-push, amend, bypass policy, or close broad parent issues.
- Never claim a test, review, scan, accessibility check, or evidence link that was not verified.
- Human approval remains mandatory even when AI review is used.

## Procedure

1. Verify the working tree is clean and the branch is published and synchronized.
2. Confirm it started from current `preview`, remains short-lived, and follows naming conventions.
3. Resolve the linked work item and requirement IDs. Use the most specific issue that exists; do not close a broader issue.
4. For major features, verify that a reviewed specification predates AI-assisted implementation and include its link in the PR.
5. Inspect the complete diff and commits:
   - focused scope;
   - no secrets or real personal data;
   - no unrelated changes;
   - reviewable size or documented exception;
   - Conventional Commits with work-item references.
6. Verify applicable:
   - build/lint/type checks;
   - unit/integration/database/component/E2E tests;
   - authorization/accessibility tests;
   - migration/container/security scans;
   - generated-test defect-detection evidence;
   - documentation, ADR, journal, and effort updates.
7. Separate **ready to open** from **ready to merge**. Report pending PR CI, human review, and post-merge Preview verification as pending, not passed. A PR proposal does not certify the issue's Definition of Done.
8. Draft the exact title/body using `.github/pull_request_template.md` with `Refs #<number>`, not a closing keyword for a PR to `preview`.
9. Present base, head and head SHA, work-item links, reviewers, labels, Project fields, validation evidence, and blockers.
10. If asked to create the PR, require the branch owner's explicit readiness declaration for the reviewed diff and approval of the exact remote writes. Recheck refs and whether a PR already exists before writing. Stop on drift or a missing gate.
11. Verify the resulting PR, link, and any approved reviewer and Project changes. Do not change the issue's state; use Update Work Item.

## Output

Return:

- readiness verdict;
- branch/base/upstream state;
- requirement/work-item/spec traceability;
- validation and evidence table;
- DoD gaps;
- documented size exception if needed;
- exact PR proposal;
- resulting PR/Project links only after approved creation.
