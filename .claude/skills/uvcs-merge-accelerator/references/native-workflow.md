# Native workflow and research notes (2026-12-01)

Check `cm version` and installed `cm help <command>` first; capabilities vary. All examples use placeholders, in an independently verified Salinlahi UVCS context with authorization for mutations. Never execute examples verbatim on main. Repository-qualified specs are required if context is ambiguous. Prefer native machine-readable formats where available; capture exit status, stdout/stderr and elapsed time; avoid unbounded retries or GUI launches.

## Inventory and routing

- `cm workspace list`, `cm workspace info`, `cm status --header`, `cm status --head`: verify workspace and branch. Use bounded queries; a header is not a pending-work audit. Run full relevant status including controlled, changed, private, moved/deleted and ignored/cutignored as applicable; inspect merge links/conflict state and locks. A status filter is never evidence of cleanliness outside its scope.
- `cm diff cs:BASE cs:SOURCE --repositorypaths` and `cm diff cs:BASE cs:DEST --repositorypaths`: inspect both changeset trees, including adds/deletes/renames and item identity where available; choose the base from native contributor/merge preview, not minimum changeset number. Verify diff completeness and normalize paths; use structured format supported by installed CLI. Native merge preview is authoritative for merge topology, not the overlap script.
- `cm merge cs:SOURCE --to=br:/main --printcontributors`: preview only (no `--merge`); check installed syntax and actual base, source, destination, operations, conflicts. Resolve repository identity and locks. If preview lacks sufficient evidence, use safe workflow. `--no-dst-changes` is not a generic compare-and-swap flag: it requires the destination to be the common ancestor of the merge.
- For authorized eligible branch merges: `cm merge cs:SOURCE --to=br:/main --merge --shelve` creates a server-side merge shelf instead of a new main changeset (confirm support). Inspect shelf with native diff/metadata, verify it was created against pinned destination and retains merge traceability; validate its exact content in a safe isolated workspace if Unity validation required. `cm merge sh:SHELF --to=br:/main --merge --no-dst-changes -c="Reviewed integration"` applies only if destination has not diverged from shelf base. Verify remote changeset/link and scope. If source branch moved, do not silently include new work; replan or obtain approval for pinned scope. Do not apply if shelf provenance, evidence or guard cannot be verified. Server merge can still require manual resolution; use safe workflow rather than keep-source/destination flags.
- For a clean, verified branch workspace, `cm update` retrieves needed revisions. Do not switch/force/update through dirty work without safe recovery. Do not assume a merge-to updates any laptop workspace. Use native check-in for local source changes; inspect `cm help checkin` for explicit paths/stdin support and status flags. Include approved asset/meta pairs and native moves, not `--all` or `--private` blindly. Large new binaries still require upload. Do not modify client/server performance settings without measured evidence and approval.
- For semantic Unity merges, configure UnityYAMLMerge in the UVCS client (not merely Editor preferences), verify installed 6000.3.29f1 tool and fallback behavior, test on copies, preserve all authored contributions and GUIDs. Scene, prefab, material, .asset, packages/settings, localization and resources can have cross-file semantic conflicts even with no overlapping paths. Do not assume all YAML types are supported. The safe skill's closure/compile/behavior checks remain mandatory.
- For mixed Git and UVCS, keep a verified mapping in handoff/session records: Git SHA, UVCS repo/branch/changeset, included paths, exclusions, hashes and divergence. Compare real changes on both sides and stop on unknown mapping. No Git/UVCS merge ancestry is shared by default.

## Benchmark

Collect at least five comparable runs per lane before and after; label warm/cold workspace and network, changed counts, transfer bytes, conflict class, Unity version, validation scope, queue wait, and every phase's start/end/exit. Record median and worst observed (or p95 with a sufficiently large sample), distinguish source check-in from merge and receiving update. Include prep time so work is not merely displaced. Test on a disposable branch/shelf first with approval. Target a routine merge decision/remote application in under two minutes as an experiment, not an SLA; no numeric improvement claim until measured. Do not test on live main. Diagnose a hang by inspecting process ownership/state and logs without secrets, checking local help vs authenticated query latency, network path, server response and disk/import cost; avoid repeated blind retries. If outcome unknown, inspect native remote state before another mutation.

## Official references

- https://docs.unity.com/en-us/unity-version-control/uvcs-cli/merge
- https://docs.unity.com/en-us/unity-version-control/uvcs-cli/diff
- https://docs.unity.com/en-us/unity-version-control/uvcs-cli/checkin
- https://docs.unity.com/en-us/unity-version-control/uvcs-cli/workspacestatus
- https://docs.unity.com/en-us/unity-version-control/uvcs-cli/update
- https://docs.unity.com/en-us/unity-version-control/merging
- https://docs.unity.com/en-us/unity-version-control/uvcs-cli/mergerequest
- https://docs.unity.com/en-us/engine/6000.5/manual/get-started/project-configuration/version-control/smart-merge (verify 6.3-specific installed configuration)
