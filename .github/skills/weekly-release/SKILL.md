---
name: weekly-release
description: "Use when: preparing, opening, reviewing, merging, tagging, publishing, or verifying the weekly preview-to-main release after release-readiness passes."
argument-hint: "Week number, approved version, and release captain"
user-invocable: true
disable-model-invocation: true
---

# Weekly Release

Execute the approved weekly release workflow without bypassing human review or using the wrong merge method.

## Preconditions

- The release-readiness skill returned `Ready` or `Ready with approved exceptions` for the intended version and exact base/head commits.
- The release captain, version and included work items are confirmed.
- `preview` is current and all evidence remains valid.

## Safeguards

- Use `.github/PULL_REQUEST_TEMPLATE/release.md`.
- Base must be `main`; head must be `preview`.
- Never squash or rebase a release PR; use a merge commit.
- Obtain explicit confirmation before each exact remote write: PR creation, requested reviewers or Project fields, merge, tag, publication, deployment, or communication. Stop if the approved action changes.
- Require the actual GIT-06 protections and CI gates. For four members, verify two non-author approvals; manual approvals alone cannot substitute for missing branch policies.
- Do not close broad work items unless their full acceptance is verified.

## Procedure

### Prepare

1. Re-read release-readiness evidence and detect changes since the audit.
2. Verify version does not already exist and follows the release plan.
3. Draft the exact title `Release vX.Y.0 - Week N`.
4. Complete every release-template section with verified links/results.
5. Present base/head and their SHAs, reviewers, Project fields and body. Distinguish the pre-PR audit from CI and approvals still pending on the PR.
6. Confirm the exact PR creation batch and verify the resulting base and head.

### Review and merge

7. Add or classify the PR in the organization Project and request reviewers only if those writes were approved; verify the result.
8. Before proposing the merge, recheck base and head against the audited SHAs. Verify required CI for the current PR revision, resolved conversations, and two non-author approvals that cover that revision. If the code or base changed, redo readiness and obtain fresh review and approval.
9. Present the exact PR, reviewed head SHA, and merge method and confirm. Verify the approved revision is still current, using a head-SHA match guard when merging.
10. Use a merge commit only. Record the resulting `main` merge commit SHA; if GitHub returns an uncertain result, read it back before retrying.

### Publish and verify

11. Confirm before creating the SemVer tag on the verified merge commit, not whatever later happens to be `main`'s tip. If the tag exists, verify its target; never move it.
12. Confirm any publication or deployment action, including a tag that triggers it. Use the approved release pipeline for versioned images, deployment approvals and Release smoke tests; do not duplicate jobs it already ran.
13. Record the actual Release smoke results and link the run. Report a failure or missing result without claiming a successful release.
14. Propose any Project, plan or evidence updates from verified outcomes. Prepare tracked CHANGELOG updates through the appropriate PR, not with a direct commit to `preview` or `main`.

## Output

Return:

- release PR proposal/link;
- readiness recheck;
- approvals/checks/conversations;
- merge commit SHA;
- tag and release links;
- image/deployment identifiers;
- Release smoke results;
- rollback status;
- failures or incomplete steps.
