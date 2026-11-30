---
name: systematic-debugging
description: "Find the root cause of a bug, failed test or repeated unexpected behavior before changing code. Use focused evidence and one hypothesis at a time; Unity execution goes through the router."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Systematic debugging

1. Reproduce the reported failure and read the full relevant error. Separate pre-existing defects and intentional configuration from regressions.
2. Inspect recent relevant changes with the actual VCS (`cm` in WattzUp). Use CodeGraph to trace owner/callers/data flow; compare a working example. Do not delegate structural exploration that CodeGraph already answers.
3. State one hypothesis supported by evidence. Choose the smallest diagnostic observation or change that can disprove it. Avoid bundled fixes and speculative refactors.
4. Fix the demonstrated cause at the appropriate owner. Run a meaningful regression/reproduction through the existing verification path. Add a test when it protects material behavior; a reversible cosmetic edit does not need a new test framework.
5. If the same automation cause fails twice, change tools/approach. Repeated fixes that reveal unrelated coupling warrant reassessing the assumption before adding another patch.

For Unity use `unity-debug`; coordinate Editor access with `unity-workflow-router`. Before declaring success, use `verification-before-completion`.

The pinned [upstream process](UPSTREAM.md) and [root-cause tracing](root-cause-tracing.md) provide deeper examples. Their Git, mandatory-TDD and architectural-approval language must be adapted to the user's scope and project policy; do not create extra approval stages or auto-spawn agents.
