# WattzUp tools and demonstrated lessons

Resolve these paths against the project root. Read `AGENTS.md` for current behavior contracts and the installed Unity workflow-router skill for live command routing.

## Useful commands and files

- `cm status --header` identifies baseline/head; `cm status --xml --changed --controlledchanged` captures pending changes including move metadata. Read recent history with `cm find changeset` and `{changesetid}`, `{owner}`, `{comment}` format fields. Export revisions with `cm cat 'path#cs:NUMBER' --file=OUTPUT`.
- `cm shelve --all -c=COMMENT --summaryformat` creates a native recovery shelf. Check `cm help` for client-specific syntax; shelves are recovery, not check-ins. This command is deprecated in favor of `cm shelveset` on newer clients.
- Discover Unity with `unity pipeline list`. Select the actual project/PID, and inspect schemas using `unity command --query 'COMMAND' --json`. On the tested client, script execution uses `script run --file PATH --entry Type.Main`; `script eval` uses `--code`. Inspect nested script results, not just the CLI envelope.
- UnityYAMLMerge lives under the installed Editor's `Editor/Data/Tools`; discover the installed path rather than hardcoding a version.
- `Maintenance/Scheduling/VerifyWeeklyIntegration.cs` checks native weekly edits, overnight/all-day/empty weeks, callbacks, two-appliance restoration and legacy migration. Requires Play Mode, completed startup and two installed supported appliances.
- `Maintenance/Scheduling/VerifyScheduleViewport.cs` checks full-day resize handles. Run after a real scheduler open/close has initialized the view; its original restoration assumes a non-null provider.
- `Maintenance/Scheduling/VerifySchedulerContinue.cs` participates in a **real title/Continue test**, mutates submitted input and requires a valid checkpoint. Read it first and protect user saves. Do not run blindly as an ordinary compile check.
- `Tools/OfflineCompile/check.sh` offers source compilation while the Editor is busy. It does not replace the required Editor import/compile before Play.
- `Assets/Docs/MainMenu-Handoff.md`, `Assets/Docs/HouseholdScheduleUI-Handoff.md`, and `Assets/Docs/ActI-S04-S09-Integration.md` describe feature contracts.

## Nov 3 integration: cs120 + pending Kyle work + Andrew cs121 → cs122

What worked: save dirty Editor state through Unity, retain the earlier disk copy, create one native shelf and an external hash snapshot, export contributors, use UnityYAMLMerge on copies, verify the non-overlapping files and both scene contributors before repair, reopen the updated scene, run native tests sequentially, and restore protected save bytes. The initial merge preserved 7 local changed fields and 1,704 incoming changed fields/new objects.

What needed correction:

- A clean scene merge and compilation concealed omitted incoming materials/roof meshes. Loaded-renderer checks found them. Recovery invoked the small checked-in authoring routines, restored 182 material slots and two mesh bindings through Editor APIs, and verified those were the only differences from the automatic merge. Do not rerun full environment generators or retain guessed substitutions.
- The first runtime regression ran before appliances spawned; `isPlaying` was insufficient. The test passed after installed appliances existed. An inactive scheduler also had to be opened normally before the viewport fixture could safely restore its provider.
- Some hidden files reject Python `open('wb')` on Windows even after clearing read-only. Reading for backup works; for an explicitly authorized existing-file restore, open `r+b`, write and truncate, or use native file-copy operations that handle attributes. Do not broadly alter permissions.
- `JsonUtility` did not deserialize the ephemeral Pipeline script's helper type as expected. The already-installed Newtonsoft JSON parser worked. Use structured Pipeline arguments or installed serialization rather than adding a dependency.
- Native `cm move` requires controlled destination parent directories; add the intended parent first. If a note destination already exists, preserve/merge its content before moving.
- Generated TMP caches and unrelated PanelSettings changes were kept out of the feature check-in. Existing `clothes_001`/`bathroom_item_001` missing meshes/materials predated the merge and were disclosed.

No full Act I playthrough, physical input/audio check or new real Continue round trip was performed in this integration. Existing session verification is historical evidence, not a fresh test result.

## Nov 3 update: cs125 + pending Kyle work → Andrew cs126

- Text overlaps only: `Agent-Retrospectives.md` (three-way merge, all of cs126 verbatim plus two Kyle sections) and `unknown/nov-3.md`. The `unknown/nov-3.md` history was all Andrew (cs124/cs126), so it moved to `Andrew/nov-3.md` and Kyle's sections went to `Kyle/nov-3.md`. Generated TMP caches took incoming. Recovery: shelf sh:21 and an external snapshot.
- Pink after the update: 16 renderers (House Wall, Roof, both sofas, 10 battens, 2 rails) referenced 8 assets cs126 never added: `StudioGI/Materials/WZ_StudioGI_{ArtDirectedPlaster,MatteCeiling,TactileFloor,FabricSofa}.mat`, `StudioGI/WZ_ArtDirected_Plaster.png` and `LivingLookDev/WZ_LookDev_{SageBatten,IvoryTrim}.mat` and `LivingLookDev/WZ_SageWallPanel.mesh` (null MeshFilter, not pink). The empty `StudioGI/Materials` folder was committed; the files were not. `m_LightingDataAsset` (`fe74cc91…`) also points to a file that was never added (empty `Assets/Scenes/Household/` folder); it cannot be regenerated identically, so the author must check it in or rebake.
- Local GUID-preserving restore: the four Studio GI materials came from Andrew's `Docs/VisualRenaissance/MaterialLookDevBackup-20261103-141406` copies (the backup scene confirmed the same GUIDs per renderer). The texture and the two look-dev materials came from `WattzUpGIArtPass.MakePlaster` and `WattzUpLivingRoomLookDev.EnsureMaterial`. Pink went 18 → 2 (pre-existing `clothes_001`, `bathroom_item_001`); scene untouched. Restored files kept private pending Andrew's originals or user approval.
