---
name: safe-uvcs-merge
description: Safely integrate pending workspace work with UVCS/Plastic changesets, preserve Unity scene and asset changes, verify both contributors, and organize session changelogs by changeset owner. Use for merge/update requests in UVCS projects, especially WattzUp; check-in requires user authorization.
---

# Safe UVCS merge

Deliver the combined features, recoverable local work, evidence of preservation, and correctly attributed session notes. A conflict-free merge or successful compile alone does not establish feature preservation.

Use the shared `unity-workflow-router` for live Editor operations, `unity-debug` for fresh runtime evidence and `verification-before-completion` for the final preservation claim. Keep merge-specific recovery/owner mapping here and load only task-relevant references. The canonical copy is `.agents/skills/safe-uvcs-merge`; sync all clients with `python Tools/AgentSkills/manage.py --sync` after changes. These checks do not authorize a check-in.

## Fast path for routine updates

- Batch the read-only inventory: workspace/head, pending status, incoming diff, owners, Editor state and recovery setup. Read detailed references only when a matching conflict or failure occurs. Scope verification to the actual overlapping features; reuse valid pre-merge evidence for untouched local files and do not repeat passing tests without a relevant change.
- Before updating, identify overlapping generated TMP font caches. If they are outside the requested work, verify the snapshot and shelf, then use native `cm undo` on only those exact cache files so the update can take the coherent incoming assets. Avoid opening their huge serialized atlas diffs in the merge tool.
- If the incoming diff and pending work do not touch the open scene or its dependencies, leave it open and skip scene-specific baseline, reload and pink scan. If they do, capture the baseline once and reopen after update. Run the closure gate only on scenes, prefabs and materials selected for check-in; investigate incoming-scene findings separately.
- Prepare both contributors and recovery once, then use one native update. For a text conflict, inspect the merge tool result first: it may already contain both additions even when it asks for resolution. Confirm both contributions and mark the actual conflict resolved; build a separate three-way result only when necessary. Do not close or bypass the active merge tool. Check the active incoming merge as well as the workspace header before declaring it clear.
- Do not run a full gameplay tour, fresh captures, repeated compilation, broad GUID scans or unrelated cleanup for a text-only update. Add targeted checks for actual scene, code, reference or behavior overlaps; disclose untested paths. Batch necessary Editor work in one refresh and run checks sequentially.

## Establish contributors and recovery

- Read project instructions and the requested session notes. Use CodeGraph for structural code questions when available. Detect `.plastic` and inspect `cm status`; do not assume Git. `git merge-file` can still merge exported text without a Git repository.
- Read recent UVCS changeset owners/comments and compare the workspace baseline with the intended incoming revision. Distinguish already-integrated changesets from genuinely incoming work. Inventory changed, moved, added, deleted and relevant private files; notes may describe work that is still uncommitted.
- Before Unity scene operations, use the available Unity workflow router and discover the actual Editor/connection. Capture play state, active scene and dirty state. Back up the disk scene first, then save authorized Edit Mode scene changes through the Editor and snapshot again. Preserve both versions. Do not save a Play Mode scene over authored content.
- Create an external, immutable file snapshot with hashes and a native recovery shelf. Record their paths/IDs. Include relevant private scripts/notes explicitly. The helper below records pending paths and move metadata; it does not recover unsaved Editor memory or automatically include every private file.
- Protect named gameplay save files before Play tests, including backups and initial nonexistence. Restore only protected files afterward, remove only newly created protected test files, and compare bytes. Avoid mirroring/deleting a whole persistent-data directory, which also contains live Unity analytics.
- When the open scene or its dependencies are affected, record a **pink baseline** before updating: run the Unity pink scan (section below) and keep the count. Pink found after the update is then clearly new.
- Recheck snapshot hashes immediately before clearing pending state. If files changed, capture the new contributor and reconcile it; do not overwrite concurrent work.

## Combine work

Compare the incoming paths with pending paths before updating. Plan the overlapping text resolution from base/incoming/local copies, and preserve the resolved bytes and encoding. On a branch workspace with pending changes, use `cm update --ignorechanges` after recovery checks; specifying `--changeset` switches the selector and can reject pending work. Confirm the target/head first. Keep the native merge operation open until its conflicts are resolved; do not kill its merge dialog as a shortcut. If interrupted, inspect the incoming-changes state and finish the specific resolved conflict through UVCS before check-in. Never clear all conflicts or alter `.plastic` metadata to bypass them.

Use a native pending-change update when it is reliable and supports the intended preservation. Otherwise, after the shelf and file snapshot are verified, temporarily clear controlled pending state, update to the target changeset, then restore local work with explicit resolutions for overlaps. Account for moves/additions as well as bytes. Do not clear work that has not been captured. Avoid repeated shelf/undo cycles and do not change global UVCS settings to force a merge.

For overlapping Unity scenes/prefabs, export base, incoming and local revisions. Use the installed Editor's `UnityYAMLMerge` on copies first:

```text
UnityYAMLMerge merge -h --fallback none -o conflicts.txt BASE INCOMING LOCAL MERGED
```

Check the exit code and conflict report. Resolve overlapping authored properties using both feature contracts, never blanket source/destination selection. Compare Unity YAML documents by fileID and parsed properties; YAML line order is not identity. Lists modified on both sides may legitimately combine, so investigate differences instead of treating every unequal list as lost work.

Do not hand-edit scene/prefab/asset YAML while the Editor is open. Native merge tools are appropriate for integration; use Editor APIs for subsequent reference repairs. Move the Editor to a temporary empty scene before replacing the active scene on disk, then refresh and reopen the merged scene before Play or save. Never save stale in-memory scene state after `cm update`.

For text conflicts, retain distinct additions from both sides and remove conflict markers. Treat generated TMP font atlases as coherent caches: merging glyph tables and atlas bytes independently can corrupt them. Preserve both originals; choose a coherent cache or regenerate through Unity after confirming authored font configuration is retained. Exclude unrelated caches/configuration from a requested check-in and report what remains pending.

## Verify preservation and assets

- Hash-compare non-overlapping local files to the snapshot. For overlapping files, record explicit resolutions and verify required behavior from each contributor. Keep an inventory of the feature groups in the session notes; do not redesign them during integration.
- Verify incoming additions/edits remain present too. Compare changed scene properties from both contributors against the automatic merge **before repairs**; afterward compare repairs against that result so intentional reference repairs are distinguishable from lost changes.
- Scan duplicate `.meta` GUID ownership and referenced GUID candidates. A GUID absent from `Assets` can belong to a package/built-in asset; inspect it before declaring it broken. Batch closure references in one invocation; the check-in gate applies to the changed scenes, prefabs and materials being checked in. Report incoming-scene dependency findings separately when that scene is not part of the check-in. Check loaded renderers, meshes, missing scripts, prefab references and build scene order through Unity. A clean merge can import already-broken incoming references.
- Before check-in, inspect private resources loaded by runtime paths such as `Resources.Load`; GUID-based closure cannot find those dependencies. Include intended assets and their `.meta` files.
- Recover omitted assets from checked-in source assets/authoring routines when evidence identifies the intended result. Invoke the small asset creation routine, not an entire environment generation pass. Use Editor APIs to rebind only affected references. Confirm no unrelated objects/transforms/gameplay properties changed. If intent cannot be recovered, report the concrete missing dependency rather than silently substituting an approximation.
- Batch source edits, refresh/compile once and await completion/domain reload. Do not equate a Pipeline envelope's `success` with nested script success; inspect the script result/diagnostics as well. Recheck live play/scene state after reload.
- Run bounded checks appropriate to the overlap, sequentially for shared UI/scenes/saves. Wait for real readiness (e.g. identified installed appliances), not just `isPlaying`, before invoking runtime regressions. Classify harness/startup failures separately from gameplay defects. After two failures with the same automation cause, change approach.
- Restore protected saves and leave the requested saved scene open in Edit Mode. Reopen from disk if tests dirtied the Editor scene. Separate pre-existing defects from regressions and state untested feature paths honestly.

## Shaders and materials (pink after a merge)

Pink/magenta after an update has had one cause in this project so far: a changeset carried a scene or prefab that references new materials, textures or meshes, but those asset files or their `.meta` files stayed **private** on the author's PC. Unity then sees unknown GUIDs. In URP, a null material renders magenta, the same colour as a broken shader. Backups under `Docs/` do not help Unity: they are outside `Assets` and usually lack `.meta` files.

**Prevent (whoever checks in):**
- Run `merge_audit.py closure --root . --reference <each changed or added .unity/.prefab/.mat>` before every check-in that touches scenes, prefabs or materials. It must print no `missing` and no `private` entries. Package GUIDs resolve through `Packages/` and `Library/PackageCache`, so anything listed is real.
- Assets made by Editor tools (`AssetDatabase.CreateAsset`, generated PNGs) are private until added. `cm add` each new asset **and** its `.meta`, then rerun `closure`.

**Detect (whoever updates):**
- After the update, one refresh and reopening the scene from disk, run the pink scan below and compare with the baseline. Then run `closure` on the scene: `missing` lists each absent GUID with its property (`m_Materials`, `m_Mesh`, `m_Shader`...).
- Map a missing GUID to its intended file before fixing anything. `scripts/scene_materials.py PROJECT CURRENT.unity OLDER.unity "House Wall" ...` prints renderer → material GUID → file (or MISSING) for the current scene, the previous revision (`cm cat 'Assets/Scenes/X.unity#cs:N' --file=...`) and any author backup scene. Then read the author's authoring script, which shows the renderer → file mapping.

**Fix (fast and safe, in this order):**
1. Ask the originating author to check in the missing files with their `.meta`, and send them the `closure` output. That is the only exact fix.
2. To unblock locally meanwhile, restore the same identity without touching the scene:
   - From an author backup inside the repo (`Docs/**/…Backup…/Assets/...`), copy the file to its original `Assets` path with a new `.meta` carrying the GUID the scene expects (materials: `NativeFormatImporter`, `mainObjectFileID: 2100000`).
   - From a deterministic, checked-in authoring routine, invoke only the small asset function by reflection (e.g. `MakePlaster`, `EnsureMaterial`). Copy the result and its Unity-written `.meta` to the scratchpad, change only the GUID, delete the generated copy with `AssetDatabase.DeleteAsset`, put the staged pair in place and refresh once. For procedural meshes, create the `Mesh` data directly with `AssetDatabase.CreateAsset`; Unity does not allow `NewPreviewScene` to become the active scene. Never rerun a whole art/lighting pass: those also change lights, ambient and saved scenes.
3. Run the pink scan again; it must return to the baseline. Keep restored copies **private** and out of your check-in unless the user authorizes it: they are the teammate's assets, and committing them creates add/add conflicts with the author's originals. Delete them before updating to the author's fix.

Even an uncommitted `cm add` of a recovery copy can produce an evil-twin conflict when the author's original arrives. After a verified snapshot/shelf, undo that local add and remove only the captured recovery file/meta pair before updating. Matching Unity GUIDs do not make the two UVCS item identities equal; do not keep a renamed duplicate with the same GUID.
- Do not rebind renderers to substitute materials, hand-edit scene YAML, or "fix" pink by changing shaders or the render pipeline.

Pink scan (`script eval`, Edit Mode, open scene):

```csharp
var bad = new System.Collections.Generic.List<string>(); int missing = 0;
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    foreach (var m in r.sharedMaterials)
        if (m == null || m.shader == null || !m.shader.isSupported || m.shader.name == "Hidden/InternalErrorShader") { bad.Add(r.name); break; }
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    foreach (var c in t.GetComponents<UnityEngine.Component>()) if (c == null) missing++;
return "pink=" + bad.Count + " [" + string.Join("; ", bad) + "] missingScripts=" + missing;
```

## Session note ownership

For your own session, follow the author resolution and canonical account-to-folder mapping in the project `AGENTS.md`: explicit or confirmed attribution first, otherwise the read-only `cm whoami`. Append to `Docs/Sessions/<Author>/<date>.md`; use `unknown` only when the author cannot be established. Preserve concurrent additions.

## Clean up changelog ownership

During integration, inspect `Docs/Sessions/unknown/<date>.md` and other notes brought by the changesets. Use the author of the **originating changeset**, not the person currently merging, and the owner mapping in `AGENTS.md` to place notes in `Docs/Sessions/<Author>/<date>.md`:

The user's explicit attribution overrides inferred ownership. Unknown owners stay unresolved until evidence or user guidance identifies them; never guess. Trace the note's history/exported source when a later merge changeset contains someone else's note. For a consolidated note, keep the original content recoverable, preserve section provenance and split only when attribution is supported. Do not attribute an entire mixed note solely to its latest committer.

If the destination exists, combine distinct sections without erasing either note. Hash-check the content after a pure rename. Use native `cm move` for tracked notes when the destination is free, adding destination parent directories first. If both notes are already tracked, merge into the destination, verify the source's distinct content survives, then remove the old path through UVCS; its history remains in the repository. Review the resulting move/add/delete diff. Do not rename or rewrite every historical note outside the merge scope. Apply the same owner mapping to the merger's new session entry using its known author.

## Finish and share

Append a concise session note with outcome, recovery location and verification limits, and record a durable lesson only when the work demonstrates one. If check-in is authorized, enumerate intended paths explicitly; exclude recovery exports, QA captures, personal skills and unrelated settings. Check changeset head again before check-in. Use a comments file or structured argument for multiline text; avoid shell interpolation. Verify the resulting changeset and remaining status. Do not invent a version bump or publish a release.

## Helpers and local references

Use [scripts/merge_audit.py](scripts/merge_audit.py) for a read-only UVCS snapshot/hash check and Unity GUID audit. It uses Python's standard library and the installed `cm` client; no package install is needed. Commands:

```text
python scripts/merge_audit.py snapshot --root PROJECT --backup EXTERNAL_NEW_FOLDER --include Docs/Sessions/unknown/nov-3.md
python scripts/merge_audit.py check --root PROJECT --backup EXTERNAL_NEW_FOLDER
python scripts/merge_audit.py guids --root PROJECT --reference Assets/Scenes/Household.unity
python scripts/merge_audit.py closure --root PROJECT --reference Assets/Scenes/Household.unity
```

Run from this skill directory or use the script's full path. `snapshot` refuses an existing backup directory or a backup inside the workspace. `check` exits nonzero for changed/missing captured files. GUID audit flags duplicates; unresolved reference candidates require Editor/package investigation and do not alone fail the command. `closure` resolves package GUIDs too, and exits nonzero when a referenced asset is missing or still private (`--no-cm` skips the private check). It scans every `.meta`, so allow a few minutes on this project. These helpers neither merge nor clear/check in work.

For WattzUp-specific commands, regressions and this merge's lessons, read [references/wattzup.md](references/wattzup.md).
