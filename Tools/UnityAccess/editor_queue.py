"""Cooperative FIFO access to one project's Unity Editor, shared by agent threads."""

import argparse
from contextlib import contextmanager
import json
import math
from pathlib import Path
import sqlite3
import sys
import time
import uuid


ROOT = Path(__file__).resolve().parents[2]
WAIT_TTL = 600  # Abandoned waiting intents expire; ownership NEVER expires.


class QueueError(Exception):
    pass


class EditorQueue:
    def __init__(self, database):
        self.database = Path(database)

    @contextmanager
    def transaction(self):
        self.database.parent.mkdir(parents=True, exist_ok=True)
        db = sqlite3.connect(self.database, timeout=10, isolation_level=None)
        db.row_factory = sqlite3.Row
        try:
            db.execute("BEGIN IMMEDIATE")
            version = db.execute("PRAGMA user_version").fetchone()[0]
            if version not in (0, 1):
                raise QueueError(f"Unsupported queue schema {version}; do not delete the database.")
            db.execute("""CREATE TABLE IF NOT EXISTS requests (
                sequence INTEGER PRIMARY KEY AUTOINCREMENT,
                ticket TEXT NOT NULL UNIQUE,
                agent TEXT NOT NULL,
                intent TEXT NOT NULL,
                state TEXT NOT NULL CHECK (state IN ('waiting', 'owner')),
                requested_at REAL NOT NULL,
                touched_at REAL NOT NULL,
                expires_at REAL
            )""")
            db.execute("CREATE UNIQUE INDEX IF NOT EXISTS one_owner ON requests(state) WHERE state = 'owner'")
            db.execute("CREATE TABLE IF NOT EXISTS handoff (id INTEGER PRIMARY KEY CHECK (id = 1), data TEXT NOT NULL)")
            db.execute("PRAGMA user_version = 1")
            db.execute("DELETE FROM requests WHERE state = 'waiting' AND expires_at <= ?", (time.time(),))
            yield db
            db.commit()
        except BaseException:
            db.rollback()
            raise
        finally:
            db.close()

    @staticmethod
    def snapshot(db, ticket=None):
        now = time.time()
        rows = [dict(row) for row in db.execute("SELECT * FROM requests ORDER BY sequence")]
        owner = next((row for row in rows if row["state"] == "owner"), None)
        waiting = [row for row in rows if row["state"] == "waiting"]
        for position, row in enumerate(waiting, 1):
            row["position"] = position
        if owner:
            owner["seconds_since_check"] = max(0, round(now - owner["touched_at"], 1))
            owner["needs_attention"] = now - owner["touched_at"] >= WAIT_TTL
        handoff = db.execute("SELECT data FROM handoff WHERE id = 1").fetchone()
        own_row = next((row for row in rows if row["ticket"] == ticket), None)
        return {
            "ticket": ticket,
            "state": own_row["state"] if own_row else "absent",
            "owns_editor": bool(owner and owner["ticket"] == ticket),
            "yield_requested": bool(owner and owner["ticket"] == ticket and waiting),
            "owner": owner,
            "waiting": waiting,
            "last_handoff": json.loads(handoff[0]) if handoff else None,
        }

    @staticmethod
    def lookup(db, ticket):
        row = db.execute("SELECT * FROM requests WHERE ticket = ?", (ticket,)).fetchone()
        if row is None:
            raise QueueError("Ticket is absent or its waiting intent expired; request a new ticket.")
        return row

    def status(self):
        with self.transaction() as db:
            return self.snapshot(db)

    def request(self, agent, intent):
        agent, intent = agent.strip(), intent.strip()
        if not agent or not intent:
            raise QueueError("Agent and intent must be nonempty.")
        ticket, now = uuid.uuid4().hex, time.time()
        with self.transaction() as db:
            db.execute(
                "INSERT INTO requests (ticket, agent, intent, state, requested_at, touched_at, expires_at) "
                "VALUES (?, ?, ?, 'waiting', ?, ?, ?)",
                (ticket, agent, intent, now, now, now + WAIT_TTL),
            )
            return self.snapshot(db, ticket)

    def acquire(self, ticket):
        with self.transaction() as db:
            row = self.lookup(db, ticket)
            now = time.time()
            db.execute("UPDATE requests SET touched_at = ?, expires_at = ? WHERE ticket = ?",
                       (now, now + WAIT_TTL if row["state"] == "waiting" else None, ticket))
            first = db.execute("SELECT ticket FROM requests ORDER BY sequence LIMIT 1").fetchone()
            owner = db.execute("SELECT ticket FROM requests WHERE state = 'owner'").fetchone()
            if owner is None and first["ticket"] == ticket:
                db.execute("UPDATE requests SET state = 'owner', expires_at = NULL WHERE ticket = ?", (ticket,))
            return self.snapshot(db, ticket)

    def check(self, ticket):
        with self.transaction() as db:
            if self.lookup(db, ticket)["state"] != "owner":
                raise QueueError("This ticket does not own the Editor. Do not send Unity commands.")
            db.execute("UPDATE requests SET touched_at = ? WHERE ticket = ?", (time.time(), ticket))
            return self.snapshot(db, ticket)

    def cancel(self, ticket):
        with self.transaction() as db:
            row = db.execute("SELECT state FROM requests WHERE ticket = ?", (ticket,)).fetchone()
            if row and row["state"] == "owner":
                raise QueueError("Owners must release with a handoff note, not cancel.")
            db.execute("DELETE FROM requests WHERE ticket = ?", (ticket,))
            return self.snapshot(db, ticket)

    def release(self, ticket, note, *, recover=False):
        if not note.strip():
            raise QueueError("A handoff note is required.")
        with self.transaction() as db:
            row = self.lookup(db, ticket)
            if row["state"] != "owner":
                raise QueueError("This ticket does not own the Editor; use cancel for a waiting intent.")
            handoff = {"agent": row["agent"], "ticket": ticket, "note": note.strip(),
                       "released_at": time.time(), "recovered": recover}
            db.execute("INSERT OR REPLACE INTO handoff (id, data) VALUES (1, ?)", (json.dumps(handoff),))
            db.execute("DELETE FROM requests WHERE ticket = ?", (ticket,))
            return self.snapshot(db, ticket)


def bounded_wait(value):
    seconds = float(value)
    if not math.isfinite(seconds) or not 0 <= seconds <= 30:
        raise argparse.ArgumentTypeError("Wait must be between 0 and 30 seconds.")
    return seconds


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=ROOT, help="Unity project root; defaults to this script's project")
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("status", help="Show owner, FIFO waiters, and last handoff")
    request = commands.add_parser("request", help="Register an intent; this does not grant ownership")
    request.add_argument("--agent", required=True, help="Distinct thread/task label")
    request.add_argument("--intent", required=True, help="Next bounded Unity work period")
    for name in ("acquire", "check", "cancel", "release", "recover"):
        command = commands.add_parser(name)
        command.add_argument("--ticket", required=True)
        if name == "acquire":
            command.add_argument("--wait", type=bounded_wait, default=0, help="Seconds to poll; leaves a waiting ticket queued")
        if name in ("release", "recover"):
            command.add_argument("--note", required=True, help="Editor PID/scene/state, completed jobs and save restoration")
        if name == "recover":
            command.add_argument("--confirm-idle", action="store_true", required=True,
                                 help="Assert the former owner stopped and the Editor/jobs/saves are safe to hand over")
    args = parser.parse_args(argv)
    try:
        project = args.project.resolve()
        if not (project / "ProjectSettings/ProjectVersion.txt").is_file():
            raise QueueError(f"Not a Unity project: {project}")
        queue = EditorQueue(project / "UserSettings/AgentUnity/queue.sqlite3")
        if args.command == "status":
            result = queue.status()
        elif args.command == "request":
            result = queue.request(args.agent, args.intent)
        elif args.command == "acquire":
            deadline = time.monotonic() + args.wait
            while True:
                result = queue.acquire(args.ticket)
                if result["owns_editor"] or time.monotonic() >= deadline:
                    break
                time.sleep(min(1, max(0, deadline - time.monotonic())))
        elif args.command == "check":
            result = queue.check(args.ticket)
        elif args.command == "cancel":
            result = queue.cancel(args.ticket)
        else:
            result = queue.release(args.ticket, args.note, recover=args.command == "recover")
        result["database"] = str(queue.database)
        print(json.dumps(result, indent=2))
        return 2 if args.command == "acquire" and not result["owns_editor"] else 0
    except (QueueError, sqlite3.Error, OSError) as error:
        print(json.dumps({"error": str(error), "owns_editor": False}), file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
