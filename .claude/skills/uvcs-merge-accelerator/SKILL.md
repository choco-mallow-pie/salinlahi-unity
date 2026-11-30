---
name: uvcs-merge-accelerator
description: Prepare fast, evidence-based UVCS/Plastic SCM check-ins, updates, branch merges, Git-to-UVCS handoffs and contributor reconciliation for Salinlahi Unity. Use at task start, before publishing changes, when a teammate hands off work, or when a merge is slow. Build a pinned two-sided manifest, measure latency, choose the cheapest safe native integration route, and reuse valid validation. Complement safe-uvcs-merge; never bypass its recovery, ownership, reference, QA or authorization gates.
---

# UVCS Merge Accelerator

## Non-negotiables

Read project AGENTS.md, unity-workflow-router, and safe-uvcs-merge before UVCS work. For Git use safe-merge instead. Confirm repository, organization, workspace, branch, client version and Editor 6000.3.29f1. Never run UVCS in the Git checkout or WattzUp. Never treat a manifest or a conflict-free merge as proof of gameplay correctness. Do not publish, create remote shelves, switch or merge without applicable authorization; do not clear dirty user work, force resolution, edit .plastic, or hide controlled changes. Use the project Editor queue for live QA.

## 1. Prepare while authoring, not during integration

Start from a verified base. Claim scene/prefab ownership or split independent content into separate assets where sensible; coordinate shared settings and builder edits. Do not restructure gameplay just to reduce conflicts. Keep commits small and coherent, include asset/meta pairs and new dependencies, avoid regenerated unrelated artifacts and never add caches. Check in only explicitly reviewed paths, preserving native move history. Record source intent, tests, affected dependencies and recovery location before handoff. Reuse evidence only if exact relevant inputs, Editor/package versions and test configuration still match.

## 2. One bounded inventory, two manifests

Use native read-only status/diff/merge preview once per unchanged input set, with time budgets and saved structured output; collect current heads, UVCS-computed base/contributors, both base-to-head deltas (including moves, deletes, item IDs when available), current pending/private work, locks, and merge state. A timeout or unverified/ambiguous output is a blocker, not a clean result. Do not run overlapping cm operations against one workspace. See [native commands](references/native-workflow.md).

Use [manifest template](references/manifest.example.json), one manifest per integration; keep large evidence and private recovery files outside the workspace. Fill both sides from actual UVCS deltas, not agent claims; include intent, hashes for changed local files, GUID/meta/dependency evidence, precise test outcomes, and native preview evidence. Pin source and destination changesets and base; verify IDs rather than branch names alone. Run `python3 scripts/triage.py MANIFEST.json` (relative to this skill) to detect overlap and choose a candidate lane. The script is offline and advisory, not a UVCS parser or permission grant. Unknown paths, identities, Xlinks, lock state or incomplete inventory require review; inspect path aliases and GUID identity beyond path overlap.

## 3. Select the minimum safe route

- **FAST_CANDIDATE:** non-overlapping narrow text/code/doc changes and clean native preview; confirm no semantic/dependency collision, validate affected code/tests, and satisfy safe-uvcs-merge. For an authorized same-repository branch merge, prefer native server-side merge-to shelf, inspect its exact resulting diff and provenance, and verify the result before applying. Do not switch/download/re-upload a full project just to calculate the merge. Documentation-only may avoid live Editor only if no Unity assets, build inputs or required tests are affected; disclose scope.
- **REVIEW:** any asset/meta/settings, overlapping paths or identities, moves/deletes, unknown identities, binary or generated content, or dirty contributor work. Use the safe skill and isolated review workspace where needed. Server-side shelf may still be useful only if native preview is clean and all resulting content is validated. For conflicts merge destination into source in a safe workspace, preserve both contributions, run UnityYAMLMerge for appropriate serialized assets when configured, then rerun preview. No blanket ours/theirs. Retest actual dependency closure and affected gameplay once per changed result.
- **BLOCKED:** stale or absent heads, incomplete inventory, failed preview, unresolved conflicts/locks, invalid manifest, or unsafe workspace. Stop and report concrete blocker; do not guess. Use safe skill for recovery and explicit conflict resolution, then regenerate the manifest.

A clean laptop needing latest checked-in content generally needs a normal update, not branch merge. A dirty laptop needs recovery plus reconciliation; never force-update. A Git-to-UVCS handoff is not a native branch merge: identify the last verified Git SHA <-> UVCS changeset mapping, diff both histories from that baseline, publish only reviewed changes to an authorized UVCS task branch, preserve laptop-only changes and metadata, then use the normal UVCS workflow. No automatic mirror, rsync --delete, or treating Git push as UVCS check-in.

## 4. Publish and verify exactly once

Prefer pinned source changeset and a server-side shelf for eligible branch integrations; review/validate exact shelf content, then use native no-destination-changes guard where supported. Re-read source/destination heads just before applying; invalidate affected evidence if they changed. Do not treat a read-then-direct-merge as an atomic head guard. If guarded shelf application cannot be established, use the safe reviewed workspace process; do not silently downgrade. Check resulting changeset, merge links, scope, clean/pending state and contributors. A successful remote merge does not mean a local workspace is synchronized. If a command times out, determine native operation/remote outcome before retrying; never kill another actor's process or launch duplicate check-in.

## 5. Measure and learn

Record elapsed seconds, exit/timeout, file counts and bytes when known for discovery/startup, status, heads/diff, preview, upload/checkin, server merge, update/download, dependency audit, Unity import/compile, QA, and queue wait. Keep wall-clock and phase times distinct; do not double count parallel work. Reuse verified inventories/QA only for matching inputs. Report observed bottleneck, exact source/base/destination/result, lane and why, evidence retained, untested scope and remaining pending work. Benchmark comparable routine integrations before claiming a speedup. See [benchmark plan](references/native-workflow.md#benchmark).
