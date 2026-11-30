---
name: safe-merge
description: "Safely pull, merge, rebase and reconcile Git changes in Salinlahi Unity without losing teammates' commits, local edits, Unity scenes, asset references or .meta GUIDs. Use before main updates, branch merges, cherry-picks and conflict resolution."
---

# Safe merge for Salinlahi Unity (Git)

This adapts the original WattzUp safe merge discipline for Git. The source WattzUp skill used Plastic/UVCS; its archived copy in Tools/WattzUpLegacySkills is not executable guidance here.

## Before updating or integrating

1. Verify the exact Git root with git rev-parse --show-toplevel and the intended remote choco-mallow-pie/salinlahi-unity. Never confuse it with the Three.js salinlahi repository.
2. Inspect the current branch, origin/main HEAD and clean/dirty state including staged, modified and untracked files. Run python3 .agents/skills/safe-merge/scripts/preflight.py --repo . for a JSON report. Pass --fetch if you intend to refresh origin/main before inspecting. Fetch only updates remote refs, never local work.
3. If the working tree is dirty, protect all local work, including untracked files. Prefer a named feature branch and focused commit, or a reviewed patch/backup. Do not discard, silently stash, reset, or clean unrelated changes.
4. If HEAD is an ancestor of origin/main and the tree is clean, prefer git merge --ff-only origin/main. If local commits are ahead, preserve them. If histories diverge, review both contributors' histories and integrate on a dedicated branch/worktree; never force push or auto-rewrite a teammate's commits.
5. If the remote moved since inspection, refetch and re-evaluate. Never retry a rejected push by force.

## Unity file preservation and validation

- A Unity .meta file contains the GUID referenced by scenes, assets and prefabs. Preserve asset and .meta pairs for all added, moved and deleted assets. Avoid GUID duplication; do not arbitrarily regenerate metadata.
- Treat files ending in .unity, .prefab, .asset, .mat, .controller, .anim, plus ProjectSettings and Packages manifest and lock as high-impact.
- Never blindly accept ours/theirs for scene or prefab conflicts. Review serialized objects, new fields, material references, package versions and both contributors' intent. Use tested UnityYAMLMerge or the Unity Editor for complex changes rather than blindly editing open scenes.
- After merge, run git diff --check, inspect conflict markers, run unity projects verify ., check dependencies/compile with exact Unity 6000.3.29f1, and inspect affected scenes and UI with the Editor queue. A clean git merge does not prove a playable build.
- Preserve the existing separate WattzUp project and all local user assets.

## Completion and restrictions

- Record the before/after HEAD, integrated refs and whether all intended commits are reachable, plus the actual Unity verification executed and outstanding issues.
- Never run git reset --hard, git clean -fd, git push --force, unreviewed branch deletion or destructive cleanup as an automatic merge strategy.
- Only push to main with user authorization. If the current main has advanced, compare first; use a feature branch rather than overwriting it.
- This script is read-only by default. Its optional --fetch is the only Git write, and only refreshes the named remote-tracking reference.
