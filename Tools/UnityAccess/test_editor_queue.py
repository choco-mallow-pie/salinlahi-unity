"""Offline regression checks for cross-conversation Unity ownership."""

from contextlib import closing
import json
from pathlib import Path
import sqlite3
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.dont_write_bytecode = True
from editor_queue import EditorQueue, QueueError, WAIT_TTL


SCRIPT = Path(__file__).with_name("editor_queue.py")


class QueueChecks(unittest.TestCase):
    def setUp(self):
        self.scratch = tempfile.TemporaryDirectory(prefix="wattzup-unity-queue-")
        self.addCleanup(self.scratch.cleanup)
        self.project = Path(self.scratch.name)
        (self.project / "ProjectSettings").mkdir()
        (self.project / "ProjectSettings/ProjectVersion.txt").write_text("test fixture", encoding="utf-8")
        self.queue = EditorQueue(self.project / "UserSettings/AgentUnity/queue.sqlite3")

    def request(self, label):
        return self.queue.request(label, f"Verify {label}")["ticket"]

    def cli(self, *args):
        return subprocess.run([sys.executable, "-B", str(SCRIPT), "--project", str(self.project), *args],
                              capture_output=True, text=True, timeout=15)

    def test_fifo_handoff_and_requeue(self):
        a, b, c = (self.request(label) for label in ("a", "b", "c"))
        self.assertFalse(self.queue.acquire(c)["owns_editor"])
        self.assertTrue(self.queue.acquire(a)["owns_editor"])
        self.assertTrue(self.queue.check(a)["yield_requested"])
        self.assertFalse(self.queue.acquire(b)["owns_editor"])
        self.queue.release(a, "Saved in Edit Mode; jobs finished; test saves restored")
        again = self.request("a")
        result = self.queue.acquire(b)
        self.assertTrue(result["owns_editor"])
        self.assertEqual(result["last_handoff"]["ticket"], a)
        self.assertEqual([row["ticket"] for row in result["waiting"]], [c, again])
        with self.assertRaises(QueueError):
            self.queue.check(a)

    def test_cancel_does_not_release_owner_and_wrong_ticket_cannot_release(self):
        a, b = self.request("same-label"), self.request("same-label")
        self.queue.acquire(a)
        for operation in (lambda: self.queue.cancel(a), lambda: self.queue.release(b, "wrong"),
                          lambda: self.queue.release("absent", "wrong"), lambda: self.queue.check(b),
                          lambda: self.queue.release(a, " ")):
            with self.assertRaises(QueueError):
                operation()
        self.queue.cancel(b)
        self.queue.cancel(b)
        self.assertEqual(self.queue.status()["owner"]["ticket"], a)
        self.assertFalse(self.queue.check(a)["yield_requested"])

    def test_abandoned_waiters_expire_but_slow_owner_survives(self):
        with patch("editor_queue.time.time", return_value=100):
            owner, abandoned = self.request("slow-owner"), self.request("abandoned")
            self.queue.acquire(owner)
        with patch("editor_queue.time.time", return_value=100 + WAIT_TTL + 1):
            state = self.queue.status()
            self.assertEqual(state["owner"]["ticket"], owner)
            self.assertTrue(state["owner"]["needs_attention"])
            self.assertEqual(state["waiting"], [])
            with self.assertRaises(QueueError):
                self.queue.acquire(abandoned)
            next_ticket = self.request("next")
            self.assertFalse(self.queue.acquire(next_ticket)["owns_editor"])
            self.assertTrue(self.queue.acquire(owner)["owns_editor"])
            with self.assertRaises(QueueError):
                self.queue.release("wrong-owner", "Recovery", recover=True)
            self.queue.release(owner, "Stopped owner; verified idle and restored", recover=True)
            self.assertTrue(self.queue.acquire(next_ticket)["last_handoff"]["recovered"])

    def test_waiting_acquire_renews_intent_without_changing_order(self):
        with patch("editor_queue.time.time", return_value=100):
            a, b = self.request("a"), self.request("b")
        with patch("editor_queue.time.time", return_value=100 + WAIT_TTL - 1):
            self.assertFalse(self.queue.acquire(b)["owns_editor"])
        with patch("editor_queue.time.time", return_value=100 + WAIT_TTL + 1):
            self.assertTrue(self.queue.acquire(b)["owns_editor"])
            with self.assertRaises(QueueError):
                self.queue.acquire(a)

    def test_cli_and_competing_processes(self):
        tickets = [self.request(str(i)) for i in range(6)]
        processes = [subprocess.Popen(
            [sys.executable, "-B", str(SCRIPT), "--project", str(self.project), "acquire", "--ticket", ticket],
            stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True) for ticket in reversed(tickets)]
        outcomes = []
        for process in processes:
            out, err = process.communicate(timeout=15)
            self.assertIn(process.returncode, (0, 2), err)
            outcomes.append(json.loads(out))
        self.assertEqual(sum(result["owns_editor"] for result in outcomes), 1)
        self.assertEqual(self.queue.status()["owner"]["ticket"], tickets[0])
        blocked = self.cli("acquire", "--ticket", tickets[1], "--wait", "0.05")
        self.assertEqual(blocked.returncode, 2, blocked.stderr)
        self.assertFalse(json.loads(blocked.stdout)["owns_editor"])
        self.assertEqual(self.cli("check", "--ticket", tickets[1]).returncode, 1)
        self.assertNotEqual(self.cli("recover", "--ticket", tickets[0], "--note", "missing acknowledgement").returncode, 0)
        self.assertNotEqual(self.cli("acquire", "--ticket", tickets[1], "--wait", "nan").returncode, 0)
        self.assertEqual(self.cli("release", "--ticket", tickets[0], "--note", "Idle and restored").returncode, 0)
        self.assertEqual(self.cli("acquire", "--ticket", tickets[1]).returncode, 0)

    def test_simultaneous_registration_on_fresh_database(self):
        processes = [subprocess.Popen(
            [sys.executable, "-B", str(SCRIPT), "--project", str(self.project), "request",
             "--agent", f"thread-{i}", "--intent", "Concurrent registration"],
            stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True) for i in range(8)]
        tickets = []
        for process in processes:
            out, err = process.communicate(timeout=15)
            self.assertEqual(process.returncode, 0, err)
            tickets.append(json.loads(out)["ticket"])
        state = self.queue.status()
        self.assertEqual(len(set(tickets)), 8)
        self.assertEqual({row["ticket"] for row in state["waiting"]}, set(tickets))
        self.assertIsNone(state["owner"])
        first = state["waiting"][0]["ticket"]
        self.assertTrue(self.queue.acquire(first)["owns_editor"])

    def test_storage_failure_is_closed(self):
        self.queue.status()
        with closing(sqlite3.connect(self.queue.database)) as db:
            db.execute("PRAGMA user_version = 99")
        failed = self.cli("request", "--agent", "a", "--intent", "test")
        self.assertEqual(failed.returncode, 1)
        self.assertFalse(json.loads(failed.stderr)["owns_editor"])


if __name__ == "__main__":
    unittest.main(verbosity=2)
