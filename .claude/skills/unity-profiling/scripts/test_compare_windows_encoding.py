#!/usr/bin/env python3
"""Check output and decoding under Windows-style and UTF-8 encodings."""
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile


def main():
    baseline_source = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else None
    candidate = Path(__file__).with_name("compare_windows.py")
    with tempfile.TemporaryDirectory(prefix="profile-encoding-") as directory:
        root = Path(directory)
        baseline = root / candidate.name
        if baseline_source:
            shutil.copyfile(baseline_source, baseline)
        record = {"label": "bench", "run": {"mode": "player", "nullGraphics": False,
                  "screen": "1920x1080", "vsync": 0}, "warmup": 60,
                  "frameTime": {"median": 10, "p95": 15, "max": 20, "hitches": 0},
                  "counters": {"Draws": {"median": 20}}}

        def write(name, lines):
            path = root / name
            path.write_text(lines, encoding="utf-8")
            return str(path)

        base = write("base.jsonl", json.dumps(record) + "\n" + json.dumps(record) + "\n")
        slow = dict(record, frameTime={"median": 12, "p95": 20, "max": 25, "hitches": 0})
        candidate_file = write("candidate.jsonl", json.dumps(slow) + "\n")
        bad = write("bad.jsonl", "not json\n")
        empty = write("empty.jsonl", "")
        other = write("other.jsonl", json.dumps(dict(record, run=dict(record["run"], mode="editor"))) + "\n")
        missing = str(root / "missing.jsonl")
        unicode_record = dict(record, label="测试", counters={"功率": {"median": 20}})
        unicode_file = write("测试.jsonl", json.dumps(unicode_record, ensure_ascii=False) + "\n")
        unicode_missing = str(root / "不存在.jsonl")
        cases = [[base, candidate_file], ["--format", "json", base, candidate_file],
                 ["--format", "md", base, candidate_file], ["--show", base],
                 [base, other], [base, other, "--allow-mode-mismatch"],
                 [base, bad], [base, empty], [base, missing], ["--bad-argument"],
                 [unicode_file, unicode_file], ["--show", unicode_file], [base, unicode_missing]]

        def run(script, args, encoding):
            env = dict(os.environ, PYTHONIOENCODING=encoding, PYTHONUTF8="0",
                       PYTHONDONTWRITEBYTECODE="1")
            result = subprocess.run([sys.executable, str(script), *args],
                                    capture_output=True, env=env)
            return result.returncode, result.stdout, result.stderr

        expected_codes = [2, 2, 2, 0, 3, 0, 1, 1, 1, 1, 0, 0, 1]
        for args, expected_code in zip(cases, expected_codes):
            expected = run(baseline if baseline_source else candidate, args, "utf-8")
            assert expected[0] == expected_code, (args, expected)
            for encoding in ("cp1252", "cp950", "utf-8"):
                actual = run(candidate, args, encoding)
                encoded = (expected[0], *(part.decode("utf-8").encode(encoding, errors="backslashreplace")
                                           for part in expected[1:]))
                assert actual == encoded, (encoding, args, encoded, actual)
        code, out, err = run(candidate, ["--show", unicode_file], "cp1252:replace")
        assert code == 0 and b"??" in out and b"\\u6d4b" not in out and not err
        for encoding in ("cp1252", "utf-8"):
            code, out, err = run(candidate, ["selftest"], encoding)
            assert code == 0 and json.loads(out)["selftest"] == "pass" and not err, (encoding, out, err)
        env = dict(os.environ, PYTHONUTF8="0", PYTHONDONTWRITEBYTECODE="1")
        env.pop("PYTHONIOENCODING", None)
        parent = subprocess.run([sys.executable, str(candidate), base, candidate_file],
                                capture_output=True, text=True, env=env)
        assert parent.returncode == 2 and "REGRESSION" in parent.stdout and not parent.stderr, (parent.returncode, parent.stdout, parent.stderr)
        assert "→" in parent.stdout or "\\u2192" in parent.stdout
        print("profiling encoding: %d cases in CP1252, CP950 and UTF-8; both selftests and default consumer passed%s"
              % (len(cases), " with baseline parity" if baseline_source else ""))


if __name__ == "__main__":
    main()
