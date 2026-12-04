---
name: incident-postmortem
description: "Use when: documenting an actual incident or completed incident drill with a blameless evidence-based timeline and corrective actions."
argument-hint: "Incident or drill evidence, time window, and affected environment"
user-invocable: true
disable-model-invocation: false
---

# Incident Post-mortem

Document an actual incident or a completed incident drill (OPS-A03) without fabricating events, causes, impact, or evidence. This workflow does not trigger an incident or run a drill.

## Safeguards

- Use only verified timestamps, logs, alerts, commits, deployments and participant statements.
- Mark gaps as `Unknown`.
- Never include secrets, raw personal data, tokens, or unnecessarily identifying information.
- Keep analysis blameless and distinguish trigger, contributing factors and root cause.
- Do not claim resolution or prevention until verified.
- Label drills explicitly. Keep the simulated scenario and projected impact separate from observed alert, response and recovery results.

## Procedure

1. Identify whether this was an actual incident or a completed drill. Verify the scope, environment and evidence sources; an unexecuted drill plan is not drill evidence.
2. Preserve relevant evidence links and redact sensitive content.
3. Build a timestamped factual timeline.
4. Record:
   - user/business impact;
   - detection method;
   - response and recovery;
   - trigger;
   - root cause;
   - contributing technical/process factors;
   - what worked and failed.
5. Map violated or exposed requirements.
6. Define corrective/preventive actions with priority, owner, due date and verification.
7. Obtain participant confirmation for disputed or subjective statements.
8. Draft the post-mortem and request review before repository writes.
9. Propose follow-up work items with Plan Work Item. Obtain approval for any GitHub writes and verify closure evidence when actions are actually completed.

## Output

Return:

- incident or drill summary with actual or simulated impact clearly labelled;
- evidence-backed timeline;
- detection/response/recovery analysis;
- root cause and contributing factors;
- requirement/control mapping;
- lessons;
- corrective actions with owners/dates;
- unresolved questions and verification plan.
