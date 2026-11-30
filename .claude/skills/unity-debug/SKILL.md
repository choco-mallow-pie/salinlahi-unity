---
name: unity-debug
description: "Investigate Unity runtime bugs or verify a fix using fresh logs, executed tests, live state and Game View captures. Use when a green result, stale frame or automation failure may be misleading."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Unity runtime verification

Start with `unity-workflow-router` and a reproducible symptom. Use `systematic-debugging` when the root cause is unknown.

- Choose the smallest useful evidence path: code inspection for static questions; the existing live Editor for behavior. No clone lanes or additional Editors on this host.
- Confirm the intended scene, actual play state and advancing frame/time counters before trusting a capture. Wait for observable readiness with an unscaled timeout, not a fixed sleep.
- Use a unique run directory outside Assets. Confirm result timestamps/run identity, selected tests and a nonzero execution/sample count. Old XML/JSON and exit code 0 can describe a run that never happened.
- Read nested errors/results as well as the tool envelope. Check the original symptom after the fix, not only compilation.
- For UI, capture the Game View including overlays. Inspect the returned file. Label reflection/direct-method checks separately from native button/key journeys.
- After two failures with the same automation/input cause, change the verification route and report the limitation. Do not keep patching gameplay to accommodate a broken harness.
- Protect and restore named saves; record baseline errors separately. Stop after the bounded relevant checks pass.

Read only the matching references: [harness trust](reference/harness-trust.md), [test verdicts](reference/test-verdicts.md), [visual checks](reference/visual-checks.md), or [live Editor control](reference/editor-control.md). For temporal effects, consult [motion and timing](reference/motion-and-timing.md). Upstream scripts are optional reviewed tools; they are not run automatically.
