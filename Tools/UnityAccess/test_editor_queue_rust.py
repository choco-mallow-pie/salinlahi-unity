"""Exercise Python and Rust clients together against disposable queue databases."""

from contextlib import closing
import json
import os
from pathlib import Path
import sqlite3
import subprocess
import sys
import tempfile
import time
import unittest


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
RUST = Path(os.environ.get("WATTZUP_QUEUE_EXE", ROOT / "UserSettings/AgentUnity/rust-target/release/editor-queue.exe"))
PYTHON = [sys.executable, "-B", str(HERE / "editor_queue.py")]


class MixedQueueChecks(unittest.TestCase):
    def setUp(self):
        if not RUST.is_file():
            self.fail(f"Build the Rust queue first: {RUST}")
        self.scratch = tempfile.TemporaryDirectory(prefix="wattzup-mixed-queue-")
        self.addCleanup(self.scratch.cleanup)
        self.project = Path(self.scratch.name)
        (self.project / "ProjectSettings").mkdir()
        (self.project / "ProjectSettings/ProjectVersion.txt").write_text("test fixture", encoding="utf-8")
        self.database = self.project / "UserSettings/AgentUnity/queue.sqlite3"

    def command(self, client, *args):
        return [*(PYTHON if client == "python" else [str(RUST)]), "--project", str(self.project), *args]

    def cli(self, client, *args, code=0):
        result = subprocess.run(self.command(client, *args), capture_output=True, text=True,
                                encoding="utf-8", timeout=20)
        self.assertEqual(result.returncode, code, (client, args, result.stdout, result.stderr))
        return json.loads(result.stdout if code in (0, 2) else result.stderr)

    def request(self, client, label):
        result = self.cli(client, "request", "--agent", label, "--intent", f"Verify {label}")
        self.assertEqual(result["state"], "waiting")
        self.assertFalse(result["owns_editor"])
        return result["ticket"]

    def test_mixed_fifo_and_handoff(self):
        a = self.request("rust", "家 & friends")
        b = self.request("python", "second")
        c = self.request("rust", "third")
        self.assertEqual(len(a), 32)
        self.assertFalse(self.cli("rust", "acquire", "--ticket", c, code=2)["owns_editor"])
        self.assertTrue(self.cli("python", "acquire", "--ticket", a)["owns_editor"])
        snapshot = self.cli("rust", "check", "--ticket", a)
        self.assertTrue(snapshot["yield_requested"])
        self.assertEqual(snapshot["owner"]["agent"], "家 & friends")
        self.assertEqual([row["position"] for row in snapshot["waiting"]], [1, 2])
        self.cli("python", "release", "--ticket", a, "--note", "Saved; jobs complete")
        again = self.request("rust", "first again")
        result = self.cli("rust", "acquire", "--ticket", b)
        self.assertEqual(result["last_handoff"]["ticket"], a)
        self.assertFalse(result["last_handoff"]["recovered"])
        self.assertEqual([row["ticket"] for row in result["waiting"]], [c, again])
        self.assertEqual(result["database"], str(self.database))
        self.cli("rust", "check", "--ticket", a, code=1)

    def test_ascii_json_for_default_windows_consumers_and_committed_handoff(self):
        # The Unicode project path appears in every successful snapshot.
        self.project = self.project / "家😀"
        (self.project / "ProjectSettings").mkdir(parents=True)
        (self.project / "ProjectSettings/ProjectVersion.txt").write_text("fixture", encoding="utf-8")
        self.database = self.project / "UserSettings/AgentUnity/queue.sqlite3"

        def default_cli(client, *args, code=0):
            result = subprocess.run(self.command(client, *args), capture_output=True, text=True, timeout=20)
            self.assertEqual(result.returncode, code, (result.stdout, result.stderr))
            payload = result.stdout if code in (0, 2) else result.stderr
            self.assertIsNotNone(payload)
            payload.encode("ascii")
            # ASCII also round-trips under Windows' legacy default decoder.
            self.assertEqual(payload.encode("ascii").decode("cp1252"), payload)
            return json.loads(payload), payload

        label = '老😀\x7f "slash\\line\nnext'
        request, raw = default_cli("python", "request", "--agent", label, "--intent", "仕事😀")
        owner = request["ticket"]
        acquired, raw = default_cli("rust", "acquire", "--ticket", owner)
        self.assertTrue(acquired["owns_editor"])
        self.assertEqual(acquired["owner"]["agent"], label.strip())
        for escape in (r"\u8001", r"\ud83d\ude00", r"\u007f"):
            self.assertIn(escape, raw)
        with closing(sqlite3.connect(self.database)) as db:
            self.assertEqual(db.execute("SELECT state FROM requests WHERE ticket = ?", (owner,)).fetchone(), ("owner",))

        waiter, _ = default_cli("rust", "request", "--agent", "次😀", "--intent", "待つ")
        note = '保存😀 "done" \\ path'
        released, _ = default_cli("rust", "release", "--ticket", owner, "--note", note)
        self.assertEqual(released["last_handoff"]["note"], note)
        python_state, _ = default_cli("python", "acquire", "--ticket", waiter["ticket"])
        self.assertTrue(python_state["owns_editor"])
        self.assertEqual(python_state["last_handoff"]["note"], note)
        rust_state, _ = default_cli("rust", "check", "--ticket", waiter["ticket"])
        self.assertEqual(rust_state["last_handoff"]["agent"], label.strip())

        invalid = self.project / "不存在😀"
        invalid.mkdir()
        for client in ("python", "rust"):
            result = subprocess.run([*(PYTHON if client == "python" else [str(RUST)]), "--project", str(invalid), "status"],
                                    capture_output=True, text=True, timeout=20)
            self.assertEqual(result.returncode, 1)
            result.stderr.encode("ascii")
            error = json.loads(result.stderr)
            self.assertFalse(error["owns_editor"])
            self.assertIn(str(invalid), error["error"])
            self.assertIn(r"\ud83d\ude00", result.stderr)
        with closing(sqlite3.connect(self.database)) as db:
            self.assertEqual(db.execute("SELECT ticket, state FROM requests").fetchall(), [(waiter["ticket"], "owner")])

    def test_owner_protection_and_invalid_commands(self):
        owner = self.request("python", "owner")
        waiting = self.request("rust", "waiter")
        self.cli("rust", "acquire", "--ticket", owner)
        for client in ("rust", "python"):
            for args in (("cancel", "--ticket", owner),
                         ("release", "--ticket", waiting, "--note", "wrong"),
                         ("release", "--ticket", "absent", "--note", "wrong"),
                         ("check", "--ticket", waiting),
                         ("release", "--ticket", owner, "--note", " ")):
                self.assertFalse(self.cli(client, *args, code=1)["owns_editor"])
            invalid = subprocess.run(self.command(client, "recover", "--ticket", owner, "--note", "missing acknowledgement"),
                                     capture_output=True, timeout=15)
            self.assertNotEqual(invalid.returncode, 0)
            for value in ("nan", "inf", "31"):
                invalid = subprocess.run(self.command(client, "acquire", "--ticket", waiting, "--wait", value),
                                         capture_output=True, timeout=15)
                self.assertNotEqual(invalid.returncode, 0)
        self.cli("rust", "cancel", "--ticket", waiting)
        self.cli("python", "cancel", "--ticket", waiting)
        state = self.cli("rust", "status")
        self.assertEqual(state["owner"]["ticket"], owner)
        self.assertEqual(state["waiting"], [])

    def test_unicode_parser_errors_are_ascii_and_do_not_change_queue(self):
        owner = self.request("python", "owner")
        waiting = self.request("rust", "waiting")
        self.cli("rust", "acquire", "--ticket", owner)
        blocked = subprocess.run(self.command("rust", "acquire", "--ticket", waiting),
                                 capture_output=True, text=True, timeout=20)
        self.assertEqual(blocked.returncode, 2)
        self.assertFalse(json.loads(blocked.stdout)["owns_editor"])
        self.assertEqual(blocked.stderr, "")

        def rows():
            with closing(sqlite3.connect(self.database)) as db:
                return (db.execute("SELECT * FROM requests ORDER BY sequence").fetchall(),
                        db.execute("SELECT * FROM handoff").fetchall())

        before = rows()
        args = self.command("rust", "acquire", "--ticket", waiting, "--wait", "😀")
        for options in ({}, {"encoding": "cp1252"}):
            invalid = subprocess.run(args, capture_output=True, text=True, timeout=20, **options)
            self.assertEqual(invalid.returncode, 2)
            self.assertEqual(invalid.stdout, "")
            invalid.stderr.encode("ascii")
            self.assertIn(r"\ud83d\ude00", invalid.stderr)
            self.assertIn("Wait must be between 0 and 30 seconds", invalid.stderr)
            self.assertEqual(rows(), before)
        help_result = subprocess.run(self.command("rust", "--help"), capture_output=True, text=True, timeout=20)
        self.assertEqual(help_result.returncode, 0)
        self.assertIn("Usage:", help_result.stdout)
        self.assertEqual(help_result.stderr, "")
        self.assertEqual(rows(), before)

    def test_stale_owner_waiter_expiry_and_exact_recovery(self):
        owner = self.request("rust", "slow-owner")
        self.cli("python", "acquire", "--ticket", owner)
        abandoned = self.request("python", "abandoned")
        with closing(sqlite3.connect(self.database)) as db, db:
            db.execute("UPDATE requests SET touched_at = ? WHERE ticket = ?", (time.time() - 601, owner))
            db.execute("UPDATE requests SET expires_at = ? WHERE ticket = ?", (time.time() - 1, abandoned))
        state = self.cli("rust", "status")
        self.assertEqual(state["owner"]["ticket"], owner)
        self.assertTrue(state["owner"]["needs_attention"])
        self.assertEqual(state["waiting"], [])
        self.cli("rust", "acquire", "--ticket", abandoned, code=1)
        next_ticket = self.request("python", "next")
        self.cli("rust", "acquire", "--ticket", next_ticket, code=2)
        self.cli("rust", "recover", "--ticket", "wrong", "--note", "idle", "--confirm-idle", code=1)
        self.cli("rust", "recover", "--ticket", owner, "--note", "Stopped; verified idle", "--confirm-idle")
        state = self.cli("python", "acquire", "--ticket", next_ticket)
        self.assertTrue(state["owns_editor"])
        self.assertTrue(state["last_handoff"]["recovered"])
        self.assertEqual(state["last_handoff"]["ticket"], owner)

    def test_waiting_renewal_preserves_order(self):
        first = self.request("python", "first")
        second = self.request("rust", "second")
        with closing(sqlite3.connect(self.database)) as db, db:
            db.execute("UPDATE requests SET expires_at = ? WHERE ticket = ?", (time.time() + 10, second))
        state = self.cli("rust", "acquire", "--ticket", second, "--wait", "0.05", code=2)
        self.assertEqual([row["ticket"] for row in state["waiting"]], [first, second])
        self.assertGreater(state["waiting"][1]["expires_at"], time.time() + 590)
        with closing(sqlite3.connect(self.database)) as db, db:
            db.execute("UPDATE requests SET expires_at = ? WHERE ticket = ?", (time.time() - 1, first))
        self.assertTrue(self.cli("python", "acquire", "--ticket", second)["owns_editor"])

    def test_simultaneous_mixed_registrations_and_acquires(self):
        processes = [subprocess.Popen(self.command("rust" if i % 2 else "python", "request",
                                                   "--agent", f"thread-{i}", "--intent", "Concurrent registration"),
                                      stdout=subprocess.PIPE, stderr=subprocess.PIPE)
                     for i in range(4)]
        tickets = []
        for process in processes:
            out, err = process.communicate(timeout=20)
            self.assertEqual(process.returncode, 0, err)
            tickets.append(json.loads(out)["ticket"])
        state = self.cli("python", "status")
        self.assertEqual(len(set(tickets)), 4)
        self.assertEqual({row["ticket"] for row in state["waiting"]}, set(tickets))
        ordered = [row["ticket"] for row in state["waiting"]]
        processes = [subprocess.Popen(self.command("rust" if i % 2 else "python", "acquire", "--ticket", ticket),
                                      stdout=subprocess.PIPE, stderr=subprocess.PIPE)
                     for i, ticket in enumerate(reversed(ordered))]
        outcomes = []
        for process in processes:
            out, err = process.communicate(timeout=20)
            self.assertIn(process.returncode, (0, 2), err)
            outcomes.append(json.loads(out))
        self.assertEqual(sum(result["owns_editor"] for result in outcomes), 1)
        self.assertEqual(self.cli("rust", "status")["owner"]["ticket"], ordered[0])

    def test_storage_and_unknown_schema_fail_closed(self):
        self.cli("python", "status")
        with closing(sqlite3.connect(self.database)) as db:
            db.execute("PRAGMA user_version = 99")
        for client in ("rust", "python"):
            result = self.cli(client, "request", "--agent", "a", "--intent", "test", code=1)
            self.assertFalse(result["owns_editor"])
            self.assertIn("Unsupported queue schema 99", result["error"])
        with closing(sqlite3.connect(self.database)) as db:
            self.assertEqual(db.execute("PRAGMA user_version").fetchone()[0], 99)
            self.assertEqual(db.execute("SELECT COUNT(*) FROM requests").fetchone()[0], 0)

    def test_failed_command_rolls_back_expiry(self):
        expired = self.request("python", "expired")
        with closing(sqlite3.connect(self.database)) as db, db:
            db.execute("UPDATE requests SET expires_at = ? WHERE ticket = ?", (time.time() - 1, expired))
        self.cli("rust", "check", "--ticket", "absent", code=1)
        with closing(sqlite3.connect(self.database)) as db:
            self.assertEqual(db.execute("SELECT COUNT(*) FROM requests WHERE ticket = ?", (expired,)).fetchone()[0], 1)
        self.assertEqual(self.cli("python", "status")["waiting"], [])

    def test_crashed_sqlite_writer_rolls_back(self):
        self.cli("rust", "status")
        code = (
            "import sqlite3,sys,time; "
            "db=sqlite3.connect(sys.argv[1],isolation_level=None); "
            "db.execute('BEGIN IMMEDIATE'); "
            "db.execute(\"INSERT INTO requests (ticket,agent,intent,state,requested_at,touched_at,expires_at) "
            "VALUES ('uncommitted','crash','test','waiting',?,?,?)\",(time.time(),time.time(),time.time()+600)); "
            "print('locked',flush=True); sys.stdin.readline()"
        )
        process = subprocess.Popen([sys.executable, "-B", "-c", code, str(self.database)],
                                   stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
        try:
            self.assertEqual(process.stdout.readline().strip(), "locked")
        finally:
            process.kill()
            process.communicate(timeout=10)
        self.assertEqual(self.cli("rust", "status")["waiting"], [])


if __name__ == "__main__":
    unittest.main(verbosity=2)
