# AI workflow user guide

Use a **prompt** to get a draft of one thing, such as a feature specification. Use a **skill** for a workflow that gathers evidence, checks it, and may propose changes. The [capstone AI requirements](../../capstone-spec/13-ai-assisted-engineering.md) and [team decision register](../../team/decision-register.md) still govern the work.

## Start in VS Code

1. Open this repository on the branch you intend to use. Use GitHub Copilot through the Microsoft licence.
2. In Copilot Chat, type `/` and choose a workflow that exists on your branch. If a shortcut does not appear, check the rollout notes below before assuming it is installed.
3. Give it a goal, an issue or PR link, and the evidence it needs. To start without changes, say: "Review this issue and tell me what evidence is missing. Don't edit the issue or Project."

Review the proposed files or GitHub changes before explicitly approving them. If facts or evidence are missing, leave them `Unknown` or `TBD`; don't ask Copilot to fill them in. Don't paste credentials, real personal data, internal sharing links, or confidential logs. GitHub writes need access to the repository and, where applicable, the organization Project.

## Skills on `preview`

| Skill | When to use it | What to provide | What you get |
| --- | --- | --- | --- |
| [`/update-work-item`](../../../.github/skills/update-work-item/SKILL.md) | Review an issue or move it to a new status. | Issue number and requested change; links to the relevant evidence. | A breakdown of acceptance checks and missing evidence, followed by the exact proposed issue and Project changes. Mark work `Done` only after verifying the [Definition of Done](../../capstone-spec/14-process-git-planning.md#7-definition-of-done-prc-04-qa-09). |
| [`/log-effort`](../../../.github/skills/log-effort/SKILL.md) | Record or correct actual time, or reconcile the board total. | Mode, issue with no sub-issues, actual hours or correction details, and evidence. | The proposed comment and the recalculated `Completed Hours`. Nothing is posted or updated until you approve the changes. |

### Record, correct, or retract effort

- **`record`:** Give the date, participant, most specific issue, package, activity, actual positive hours, and a link that shows the work. Don't log the same time on a parent issue. The comments are the record; the Project total is their verified eligible sum, not a separate time log.
- **`correct`:** Give the URL of the current effort or correction comment, the reason, and supporting evidence. Use a positive replacement to fix the amount, or **zero** to retract an erroneous entry. The correction stays on the same issue for the same participant and leaves the earlier comments visible. New entries cannot be zero, and negative hours are never valid.
- **`sync`:** Recalculate the issue's `Completed Hours` without posting a new comment. Use this if the comment was posted but the Project update failed. If the active records contain duplicates or possible duplicates that are not resolved, review them before approving any total.

For example, if 1 hour was logged against the wrong issue, retract it there with a verified 0-hour correction. Its contribution becomes zero, but the comments remain for audit. Record the actual time on the correct issue separately; it is not moved automatically. See the [effort policy](../../../.github/skills/log-effort/references/effort-policy.md) for eligibility, including pre-kick-off work.

## Skills still in review

The PRs below track the rollout. Use a review branch if you want to try an unmerged skill; this guide alone does not make it available on `preview`.

### Planning and governance ([PR #36](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/36))

| Skill | When to use it | What to provide | What you get |
| --- | --- | --- | --- |
| `/plan-work-item` | Break down work or refine an issue. | Goal, issue type, parent and known requirement IDs. | Proposed issue text, acceptance criteria, dependencies, test expectations, and Project fields. Use Update Work Item for status changes. |
| `/ai-journal` | Record a real AI-assisted interaction. | Work item, date, tool, goal, what happened, verification, time impact, and lesson. | A draft journal entry, evidence links, and any gaps in the weekly, total, or genuine failure-analysis counts. |
| `/adr-workflow` | Investigate or revise an architecture decision. | Decision question, applicable requirements, and any evidence or existing decision records. | Verified alternatives, trade-offs, a proposed Architecture Decision Record (ADR), and any approval or supersession steps. |
| `/dependency-license-review` | Evaluate a dependency before adding or upgrading it. | Exact package name, ecosystem, version, and intended use. | Identity, licence, maintenance and advisory findings, alternatives, and a recommendation. |
| `/pr-readiness` | Check a branch before proposing a PR. | Branch and the issue it addresses. | Scope, evidence and blockers, plus proposed PR details. A PR proposal is not approval to publish or merge. |

### Assurance and readiness ([PR #37](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/37))

| Skill | When to use it | What to provide | What you get |
| --- | --- | --- | --- |
| `/test-evidence` | Plan risk-based coverage or verify actual test results. | Work item or specification, changed areas, and whether you want a plan or verification. | Risks mapped to tests, results from any checks actually run, and missing evidence. Approve isolated temporary changes separately when checking whether a generated test catches a defect. |
| `/security-evidence-review` | Review security and privacy controls and their evidence. | Scope and links to redacted, approved evidence. | A control-by-control assessment, missing checks, and recommended fixes or release blockers. |
| `/weekly-team-check-in` | Prepare or record the weekly team meeting. | Week, date, and confirmed meeting facts. | A progress summary and draft notes with decisions, risks, blockers, and follow-ups. |
| `/release-readiness` | Decide whether the current `preview` revision is ready for promotion. | Week, proposed version, and release scope. | A read-only readiness verdict separating checks due now, after promotion, and at later milestones. |

### Delivery and audit ([PR #38](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/38))

| Skill | When to use it | What to provide | What you get |
| --- | --- | --- | --- |
| `/weekly-release` | Plan or perform the weekly release after readiness is verified. | Week, approved version, release captain, and readiness evidence. | A release PR proposal and, after separate approvals, verified links to results. Approve the exact PR, merge, tag, publication, and deployment actions before each is performed. |
| `/acceptance-evidence-audit` | Check assessment evidence for a participant, package, release, or final submission. | Audit scope, cutoff revision, and evidence links. | A requirement-to-evidence report with blockers, evidence gaps, and qualifying effort and AI contributions. |
| `/scoped-agent-work` | Delegate one approved, bounded work item to a coding agent. | Ready issue, reviewed specification where required, and scope limits. | A proposed delegation brief and, if approved, change and verification evidence. Publishing or opening a PR needs separate approval. |
| `/architecture-documentation-consistency` | Check whether repository documentation matches the implementation. | Module, branch, or release scope. | Contradictions, missing or superseded decisions, and proposed changes to verify. |
| `/incident-postmortem` | Document a real incident or a completed drill. | Redacted evidence, environment, and time window. | A factual timeline, impact, recovery and corrective actions. A drill is labelled as a drill; this skill does not run it. |

Select `/weekly-release` and `/scoped-agent-work` explicitly. They are not set to run automatically.

## Prompts

The [Feature Specification prompt](../../../.github/prompts/feature-spec.prompt.md) already exists on `preview`, but its original version asks Copilot to create or update a file. For a chat-only draft before [PR #45](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/45) merges, ask directly in Ask mode without invoking the older prompt.

Once #45 lands, all three prompts will return drafts in chat without editing files or GitHub:

| Prompt | What to provide | What you get |
| --- | --- | --- |
| Feature Specification | Feature, work item, users, and requirement IDs. | A major-feature spec for review. Save the approved version in `docs/specs/` before AI-assisted implementation and link it from the PR. |
| Risk-Based Test Plan | Work item or spec, requirement IDs, and changed areas. | A plan linking risks to cases, expected outcomes, and evidence. It does not run tests. |
| User Story | Role, capability, intended outcome, parent epic, and requirement IDs. | A story draft with scope, acceptance criteria, and test expectations. It does not create the issue. |

## Put the workflows together

- **Feature work:** Plan the issue, review and save the specification for a major feature, and check any new design decision or dependency. After implementation, gather test and security evidence, record real AI use and effort, and use PR Readiness before publishing.
- **Weekly delivery:** Record the team check-in, verify the scoped items and evidence on `preview`, and check release readiness before proposing `preview` to `main`. Use the acceptance audit periodically and before final submission.

The workflows help gather evidence; they do not enforce branch protection, review approvals, CI, scanning, or deployment checks. Use squash merges for feature PRs to `preview` and a merge commit for weekly `preview`-to-`main` releases, following the [capstone Git workflow](../../capstone-spec/14-process-git-planning.md#3-branch-model-and-mandatory-branch-protection). Do not count a check as passed until its result is verified.
