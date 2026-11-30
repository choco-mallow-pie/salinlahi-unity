---
name: creative-handoff
description: "For ChatGPT chat Agent only: gather narrow, grounded Unity or app context and delegate scoped creative UI/UX, VFX, animation, art-direction, gameplay polish, or design changes to Opus via Agent Hub. ChatGPT owns integration and verification; this is not a Codex or Claude Code self-delegation workflow."
---

# Creative Handoff

**Execution owner: ChatGPT chat Agent only.** ChatGPT uses Agent Hub as the parent orchestrator. Codex, Claude Code and Command Code must not autonomously trigger or run this workflow. Repository mirrors exist for shared documentation; they do not grant delegation authority to those clients.

Own the investigation, context, dispatch and acceptance. Let the specialist own creative decisions and, when authorized, execution. Default specialist: Claude Opus 5.5 at high effort; resolve the actual model identifier from the live Hub catalog (the `opus` latest alias may be the only advertised option). Never claim an exact version without evidence. Respect explicit model, budget and scope overrides.

## 1. Resolve the task

- Interpret the user's request as the goal, not a preselected implementation. Preserve their exact wording, locked decisions and non-goals. A request to implement/fix delegates implementation; a request to explore/plan/critique delegates read-only advice. A prompt-only request stops before dispatch.
- Use one specialist per coherent task. For a trivial deterministic fix, recommend doing it cheaply unless the user explicitly requests delegation. Do not spawn additional premium agents or recursive children without authorization. Check usage before dispatch; explicit invocation requesting this delegated workflow authorizes one premium handoff. Otherwise obtain approval before incurring premium usage. Never launch a paid model merely to test this skill.
- Identify the exact Hub project, checkout/workspace, branch, revision, VCS, active claims and authoritative project instructions. Never conflate similarly named projects. Reuse a relevant existing specialist conversation when its scope, baseline and model still match; do not resurrect stale work by default.

## 2. Reconnaissance (parent, read-only)

Use Agent Hub read-only project overview/status, file listing/search/read, CodeGraph when already available, relevant recent conversations, existing docs, tests and visual evidence. Start broad enough to locate ownership, then narrow to the actual feature. Read the relevant project skills, not every skill. Batch independent reads; do not initialize a graph or modify files just to investigate. Inspect available screenshots/builds for visual work; distinguish observed current UI from desired references and stale screenshots. If no live visual evidence is accessible, state that explicitly. Do not send private attachment URLs or inaccessible local paths as though the child can read them.

Establish: current behavior and reproduction; relevant paths/symbols and data flow; important interfaces and dependencies; design language/constraints; existing assets and test commands; active changes and likely integration risks. Separate verified facts (path:line, revision, capture or log), hypotheses and unanswered questions. Resolve contradictions in docs against current user decisions and actual implementation; flag remaining uncertainty. Never leak credentials or ingest unrelated repository content into the brief.

Define the narrowest practical read set and write allowlist: target files and symbols, minimum direct dependencies, and protected adjacent code. ChatGPT performs cross-file context gathering and later integration/wiring; Opus should inspect only this focused set plus directly necessary dependencies, not exhaustively tour the repository. If the specialist discovers it must expand its mutation scope, require clear justification before proceeding.

Stop when the child can start at the right files, understand the problem and constraints, and make a defensible decision without repeating general exploration. Do not spend premium tokens on repository tours. Do not make a speculative pixel-perfect design or detailed patch on the parent's behalf. Provide a lightweight starting direction only when grounded; label it a suggestion. If evidence is missing, describe the cheapest targeted check, not invented findings.

## 3. Build the specialist brief

Use this structure in the actual child prompt, not merely in the user's report. Keep it self-contained, usually 800-1800 words or less; include only decision-relevant excerpts. Link large accessible artifacts rather than dumping them. Preserve essential context even when longer. Do not make the child read this entire parent conversation.

```text
MISSION / ROLE: appropriate senior specialist; exact user ask and desired outcome
MODE: advice-only OR implement-and-verify; project ID, exact target workspace/base revision
WHY: audience, intended experience, value and what currently falls short
GROUND TRUTH: concise observed behavior, reproduction, relevant paths/symbols,
  interfaces, current visual evidence with accessible artifact paths, doc decisions,
  relevant excerpts, existing assets and tests; distinguish assumptions
GUARDRAILS: immutable behavior, stack, accessibility, performance, deadline,
  explicit minimal read set and write allowlist, protected files, concurrent work,
  permissions, allowed mutations, non-goals; parent owns adjacent wiring
STARTING PLAN: suggested investigation/implementation entry points and sequencing;
  explain the rationale; distinguish suggestions from hard requirements
CREATIVE MANDATE: challenge weak assumptions, choose a coherent direction, propose
  alternatives when meaningful, prioritize quality over generic polish; use the
  project's visual language and existing patterns; freedom within guardrails
DELIVERABLES: concrete artifact(s)/changes and acceptance criteria; visual before/after
  evidence where relevant; relevant edge cases, checks and rollback boundaries
REPORT: direction and rationale; changed files or artifact locations; observed checks
  and results, screenshots, deviations, blockers, remaining risks, revision/branch
```

For visual work describe user flow, hierarchy, composition, motion, feedback, readability and responsive/state behavior where relevant. Require a real rendered result when feasible, not only a textual description. Avoid prescribing colors/layout/timing unless the user locked them or evidence demands them. In advice-only mode request a decisive recommendation and implementation-ready direction; do not ask for edits. In implementation mode authorize the specialist to choose and carry through its approach, not merely return another plan. Permit targeted follow-up reads and checks, not an unrestricted re-audit. Require the specialist to disclose unsupported assumptions and stop at material scope or permission blockers.

## 4. Dispatch through Agent Hub

In connected chat discover the Agent Hub search/execute tools; fetch current schemas for `list_projects`, `get_project_overview`, `get_project_git_status`, `get_agent_usage`, `start_conversation`, `send_message`, `get_conversation`, `get_agent_output`, and any specific evidence/diff tools needed. Use read-only execution for reconnaissance. Use the write executor only to dispatch or perform authorized operations. In native VPS agents discover `hub_spawn_agent` / `hub_wait_agent` / `hub_agent_status` and read the local `hub-subagents` skill if available; the two surfaces have different argument names. Do not transpose schemas. On the host, the local `/api/models` catalog identifies supported model IDs and effort values. Use the exact Opus 5.5 ID if advertised, otherwise the advertised `opus` alias with high effort; if exact 5.5 is essential and cannot be confirmed, ask. If unavailable or quota-blocked, report and request an alternative, never silently downgrade or use YOLO.

Choose read-only for advice and the least supported write access for implementation; inspect current permissions and workspace routing. Do not rely on Hub launch defaults, which may grant YOLO. Explicitly pass model, effort, project and access; omit a named session unless needed. Use a unique request ID; reuse it on uncertain retries. For follow-ups use the recorded conversation ID and a delta brief, not a new cold start. Preserve returned ID, selected model/effort, mode, target and actual dispatch status. If dispatch is blocked, return the complete brief and precise blocker. Do not simulate success or start a duplicate.

## 5. Unity specialization

Read `unity-workflow-router` and matching local skills before Unity work. Inspect the real project's scene, UI system (uGUI/TMP or UI Toolkit), assets, scripts, engine version, packages and visual evidence. Use offline inspection first. No Unity Editor access for reconnaissance unless necessary; for any live request acquire the project's own queue/ownership, pin the correct Editor and release ownership before delegation. The child must follow the same single-owner protocol; no parallel Editor, no hand-editing open scene/prefab YAML, no unapproved packages or migrations. Never mix Git and UVCS workspaces. Preserve serialized references and .meta GUIDs. Require appropriate actual Game View capture, console/compile checks, interaction/playtest and target resolution checks when feasible. If the child cannot access the Editor, separate offline deliverables from unverified live work; parent verifies through the authorized route. Do not copy another game's code or settings.

## 6. Accept or steer

Use the actual Hub task status/result and bounded diffs or artifacts. A finished task with empty output is not verified success. Inspect the actual implementation against acceptance criteria, check scope/claims, inspect fresh renders, and run proportionate independent verification where possible. Treat reported tests as reported unless independently observed. For a material defect, send one focused follow-up with evidence; do not repeatedly re-consult or spawn a replacement without reason and authorization. Preserve unrelated work; do not commit, push, merge, publish, deploy or restart services without authorization. Report pending work as pending; never promise background monitoring from a chat that cannot monitor.

Return a compact summary: task and evidence, chosen direction and why, actual specialist ID/model/mode/status, deliverables and verified checks, unverified items or blockers, and next decision. If still running, provide the ID and what remains; on resume inspect that task rather than launching again.
