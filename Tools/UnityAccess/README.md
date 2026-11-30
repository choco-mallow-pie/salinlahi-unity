# Shared Unity access

Agents in separate conversations share a FIFO queue in `UserSettings/AgentUnity/queue.sqlite3`. SQLite transactions serialize requests across processes. The Rust and Python clients use the same database and may run together; they preserve the same ticket, JSON, exit-code and recovery contract. `UserSettings` is already excluded from UVCS, is outside Unity's asset import, and survives Editor restarts. No service, Unity package, extra Editor or model invocation is needed.

This is a **cooperative reservation protocol** for an entire edit/compile/test sequence, shared by Pipeline and AnkleBreaker users. It does not intercept direct MCP/CLI commands or a person's Editor input. `AGENTS.md` and the shared Unity router require participating agents to acquire ownership first. Existing conversations must reload those instructions before they participate. The bridge's per-call queue remains useful inside the reservation.

## Agent flow

Use the project root as the working directory. Register only when ready for a short Unity work period. Choose a distinct thread/task label and keep the returned `ticket` in that conversation; labels are descriptive, tickets identify reservations.

On Windows, use the compiled Rust executable only when it is known to match the current Rust source and lockfile. After a checkout/update or source/lockfile change, rebuild it once before choosing it; an existing ignored executable can be stale:

```powershell
cargo build --release --locked --manifest-path Tools/UnityAccess/rust/Cargo.toml --target-dir UserSettings/AgentUnity/rust-target -j 1
```

The target is local and ignored; the Cargo source and lockfile are shared. If Rust or a known-current executable is unavailable, use `python Tools/UnityAccess/editor_queue.py` in place of the executable in each command below. This requires no build or installation. The clients share the same database and neither transfers or resets ownership. A Rust error must fail closed; do not retry with Python to bypass an error. A successful build establishes provenance only for the source and lockfile present at build time; repeat it after either changes.

The current Rust client emits ASCII-escaped JSON and diagnostics, matching the Python client's handling of non-ASCII text. Older Rust binaries may emit raw UTF-8, so Python wrappers should still use `encoding="utf-8"` with `subprocess.run(..., text=True)`. If output cannot be decoded, the operation may already have committed; inspect the queue state before deciding what happened, and do not retry or recover an owner automatically.

```powershell
& './UserSettings/AgentUnity/rust-target/release/editor-queue.exe' status
& './UserSettings/AgentUnity/rust-target/release/editor-queue.exe' request --agent "thread-abc/scheduler" --intent "Compile scheduler edits and capture the saved layout"
& './UserSettings/AgentUnity/rust-target/release/editor-queue.exe' acquire --ticket TICKET_FROM_REQUEST --wait 30
```

`request` only queues; it never grants access. Proceed only after `acquire` returns **`owns_editor: true`**. Exit 0 indicates success and exit 1 indicates failure. Treat exit 2 from `acquire` as waiting only when stdout contains valid JSON for the same ticket with `state: "waiting"` and `owns_editor: false`; argument-parse errors can also exit 2 and emit text on stderr. Missing or invalid waiting JSON is a failure, not permission to proceed. A wait timeout leaves the ticket queued; reuse that same ticket on the next `acquire`. Keep tool waits at 30 seconds or less so the conversation can respond. While queued, do independent offline work; call `acquire` at least every few minutes to keep the waiting intent alive. If the Unity step is no longer ready, cancel it rather than holding up the line.

```powershell
& './UserSettings/AgentUnity/rust-target/release/editor-queue.exe' check --ticket TICKET_FROM_REQUEST
```

Each command is self-contained: separate agent shell tool calls do not share PowerShell variables. Substitute the actual returned ticket in every call. For Bash, the same flow using the Python fallback is:

```sh
python Tools/UnityAccess/editor_queue.py request --agent 'thread-abc/scheduler' --intent 'Next bounded Unity step'
python Tools/UnityAccess/editor_queue.py acquire --ticket TICKET_FROM_REQUEST --wait 30
python Tools/UnityAccess/editor_queue.py check --ticket TICKET_FROM_REQUEST
python Tools/UnityAccess/editor_queue.py release --ticket TICKET_FROM_REQUEST --note 'PID and scene; saved in Edit Mode; jobs finished; test data restored'
```

Use `python3` if that is the installed command. Quote paths containing spaces. From outside the project root, pass `--project "<project root>"` before the subcommand and use an absolute path to the client. Treat labels and notes as data: quote them for the active shell or pass an argument list with `shell=False` from Python; do not forward arbitrary text through a `.cmd` wrapper or interpolate it into shell code.

Check immediately before each Unity command or sequential batch, and inspect `yield_requested`. Read `last_handoff`, discover/pin the real Editor PID through the normal router, and inspect the actual scene, play/dirty state and pending jobs before editing. `check` fails unless this ticket owns the Editor; do not issue the dependent command if it fails. Discovery that only lists instances/processes or schemas can run without ownership; live scene/status/console reads, captures, refreshes, Play/tests and mutations require it.

Keep ownership throughout a reload, outstanding async job, Play/test journey and protected-save restoration. A transport timeout does not end the underlying Unity operation. End the current bounded sequence at its first safe stopping point when others are waiting. Before handing over, finish/poll all submitted jobs, leave Edit Mode with your scene changes saved, restore test data and record any remaining issue. Never discard another person's dirty changes to satisfy a handoff.

```powershell
& './UserSettings/AgentUnity/rust-target/release/editor-queue.exe' release --ticket TICKET_FROM_REQUEST --note "PID 1234; Household saved in Edit Mode; compile finished; no pending jobs; test saves restored. Next step is offline image work."
```

Release deletes the owner's intent. The first remaining waiter can acquire; it must explicitly do so before using Unity. Release before code writing, artwork generation, analysis, long downloads or waiting for user feedback. Request a **new** ticket later, at the back of the queue. Do not keep ownership for the whole conversation.

If a queued step is deferred or the conversation ends before acquiring:

```powershell
& './UserSettings/AgentUnity/rust-target/release/editor-queue.exe' cancel --ticket TICKET_FROM_REQUEST
```

Cancel removes only that waiting intent and is safe to repeat. It refuses an owned ticket; owners use `release` with a note. Always release or cancel before a final response. Do not register several tickets for one thread's same pending Unity step.

## Abandoned requests and recovery

Waiting intents expire after ten minutes without `acquire`. An expired ticket must request again at the back; it cannot resurrect its old position. Current owners **never expire automatically**: a long compile, slow host or disconnected tool is not proof the Editor is safe. `needs_attention` flags an owner that has not checked in for ten minutes, without granting someone else ownership.

For a stopped conversation, first establish that its owner has actually stopped, all Editor jobs have finished, and scene/save state is safe. If that cannot be established, keep the reservation and resolve it with the owning thread/user. Only then use the exact ticket currently shown by `status`:

```powershell
& './UserSettings/AgentUnity/rust-target/release/editor-queue.exe' recover --ticket EXACT_STOPPED_OWNER_TICKET --confirm-idle --note "Former thread ended; PID 1234 is idle in Edit Mode; scene saved, jobs finished and protected saves restored."
```

Recovery is a deliberate acknowledgement, not an Editor probe. It records the recovery in `last_handoff` and removes that exact owner atomically. A changed owner or wrong ticket is rejected. Never recover just because the heartbeat is old, delete/reset the database, or release another live owner's ticket. A queue/storage/schema failure means no access; inspect it rather than treating it as an empty queue. This protocol coordinates threads on this one local workspace; separate workspace copies or machines do not share it.

## Verification

```powershell
python -B Tools/UnityAccess/test_editor_queue.py
python -B Tools/UnityAccess/test_editor_queue_rust.py
```

The checks use temporary Unity-project directories outside the workspace, including competing Python and Rust processes. They exercise FIFO order, one owner under contention, release/requeue, cancel/expiry, stale-owner retention, exact-ticket recovery, CLI wait/check failures, unknown schemas and handoff persistence. They do not launch or mutate Unity.

Close test SQLite connections before temporary-directory cleanup on Windows: a `sqlite3` connection context manager commits or rolls back, but does not close the connection.

To compare implementations on disposable queues with 0, 100 and 1,000 waiting tickets plus bounded concurrent requests:

```powershell
python -B Tools/UnityAccess/benchmark_editor_queue.py
python -B Tools/UnityAccess/benchmark_editor_queue.py --exe UserSettings/AgentUnity/rust-target/release/editor-queue.exe
```

The benchmark includes process startup and does not touch the live queue. It caps concurrency at four processes for this machine.

Queue size depends on active owners and waiters, not the number of project files. Completed or cancelled requests are removed, and only the latest handoff is retained.
