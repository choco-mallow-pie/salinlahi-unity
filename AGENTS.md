# Salinlahi Unity — agent instructions

## Identity and scope

This checkout is choco-mallow-pie/salinlahi-unity Git main, an older Unity gameplay snapshot and the portable agent workflow source. The current laptop-facing Unity game is the separate UVCS repository Salinlahi/Salinlahi@20067689500651@cloud on /main (v1.0.0 and later). Never replace UVCS scenes or gameplay with older Git content. The independent /home/kyle/projects/salinlahi is a Three.js prototype; do not alter it as part of Unity work. Salinlahi is a five-minute first-person Rizal historical narrative visiting Fort Santiago, Berlin and Hong Kong. Follow the repository README and its Docs.

Unity version is pinned to 6000.3.29f1 with URP 17.3.0. WattzUp uses a separate installed Editor (6000.3.7f1); never modify its project, settings, packages or Editor setup. Use Git in the original GitHub checkout. For laptop-facing Unity Version Control use a separate verified Salinlahi UVCS workspace; never run cm in the Git checkout or target WattzUp. Do not push, merge or change branches without authorization.

## Workflow

1. Before Unity work read .agents/skills/unity-workflow-router/SKILL.md, then only the relevant task skill. Code/docs investigations can stay offline.
2. Use the existing /home/kyle/.local/bin/unity CLI; inspect exact CLI flags and selected project/version before running commands.
3. For any actual live Editor request, get a reservation in THIS project using Tools/UnityAccess/editor_queue.py. Check owns_editor before live operations and release when complete; do not borrow/reset WattzUp queue state.
4. Main scene: Assets/_Salinlahi/Scenes/Main.unity. Scripted scene/material generation: Salinlahi.EditorTools.SalinlahiBuilder.BuildEverything. Existing QA: SalinlahiQA.cs. Inspect diffs after generated assets, preserve .meta GUIDs and run real verification before asserting gameplay works.
5. The repo specifies a pinned CoplayDev MCP package. Let its manifest resolve when imported. MCP configuration does not imply a live connection. Prefer existing Editor tools/Unity CLI instead of extra bridges or unreviewed package installs.
6. Keep one Editor owner, do not edit scene/prefab YAML while open, and place local builds under ignored Builds/. Protect local saves and user assets during tests.
7. Skills copied from WattzUp are generic references, not authority for WattzUp paths, household gameplay, UVCS commands, saved games, characters, Discord targets or notifications. Never copy game source or environment secrets over.

## Dual version-control safety

Use safe-merge for the GitHub checkout only. Use safe-uvcs-merge exclusively inside a verified Salinlahi Unity Version Control workspace. For UVCS checkin, include the agent skill directories, Tools, Assets, Packages, ProjectSettings, project documents and .meta GUIDs. Do not publish generated Library caches, .git internals or credentials. Keep both histories intact and do not silently overwrite one with the other.

## Discord milestone reporting

The user explicitly authorized automatic updates about major substantive Salinlahi milestones and important blockers to the connected Discord webhook. Use .agents/skills/discord-webhook/SKILL.md and Tools/AgentDiscord/notify.py. Check --status once per substantive task. For every major visual change (scenes, artwork, lighting, UI, interactions, character hands), send relevant fresh actual screenshots, preferably together with the milestone. Captures must be taken through the authorized Unity workflow and project-local Editor queue. Do not claim an old source image is a new gameplay screenshot. If screenshots are not yet available, say so. Do not spam trivial updates, disclose credentials, send private data or ping users unless explicitly requested.

## Safe Git integration

Use .agents/skills/safe-merge/SKILL.md for pulls, merges, rebases and cherry-picks. Run its read-only preflight, preserve all contributors, and verify Unity metadata and compile after integration. The safe-uvcs-merge skill is also active for confirmed UVCS workspaces. For UVCS work, also invoke uvcs-merge-accelerator at task start, before handoff and before integration; it supplements, never replaces, the safety gate. Do not use the Git skill inside UVCS or vice versa.

## ChatGPT-only creative delegation and production standard

Follow Docs/AGENT_WORKFLOW_STANDARD.md for task routing, pre-push Discord updates, scope ownership, QA and publication. Creative Handoff is invoked exclusively by ChatGPT chat through Agent Hub, not autonomously by Codex, Claude Code or Command Code. ChatGPT obtains precise context and file locations, briefs one Opus 5.5 specialist with minimal read/write scope, and handles integration and verification. Mirrored skill text is reference documentation, not an instruction for coding agents to self-delegate.

## Skill library management

25 active reusable skills are canonical in .agents/skills and mirrored to .claude/skills and .commandcode/skills. Includes the active discord-webhook skill. Inactive WattzUp-only references are in Tools/WattzUpLegacySkills. The broken Windows-only orchestrate symlink was not copied.

To sync: python3 Tools/AgentSkills/manage.py --sync
To check: python3 Tools/AgentSkills/manage.py --check
To test mirrors: python3 Tools/AgentSkills/manage.py --self-check

Always report separately whether the repo was cloned, exact Editor installed, Unity packages imported, scripts compiled, scenes generated, QA passed and Player built.
