# Effort recording policy

## Chosen model

The project uses the GitHub-native option permitted by PRC-06:

- structured comments on leaf issues preserve date, participant, package, activity, hours, and evidence;
- the Project `Completed Hours` number field stores their verified eligible sum;
- no repository effort CSV is maintained.

## Project

- Repository: `MSFT-Infinite-Loop/devacademy-building-operations`
- Project owner: `MSFT-Infinite-Loop`
- Project number: `1`

Resolve current Project and field IDs from GitHub rather than hardcoding GraphQL IDs.

The former user-owned Project is closed and must not be updated.

## Required entry fields

| Field | Rule |
|---|---|
| Date | Actual work date in `YYYY-MM-DD` |
| Participant | Agreed participant display name |
| Work item | Most specific applicable leaf issue for new work; corrections target the leaf holding the current effective comment |
| Package | Approved package or `Cross-cutting` for genuinely shared governance work |
| Activity | One of `design`, `code`, `test`, `review`, `docs`, `ops`, `meeting`, `learning` |
| Hours | Positive decimal for a new entry; non-negative decimal for a correction, with zero permitted only for a verified retraction |
| Evidence | Accessible PR, commit, review, workflow, issue, or reviewed document supporting the activity or verified retraction |
| Eligibility | `Eligible`, `Excluded - pre-kick-off`, or a documented provisional reason |

The team has not agreed a minimum time increment. Preserve the actual user-supplied decimal without silently rounding.

Reject negative hours in every mode. A zero-hour correction must supersede the
current effective comment on the same leaf issue for the same participant, with
a verified reason and supporting evidence. Keep the original and correction
for audit, but the retracted record contributes no hours. This also permits
retracting effort recorded against the wrong leaf issue; it does not permit a
zero-hour new entry or automatically move hours to another issue.

## Leaf-item rule

- Record work against the most specific issue that describes it.
- Never repeat child hours on a parent.
- Leave parent `Completed Hours` empty.
- Use sub-issue progress and Project reporting for parent visibility.
- If work spans items, the participant provides the actual allocation.

## Duplicate rule

An exact duplicate has the same date, participant, package, activity, hours, and
evidence among positive active records on the same leaf issue. Different comment
IDs do not establish separate work.

For `record`, `sync`, and `correct`, apply this rule after resolving corrections
and including any proposed entry or correction once. Also flag potential
near-duplicates sharing the same date, participant, work item, activity, and
evidence.

If an exact duplicate or unresolved near-duplicate remains, stop before posting
a proposed comment or publishing `Completed Hours` and report the affected
records for review. Require a verified correction/retraction for an erroneous
record, or evidence and participant confirmation distinguishing genuine separate
work. Preserve that explanation in the proposal and evidence. Never assume
separate work, silently deduplicate records, or publish a potentially inflated
total.

## Evidence rule

Evidence must support the claimed activity.

Examples:

- design: reviewed specification, ADR, diagram, or issue comment;
- code: pull request or commit;
- test: test change, test run, or workflow run;
- review: submitted pull-request review;
- docs: documentation pull request or commit;
- ops: repository setting evidence, workflow, deployment, or infrastructure pull request;
- meeting: checked-in meeting notes with decisions and attendees;
- learning: linked learning evidence plus an explanation of package relevance.

A Project field or unverified claim alone is not evidence that work occurred.

## Authorship

The visible comment author provides additional audit evidence.

When someone records effort for another participant:

- identify both people in the comment;
- require explicit confirmation from the participant whose hours are recorded;
- never infer approval from silence.

## Learning limit

Package-relevant learning may count up to 25% of a participant's total logged hours (PRC-07). Report learning hours separately and do not claim that a participant remains below the limit without calculating all eligible entries.

## Pre-kick-off effort

D-36 in the [team decision register](../../../../docs/team/decision-register.md#decision-register) records the official kick-off date, actual team start, and pre-kick-off exclusion policy.

Use the official kick-off as the eligibility cutoff, not the actual team start. Work on or after the official kick-off may be eligible if it meets the other evidence rules.

For work before the official kick-off:

- retain any records for audit and label them `Excluded - pre-kick-off`;
- exclude it from `Completed Hours`;
- do not claim it toward the 40-hour requirement.

If the canonical decision is missing, unresolved, or contradictory, do not guess a cutoff. Keep affected entries `Provisional - eligibility decision pending` and exclude them from eligible totals until resolved.

## Ledger calculation

Use this procedure on one leaf issue for `record`, `sync`, and `correct`:

1. Read all pages of comments. Match the exact effort-entry or effort-correction marker, identify each comment and participant, and validate authorship or authorized delegation. Preserve the supplied facts and evidence for audit. Use each comment ID at most once.
2. Start one record per original entry. In posting order, apply each correction only to the current effective comment it links to on the same issue, for the same participant. A correction replaces the whole record; it is not extra hours. Keep the superseded comments for audit. In a proposal, include the prospective entry or correction once, after existing comments.
3. Validate the current effective records against the field, evidence, eligibility, and mode-specific hours rules. A zero-hour correction needs verified retraction evidence, not evidence of positive work on the wrong issue. Superseded erroneous facts remain visible for audit but do not invalidate a record repaired or retracted by a verified correction. If a record or correction chain is unverifiable or ambiguous, stop before writing and report the affected comments.
4. Apply the duplicate rule to the positive active records, including the prospective entry or correction. Stop for review on exact duplicates or unresolved near-duplicates; do not silently sum or discard them. This check applies equally to `record`, `sync`, and `correct`.
5. Sum positive decimal hours from the active eligible records only. Exclude verified zero-hour retractions, pre-kick-off, provisional, and superseded records and show why.
6. Compare the total with the leaf's `Completed Hours`. Replace it only with the approved recomputed total; never increment it blindly or roll it up to a parent. Do not use `Estimated Hours` or apply the participant-level learning cap separately per issue.

Example: an original 2-hour entry corrected to 1 hour, followed by a separate 0.5-hour entry, totals 1.5 hours in every mode.

Additional synthetic examples:

- A 1-hour entry recorded against the wrong leaf issue is superseded by a
  verified 0-hour correction with a reason and evidence: its contribution is
  zero in every mode, while both comments remain auditable. A new 0-hour entry
  is still invalid.
- Two identical active 1-hour entries have different comment IDs: every mode
  stops for review instead of publishing 2 hours. After one is verifiably
  retracted, the remaining eligible record contributes 1 hour.
- A proposed correction makes two previously distinct active records exact
  duplicates: stop before posting the correction or publishing a total.
- Active near-duplicates with different hours or packages remain blocked until
  the participant and evidence establish separate work or the erroneous record
  is corrected/retracted.
