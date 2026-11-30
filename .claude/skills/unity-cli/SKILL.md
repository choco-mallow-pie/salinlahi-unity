---
name: unity-cli
description: "Manage the installed Unity CLI, exact Editor version, project registration and offline verification/builds for the current Salinlahi Unity project. Load after unity-workflow-router for CLI work."
---

# Salinlahi Unity CLI

Read AGENTS.md and unity-workflow-router first. Use /home/kyle/.local/bin/unity and inspect the actual installed command's --help. Existing CLI version on 2026-11-30 was 1.0.0-beta.17; do not auto-update without authorization.

- Source repository requires Editor 6000.3.29f1. The independent WattzUp Editor 6000.3.7f1 must remain installed and default unless the user directs otherwise.
- Verify licensing with unity license status, installed editors with unity editors, and local registration with unity projects info and unity projects add. Verify source integrity with unity projects verify.
- For full initialization use Salinlahi.EditorTools.SalinlahiBuilder.BuildEverything from existing repo Editor scripts after dependencies compile, confirming the exact version and actual CLI command syntax.
- If the Editor is open, use project-local queue plus a verified live connection. Closed-project batch jobs must not run simultaneously with active sessions.
- Windows player builds require matching build-support modules; do not claim success from a command's status alone.
- UPSTREAM.md and references contain older general CLI examples. The installed CLI and Salinlahi AGENTS.md override conflicting examples. Do not use UVCS or WattzUp-specific paths.
