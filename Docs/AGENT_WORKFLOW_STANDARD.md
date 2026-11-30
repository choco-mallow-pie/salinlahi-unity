# SALINLAHI - Standard Agent Workflow

**Updated:** 1 December 2026. This governs ChatGPT chat Agent orchestration, Salinlahi Unity development, code agents, premium creative specialists and publication.

## Source of truth

- **Current Unity game:** Unity Version Control (UVCS), Choco Mallow Pie organization, Salinlahi/Salinlahi repository, branch /main, Unity **6000.3.29f1**. Start from the newest verified changeset; preserve player saves, scenes and .meta GUIDs.
- **Separate GitHub checkout:** choco-mallow-pie/salinlahi-unity is an older gameplay snapshot and portable agent workflow source, **not** an automatically synchronized mirror. Port only reviewed workflow/docs or deliberately reconciled files; never replace the newer UVCS game with older Git assets.
- **References:** AGENTS.md, Docs/TODO.md, Docs/HANDOFF_V2.md and Docs/QA_TECH_2026-12-01.md (current UVCS), plus the relevant project skills. Never conflate Salinlahi with WattzUp or the Three.js prototype.

## Route each task before editing

| Task | Owner | Required behavior |
| --- | --- | --- |
| Simple bug, backend, persistence, progression, input gating, deterministic QA, CI and diagnostics | ChatGPT Agent using Agent Hub and economical engineering tools | Diagnose with evidence, change minimum source, test, publish only when authorized. Avoid premium Opus tokens for ordinary fixes. |
| UI/art direction, animations, flashback/screen melt, sound design, BGM, SFX and creative polish | ChatGPT chat Agent scopes and coordinates; **Opus 5.5 High** owns creative decisions and authorized implementation | Invoke ChatGPT-only Creative Handoff. ChatGPT supplies a decision-ready brief with the narrowest practical read and write scope. |
| Version control, merges, teammate handoffs | Owning integration agent | Git: safe-merge. UVCS: uvcs-merge-accelerator **plus** safe-uvcs-merge. No force resolution, unreviewed scene replacement or destructive export. |

### Creative handoff - ChatGPT chat exclusively

1. ChatGPT, **not Codex**, determines the user-visible problem, current baseline, exact source paths/symbols, related APIs and the minimum read set. Keep reconnaissance inexpensive and read-only.
2. Handoff exactly one coherent creative feature with goals, accessible visual references, immutable behavior, protected files, explicit write allowlist, expected screenshots, safety constraints and tests.
3. Opus owns creative decisions within the scoped feature. It may perform targeted direct-dependency reads but no broad repository tour or unrelated file edits. If more files are required, it must explain and get appropriate scope confirmation.
4. ChatGPT owns surrounding integration, wiring, review, visual acceptance, verification and publication. Do not delegate full-project architecture or open-ended scope by default.
5. Keep the current artistic backlog - UI redesign, room/memory transitions, animation, BGM and SFX - with Opus 5.5. Do not silently change those assets while fixing ordinary bugs. Coding-agent mirrors of the Creative Handoff skill are **reference documentation**, not authorization for Codex or Claude Code to self-dispatch.

### Standard engineering and QA

1. **Preflight:** verify exact workspace, VCS, remote head, current branch and dirty/private changes. Preserve user and teammate work. Use the appropriate safe integration skills before updates.
2. **Ownership:** inspect only needed source/data flow, define a minimal file allowlist. Acquire and check the project-local Unity Editor queue before live operations; release it afterward. Never edit scene or prefab YAML while the Editor is open.
3. **Implementation:** apply the smallest defensible fix without rewriting creative content, package settings, scenes or user saves outside scope. Test normal and edge conditions and record the actual outcome.
4. **Acceptance:** use Unity 6000.3.29f1 for affected project imports/Play Mode checks; run Unity project reference verification and skill-mirror checks as appropriate. Test both story orders and English/Filipino when affected. A headless test is **not** proof of visual polish or audio quality. Manual mouse-drag and keyboard controls still need manual acceptance where appropriate.
5. **Handoff:** document changed files, validation evidence, known limitations and unresolved questions. Tick TODO boxes only when correctly verified; keep unverified creative items open.

## Discord milestones - before and after publication

For a substantive user-authorized push, send **one pre-push Discord update** using Tools/AgentDiscord/notify.py. Use a bold descriptive headline, a blank line, 2-3 brief bullets explaining the change and QA, and one concise publication/next-step line.

- For major **visual** changes, attach one or two **fresh, genuine Game View screenshots** taken through the authorized Editor queue, with the affected feature visible. If screenshot capture is unavailable, explicitly state the limitation.
- For nonvisual code/tooling/docs-only changes, do **not** supply an unrelated, staged or old image as a new gameplay screenshot. State that no new Game View visual exists.
- Never send private webhook credentials, personal saves, or unsolicited mentions. A Discord delivery is not proof of source-control publication.

Then, if authorized: revalidate remote heads, inspect the **exact** commit/check-in scope, run required tests, publish safely, verify remote SHA/changeset and clean pending state, and send **one final Discord update** identifying the published revisions and any remaining QA gaps. Do not force retry a rejected push.

## Reports and acceptance language

Distinguish **implemented**, **tested in Unity**, **visually/audibly accepted**, **checked in to UVCS**, **pushed to GitHub**, and **still pending**. Record technical tests separately from Opus creative reviews. A full headless gameplay path does not verify a Windows player build, actual visuals or audio mixing.
