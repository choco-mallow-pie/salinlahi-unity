---
name: unity-workflow-router
description: "Route Salinlahi Unity 6.3 work through Git, the correct Editor version, cooperative project-local access queue, Unity CLI, optional MCP, and specialist skills. Use before edits, builds, gameplay QA, profiling and screenshots."
---

# Salinlahi Unity workflow router

This is Salinlahi Unity, NOT WattzUp. The authoritative laptop-facing game lives in UVCS repository Salinlahi/Salinlahi@20067689500651@cloud on /main (v1.0.0 and later). GitHub choco-mallow-pie/salinlahi-unity is an older separate snapshot used for portable workflows. Never export Git's stale game files over newer UVCS assets. Read the project AGENTS.md first. The repository requires Unity 6000.3.29f1 and URP 17.3.0. Keep WattzUp's installed Editor 6000.3.7f1 untouched.

## Offline / live routing

1. For C# navigation, documentation, package settings and VCS review, use offline search and CodeGraph if indexed; no Editor contact is necessary.
2. For a live operation, discover the real project and Editor PID/version via unity status, unity projects info, and unity pipeline list where callable. A configured MCP bridge is not proof of a connection.
3. Use the cooperative FIFO queue at Tools/UnityAccess/editor_queue.py in this checkout. Request, acquire, verify owns_editor, check again before live operations, release after finishing. Never reset or steal another agent's reservation. Discovery only of processes/schema is exempt.
4. For scene edits prefer structured Unity MCP or existing Pipeline commands, checking actual schemas and target PID. Do not mix interfaces during one mutation. Never hand-edit scene/prefab YAML while the Editor is open.
5. For a closed-project batch invocation, use unity run, unity test or unity build only with the exact Editor version and the current CLI syntax; do not overlap another Editor session.

## Task skill selector

- unity-cli: Editor install, version verification, Git checkout registration, offline import/build operations
- unity-pipeline: live Editor commands, compile, batch mutations and captures
- systematic-debugging and unity-debug: bugs, logs, actual root-cause evidence
- unity-play-harness: first-person interactive journeys and save protection
- unity-profiling: performance evidence and measured optimizations
- unity-game-ui-toolkit-design: UI Toolkit, UXML and USS (prefer this for the existing Salinlahi UI)
- unity-game-ugui-design: Canvas / RectTransform when present
- optimize-text-mesh-pro: TextMesh Pro assets, glyphs and fallback
- art-direct, reference-inspired-art, procedural-illustration: historical visual design, original references, paper/ink/collage where appropriate
- project-auditor-fixes and initialize-ai-navigation: scoped diagnostics or navigation only if present
- autonomous-polish: authorized open-ended visual or gameplay polish
- creative-handoff: **ChatGPT chat Agent only**; it scopes creative UI, VFX and animation work, then briefs one Opus specialist with a minimal file allowlist and owns integration
- safe-merge: safe Git integration and Unity GUID preservation
- safe-uvcs-merge: UVCS-specific safe checkins, updates and conflict closure (verified Salinlahi workspace only)
- uvcs-merge-accelerator: prepare manifests at task start and before UVCS check-ins/updates/merges; classify risk, time each phase, prefer guarded server-side integration; always apply safe-uvcs-merge
- discord-webhook: important milestone updates and fresh screenshots sent to the connected Discord
- unity-skill-maintenance: local canonical skill/library updates
- verification-before-completion: end-of-task verified evidence

## Build contract and safety

The authoritative source lives under Assets/_Salinlahi. The entrance scene is Assets/_Salinlahi/Scenes/Main.unity. Salinlahi.EditorTools.SalinlahiBuilder.BuildEverything in Assets/_Salinlahi/Scripts/Editor/SalinlahiBuilder.cs can recreate materials and scenes. **Never run it over the newer UVCS v1.0.0 release without specific approval and a diff review.** Existing SalinlahiQA2 and SalinlahiRelease are the current UVCS release/QA tools (Docs/HANDOFF_V2.md). Use ignored Builds/ for build outputs.

Use safe-merge in Git source checkouts and safe-uvcs-merge only in a verified Salinlahi UVCS workspace; do not run UVCS against the Git checkout, copy WattzUp gameplay code, borrow WattzUp editor queues/saves, copy secrets, or treat borrowed example probes as installed. Do not claim a successful build, Play test, capture or visual verification without fresh evidence.

## Discord

The user authorized Discord notifications for major Salinlahi milestones. Use discord-webhook after confirming a substantive milestone or blocker; for visual work, attach a fresh actual Game View screenshot captured through the Editor queue. Avoid repetitive messages, secrets and unsolicited mentions.
