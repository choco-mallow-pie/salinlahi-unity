---
name: verification-before-completion
description: "Verify fresh, relevant evidence before claiming work is fixed, tested or complete, including work reported by other agents. Report exact scope and material limits without repeating already valid checks."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Verify before claiming completion

Choose the evidence that supports the claim, run the relevant check, inspect its actual result, then report what it proves.

- A compiler pass proves compilation; a behavior reproduction proves only the path exercised. A scene save, transport success or agent report alone does not prove the requested behavior.
- Confirm the intended revision/project/scene, fresh artifact/run identity, real test/sample execution and nested diagnostics. Distinguish baseline failures and harness limitations from game regressions.
- After another agent reports success, inspect its actual diff and relevant artifacts. Do not rerun a passed check unless a subsequent relevant change or unresolved failure invalidates it.
- For Unity follow `unity-workflow-router` and `unity-debug`: one Editor owner, one compile per edit batch, no second Editor, protected/restored saves and a saved requested scene.
- Report what changed, the bounded verification result and any material untested behavior. Keep inspection, offline compile, in-Editor compile and live gameplay verification distinct.
- Use the project's real VCS. Verification does not authorize check-in, publishing or changes outside the requested scope.

Read [the upstream checklist](UPSTREAM.md) when more examples help. Its same-message rerun and universal test prescriptions do not override the project's bounded verification policy.
