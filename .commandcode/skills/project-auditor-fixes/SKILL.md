---
name: project-auditor-fixes
description: "Run available Unity Project Auditor diagnostics and resolve a scoped set of confirmed findings with before/after verification. Use for an explicitly requested project audit or audit finding."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Project Auditor

Use `unity-workflow-router`; discover whether the running Editor exposes audit commands and has Project Auditor plus its analysis rules. Missing tooling means unavailable, not a clean scan. Do not install packages or change project settings solely to enable an optional audit.

1. Establish the requested scope, baseline errors and a bounded verification case.
2. Trigger the available audit and poll its actual terminal status. Read the returned CSV/path and distinguish completed, failed, unavailable and reload-interrupted runs.
3. Group relevant findings by cause/file, confirm each against current code/configuration and fix only those within scope. Audit suggestions do not override gameplay requirements or intentional disabled settings.
4. Batch changes, compile once, repeat the relevant behavior check and verify the selected findings are resolved. Keep unrelated findings as a report.

Read [the upstream recipe](UPSTREAM.md) for CSV fields and lifecycle details. Its commit-at-each-step instructions are not authorization to check in: WattzUp uses UVCS and requires an explicit check-in request. Preserve all pending contributor work.
