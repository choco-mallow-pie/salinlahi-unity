---
name: safe-uvcs-merge
description: "Safely check in, synchronize and merge Salinlahi Unity content with Unity Version Control (Plastic SCM/UVCS). Use inside the Salinlahi UVCS workspace for incoming changes, merge reconciliation, scene/prefab/asset reference closure and safe remote check-ins."
---

# Safe UVCS merge for Salinlahi Unity

This is the Salinlahi adaptation of the UVCS safety workflow used in WattzUp. Follow AGENTS.md. This skill is **active only when the current directory belongs to a verified Salinlahi UVCS workspace** (it has a .plastic workspace and cm workspace info reports the expected Salinlahi repository in the intended Choco Mallow Pie Unity organization). Never issue UVCS commands in the separate Git source checkout, and never operate against WattzUp.

## Preflight and ownership

1. Run cm version, cm workspace list and cm workspace info in the current directory. Confirm the correct repository and organization; do not assume a similarly named GitHub organization is the UVCS server.
2. Read the current selector, branch and checked-in changeset. Run cm status (read-only). Inspect changed, added, removed, moved, ignored and private items, including unexpected generated files.
3. Compare current workspace changes with pending incoming changes before performing cm update, cm checkin, cm merge or cm switch. Do not update or switch across uncommitted user work. Protect modifications and untracked files, including separate screenshots/notes and Unity assets that may not be added yet.
4. For an incoming merge, identify both contributor changesets, files and intent. Use an isolated review workspace for high-risk scenes or conflicting assets. Do not automatically choose one side or discard local revisions.
5. Use Tools/UnityAccess/editor_queue.py within the active Unity project to coordinate any live Editor inspection, compile, scene save or screenshot. Do not run commands against a live Editor without owning its ticket.

## Unity-specific reference closure

- For every changed scene, prefab, material, ScriptableObject, animation, texture, shader or package setting, inspect the associated .meta GUID and referenced resources. Use the imported original helper scripts in this skill's scripts directory only when their options and project scope are verified.
- Keep YAML serialized object IDs and GUID references stable. Never blindly copy another scene without its dependency assets and metadata, or auto-select "theirs" / "ours" for binary/scene conflicts.
- Exclude Library, Temp, Obj, Build, Builds, UserSettings, Logs, .git, .plastic internal state, credentials and python caches. Both the exported UVCS workspace and the Git checkout should have project-appropriate ignore files.
- For changes to Assets/_Salinlahi, inspect concrete missing references and test the scene in Unity **6000.3.29f1** after resolving conflicts.
- Save affected scenes in Edit Mode and verify a fresh compilation/import. When visual content changes, capture screenshots and post a substantive milestone via discord-webhook (without secrets or unnecessary pings).

## Publish or merge

- Before initial cm checkin, verify workspace/repository organization and ignore rules, and review the add list. Include .agents, .claude, .commandcode, AGENTS.md, Tools, Assets, Packages, ProjectSettings, Docs and README, not generated assets or .git.
- Check in the narrowest correct set of files with a meaningful message. If there is existing UVCS history, merge/update instead of replacing or deleting the remote repository.
- After checkin, verify cm status clean and inspect cm history/new changeset on the expected remote. Do not assert laptop synchronization until that changeset is accessible in Unity Version Control.
- Report workspace, repo, branch, changeset, actual validation performed and any unresolved assets. Never confuse a successful GitHub push with a UVCS checkin.
- Do not use cm undo, cm rm, cm repo delete, cm workspace delete or forceful merge scripts as a shortcut to a clean state.

## Original reference

The original WattzUp files remain at Tools/WattzUpLegacySkills/safe-uvcs-merge as history and examples. Those files use WattzUp-specific scenes/asset paths; only this adapted entrypoint and validated helper commands apply to Salinlahi.
