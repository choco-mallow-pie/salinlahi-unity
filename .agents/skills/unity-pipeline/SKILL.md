---
name: unity-pipeline
description: "Drive the existing Unity Editor through Pipeline: batched construction, compilation, filtered tests, Play Mode, console and captures. Load after unity-workflow-router selects Pipeline."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Unity Pipeline

Use the running Editor selected by `unity-workflow-router`. Discover command names and arguments with `unity command --query <term>` and the live schema, then pin every call to its verified PID/project. Treat snippets as examples, not installed capabilities.

1. Acquire/check the shared Unity ticket using router section 4b when the project has `Tools/UnityAccess/editor_queue.py`. Establish scene, play/dirty state and Editor ownership. Serialize requests; keep the ticket through pending jobs/reloads, then release at a safe handoff before offline work. Do not overlap another agent.
2. Batch source/asset edits. Auto Refresh is intentionally off: trigger one explicit refresh/recompile, poll completion and readiness, then read errors once. A connection drop during reload requires state inspection before retrying a mutation.
3. For repeated construction, prefer an existing command or a small versioned builder outside `Assets/`, executed through a discovered `script run` capability. One-off eval is the fallback. Do not add gameplay probes or packages merely to satisfy a template.
4. Run filtered tests in this Editor. Confirm nonzero execution and fresh results. Recheck actual play state and active scene after reload; runtime status can be stale.
5. Capture Screen Space Overlay UI through a fresh Game View ScreenCapture, not a camera-only render. Use the returned path and keep temporary artifacts outside shipping Assets.

Read [the Pipeline reference](UPSTREAM.md) only for the selected operation. Its topic map points into the installed package's `Documentation~/`; resolve those paths against the actual package version. Do not restart the Editor, enable auto-tick, install a package or tag methods for hot reload unless that change is required and authorized.

Preserve named saves before Play tests, restore their original bytes/nonexistence, and leave the requested scene saved in Edit Mode. Use `unity-debug` for behavior evidence and `verification-before-completion` for closeout.
