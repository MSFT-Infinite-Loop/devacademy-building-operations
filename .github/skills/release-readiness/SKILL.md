---
name: release-readiness
description: "Use when: auditing whether preview is ready for the weekly release PR, checking blocking acceptance items, CI, migrations, scans, hosted environments, smoke tests, documentation, rollback, approvals, and version evidence."
argument-hint: "Week number and proposed version"
user-invocable: true
disable-model-invocation: false
---

# Release Readiness

Perform a read-only release gate before a `preview -> main` PR is opened. Separate readiness for the current weekly release from the final-submission audit.

## Safeguards

- Never create or merge a release PR, tag, release, deployment, or exception through this audit.
- Missing evidence is `Fail` or `Unknown`, never assumed passed.
- Do not reuse stale CI, scan, smoke, migration, or deployment evidence.
- Missing mandatory branch policies or required CI checks block readiness. Manual review or local checks are not a substitute.
- The four-person scope includes OPS Advanced, so hosted Preview and Release, Bicep/IaC evidence, DAST and advanced operations requirements apply.

## Procedure

1. Identify the week, release captain, proposed SemVer version, and scope from the capstone milestones and [project plan](../../../docs/team/plan.md). Check for an existing release PR/tag for that week.
2. Record the current remote `preview` and `main` commit SHAs. Verify the intended diff and actual GIT-06 protection, review, and required-check settings on both branches.
3. List included work items and confirm each Definition of Done.
4. Verify current:
   - CI and required checks applicable to the candidate `preview` revision;
   - builds, lint/analyzers and tests required for the release's scope;
   - migration validation against disposable database;
   - container builds and versioned images;
   - dependency/source/image scans;
   - Critical/High finding status and exceptions;
   - accessibility evidence;
   - Preview deployment and smoke tests;
   - Scenarios A/B when implemented;
   - DAST where required;
   - backup/restore and runbook evidence when due.
5. Review database/data changes, compatibility and rollback.
6. Review CHANGELOG, plan progress, known issues and AI disclosure.
7. Classify BLK-01 through BLK-10 and relevant package rows as due now, due after promotion (such as Release smoke results), or not yet due for this milestone. For example, Week 2 is the walking skeleton, not all M1-M7. Track later checks with their milestone and evidence needed. Never defer a requirement already due. For `v1.0.0`, apply every final gate at its due stage; do not certify submission until all final evidence is verified.
8. Identify eligible reviewers and checks required **after opening the PR**. Do not mark an unrun check or an unsubmitted approval as passed.
9. Produce a gate result:
   - Ready;
   - Not ready;
   - Ready with approved exceptions, only where the requirement permits the exception and the authorized approval is linked.

## Output

Return:

- release gate verdict;
- proposed version/week/captain;
- audited `preview` and `main` SHAs;
- included work items;
- evidence matrix separating due, post-promotion and not-yet-due items;
- blocking and required gaps;
- migration/data summary;
- known issues and rollback readiness;
- exact actions needed before the weekly-release skill may run.
