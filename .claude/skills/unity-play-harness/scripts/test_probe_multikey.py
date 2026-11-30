import contextlib
import importlib.util
import io
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time
import unittest
from unittest import mock


PROBE = Path(__file__).with_name("probe.py")
spec = importlib.util.spec_from_file_location("wattzup_probe", PROBE)
probe = importlib.util.module_from_spec(spec)
spec.loader.exec_module(probe)


class ProbeCliTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        root = Path(self.temp.name)
        self.root = root
        self.log = root / "calls.txt"
        self.response = root / "response.json"
        fake = root / "fake_unity.py"
        fake.write_text(
            "import os, pathlib, sys, time\n"
            "with open(os.environ['PROBE_TEST_LOG'], 'a') as f: f.write('call\\n')\n"
            "time.sleep(float(os.environ.get('PROBE_TEST_DELAY', '0')))\n"
            "sys.stdout.buffer.write(pathlib.Path(os.environ['PROBE_TEST_RESPONSE']).read_bytes())\n"
            "sys.exit(int(os.environ.get('PROBE_TEST_EXIT', '0')))\n",
            encoding="utf-8",
        )
        (root / "command").write_text(fake.read_text(encoding="utf-8"), encoding="utf-8")
        self.unity = root / ("fake-unity.cmd" if os.name == "nt" else "fake-unity")
        if os.name == "nt":
            self.unity.write_text(f'@"{sys.executable}" "{fake}" %*\n', encoding="utf-8")
        else:
            self.unity.write_text(f'#!/bin/sh\nexec "{sys.executable}" "{fake}" "$@"\n', encoding="utf-8")
            self.unity.chmod(0o755)
        self.env = dict(os.environ, PROBE_TEST_LOG=str(self.log), PROBE_TEST_RESPONSE=str(self.response),
                        PYTHONIOENCODING="utf-8:strict")
        self.snapshot = {"playing": True, "state": "Ready", "cam": None,
                         "pos": [1, 2, 3], "custom": {"gateDist": 5}, "ready": {"lane": True}}
        self.respond({"success": True, "data": {"result": {"success": True,
                     "result": json.dumps(self.snapshot)}}})

    def respond(self, envelope):
        self.response.write_text(json.dumps(envelope, ensure_ascii=False), encoding="utf-8")

    def call(self, *args):
        return subprocess.run([sys.executable, str(PROBE), "--unity", str(self.unity), *args],
                              capture_output=True, text=True, encoding="utf-8", env=self.env,
                              cwd=self.root, timeout=10)

    def calls(self):
        return len(self.log.read_text().splitlines()) if self.log.exists() else 0

    def test_multiple_keys_use_one_eval_and_match_individual_reads(self):
        keys = ("state", "custom.gateDist", "cam", "pos.y")
        multi = self.call(*(arg for key in keys for arg in ("--key", key)))
        self.assertEqual(multi.returncode, 0, multi.stderr)
        self.assertEqual(multi.stdout.strip(), '{"cam":null,"custom.gateDist":5,"pos.y":2,"state":"Ready"}')
        self.assertEqual(self.calls(), 1)
        individual = [self.call("--key", key) for key in keys]
        self.assertEqual([p.stdout.strip() for p in individual], ["Ready", "5", "null", "2"])
        self.assertTrue(all(p.returncode == 0 for p in individual))
        self.assertEqual(self.calls(), 5)  # one combined call versus four separate evals

    def test_missing_no_partial_output_and_raw_precedence(self):
        result = self.call("--key", "state", "--key", "absent")
        self.assertEqual(result.returncode, 1)
        self.assertEqual(result.stdout, "")
        self.assertIn("key 'absent'", result.stderr)
        self.assertEqual(self.call("--raw", "--key", "cam").stdout.strip(), "null")
        self.assertEqual(json.loads(self.call("--raw").stdout), self.snapshot)
        self.assertEqual(json.loads(self.call("--raw", "--key", "").stdout), self.snapshot)
        self.assertEqual(self.call("--key", "cam", "--key", "cam").stdout.strip(), '{"cam":null}')

    def test_outer_and_nested_failure_and_missing_payload(self):
        for envelope, expected in [
            ({"success": False, "errors": [{"code": "bad", "message": "rejected"}]}, "rejected"),
            ({"success": True, "data": {"result": {"success": False, "message": "eval failed", "result": self.snapshot}}}, "eval failed"),
            ({"success": True, "data": {"result": {"success": True, "result": None}}}, "returned nothing"),
        ]:
            with self.subTest(envelope=envelope):
                self.respond(envelope)
                result = self.call("--key", "state", "--key", "cam")
                self.assertEqual(result.returncode, 2)
                self.assertEqual(result.stdout, "")
                self.assertIn(expected, result.stderr)

    def test_legacy_envelope_and_not_playing_exit_codes(self):
        self.respond({"success": True, "data": {"result": {"result": {"schema": 1, "playing": False}}}})
        self.assertEqual(self.call("--raw").returncode, 1)
        self.assertEqual(self.call("--key", "playing").stdout.strip(), "False")
        self.assertEqual(self.call("--key", "playing").returncode, 0)

    def test_unicode_json_survives_cp1252_output_and_single_key_remains_literal(self):
        value = "\u5bb6\u5ead \U0001f3e0"
        snapshot = dict(self.snapshot, state=value, custom={"\u5bb6\U0001f3e0": value})
        payload = json.dumps(snapshot, ensure_ascii=False)
        self.respond({"success": True, "data": {"result": {"success": True, "result": payload}}})
        self.env.update(PYTHONUTF8="0", PYTHONIOENCODING="cp1252:strict")
        combined = self.call("--key", "state", "--key", "custom.\u5bb6\U0001f3e0")
        self.assertEqual(combined.returncode, 0, combined.stderr)
        self.assertEqual(json.loads(combined.stdout), {"state": value, "custom.\u5bb6\U0001f3e0": value})
        self.assertEqual(json.loads(self.call("--raw").stdout)["state"], value)
        limited = self.call("--key", "state")
        self.assertNotEqual(limited.returncode, 0)
        self.assertIn("UnicodeEncodeError", limited.stderr)
        self.env["PYTHONIOENCODING"] = "utf-8:strict"
        single = self.call("--key", "state")
        self.assertEqual(single.returncode, 0, single.stderr)
        self.assertEqual(single.stdout.strip(), value)

    def test_invalid_utf8_is_a_read_error(self):
        self.response.write_bytes(b'{"success":true,"data":"\xff"}')
        result = self.call("--raw")
        self.assertEqual(result.returncode, 2, result.stderr)
        self.assertEqual(result.stdout, "")
        self.assertIn("not valid UTF-8", result.stderr)
        self.assertNotIn("Traceback", result.stderr)

    def test_nonzero_cli_exit_rejects_success_envelope(self):
        self.env["PROBE_TEST_EXIT"] = "7"
        result = self.call("--key", "state")
        self.assertEqual(result.returncode, 2, result.stderr)
        self.assertEqual(result.stdout, "")
        self.assertIn("exited with code 7", result.stderr)

    def test_non_object_envelopes_and_payloads_are_read_errors(self):
        for envelope in [None, [], "success", 1, {"success": True, "data": []},
                         {"success": True, "data": "bad"},
                         {"success": True, "data": {"result": []}},
                         {"success": True, "data": {"result": "bad"}},
                         *({"success": True, "data": {"result": {"result": payload}}}
                           for payload in ("null", "[]", '"text"', "1"))]:
            with self.subTest(envelope=envelope):
                self.respond(envelope)
                result = self.call("--key", "state")
                self.assertEqual(result.returncode, 2, result.stderr)
                self.assertEqual(result.stdout, "")
                self.assertIn("not", result.stderr)
                self.assertNotIn("Traceback", result.stderr)

    def test_wait_ready_bounds_eval_and_interval_to_deadline(self):
        # A real fake-CLI read followed by an interval much longer than the deadline.
        start = time.monotonic()
        result = self.call("--wait-ready", "--timeout", "0.3", "--interval", "5")
        self.assertEqual(result.returncode, 1, result.stderr)
        self.assertIn("NOT READY", result.stderr)
        self.assertLess(time.monotonic() - start, 2)
        # Python runs our fake `command` script directly, without a shell wrapper.
        self.unity = Path(sys.executable)
        self.env["PROBE_TEST_DELAY"] = "1.5"
        start = time.monotonic()
        result = self.call("--wait-ready", "--timeout", "0.25", "--eval-timeout", "5")
        self.assertEqual(result.returncode, 1, result.stderr)
        self.assertIn("NOT READY", result.stderr)
        self.assertLess(time.monotonic() - start, 1.2)
        # A simulated stalled CLI checks the timeout passed to the child.
        durations = []
        def stalled_eval(unity, project, expression, timeout):
            durations.append(timeout)
            time.sleep(timeout)
            return None, "the eval did not return"
        start = time.monotonic()
        with mock.patch.object(probe.shutil, "which", return_value="unity"), \
             mock.patch.object(probe, "run_eval", side_effect=stalled_eval), \
             contextlib.redirect_stderr(io.StringIO()):
            self.assertEqual(probe.main(["--wait-ready", "--timeout", "0.2", "--eval-timeout", "5"]), 1)
        self.assertTrue(durations)
        self.assertLessEqual(durations[0], 0.2)
        self.assertLess(time.monotonic() - start, 1)

    def test_timeout_watch_and_wait_ready_precedence(self):
        with mock.patch.object(probe.subprocess, "run", side_effect=subprocess.TimeoutExpired("unity", 1)):
            self.assertIn("did not return", probe.run_eval("unity", None, probe.EXPR, 1)[1])
        out = io.StringIO()
        with mock.patch.object(probe.shutil, "which", return_value="unity"), \
             mock.patch.object(probe, "run_eval", return_value=(self.snapshot, None)), \
             mock.patch.object(probe.time, "sleep", side_effect=KeyboardInterrupt), \
             contextlib.redirect_stdout(out):
            with self.assertRaises(KeyboardInterrupt):
                probe.main(["--watch", "0.1", "--key", "state", "--key", "cam"])
        self.assertIn("frame=", out.getvalue())
        ready = dict(self.snapshot, allReady=True)
        with mock.patch.object(probe.shutil, "which", return_value="unity"), \
             mock.patch.object(probe, "run_eval", return_value=(ready, None)), \
             contextlib.redirect_stdout(io.StringIO()) as out:
            self.assertEqual(probe.main(["--wait-ready", "--key", "state", "--key", "cam"]), 0)
        self.assertIn("[PROBE] ready", out.getvalue())
        with mock.patch.object(probe.shutil, "which", return_value="unity"), \
             mock.patch.object(probe.time, "monotonic", side_effect=[0, 0, 2, 2]), \
             mock.patch.object(probe.time, "sleep"), \
             mock.patch.object(probe, "run_eval", return_value=(self.snapshot, None)), \
             contextlib.redirect_stderr(io.StringIO()) as err:
            self.assertEqual(probe.main(["--wait-ready", "--timeout", "1"]), 1)
        self.assertIn("NOT READY after 1.0s", err.getvalue())


if __name__ == "__main__":
    unittest.main()
