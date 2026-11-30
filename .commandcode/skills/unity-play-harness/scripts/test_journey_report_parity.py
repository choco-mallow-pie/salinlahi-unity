#!/usr/bin/env python3
"""Exercise isolated fixtures; optionally compare a supplied pre-change script."""
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile


def main():
    baseline = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else None
    candidate = Path(__file__).with_name("journey_report.py")
    env = dict(os.environ, PYTHONIOENCODING="utf-8", PYTHONDONTWRITEBYTECODE="1")
    with tempfile.TemporaryDirectory(prefix="journey-parity-") as directory:
        root = Path(directory)
        samples = [
            {"n": i, "frame": i * 2, "t": i / 10, "speed": i % 5,
             "state": ["A", "B", "A", "C"][i % 4],
             "custom": {"gate": i % 3, "cam": None if i % 7 == 0 else "ok"},
             "counts": {"speed": i, "events": i % 4},
             "ready": {"one": i % 2 == 0, "two": i % 3 == 0},
             "milestone": "arrival" if i == 12 else None}
            for i in range(30)
        ]

        def timeline(name, records, journey="test", schema="timeline/1"):
            path = root / name
            lines = [{"meta": True, "schema": schema, "journey": journey,
                      "params": {"seed": 1}}, *records,
                     {"end": True, "samples": len(records), "milestones": []}]
            path.write_text("\n".join(json.dumps(line) for line in lines) + "\n", encoding="utf-8")
            return str(path)

        after = timeline("after.jsonl", samples)
        before = timeline("before.jsonl", samples[::-1])
        old = timeline("old.jsonl", samples, schema=1)
        other = timeline("other.jsonl", samples, journey="other")
        invalid = timeline("invalid.jsonl", [{"n": 1}])
        empty = timeline("empty.jsonl", [])
        unusual = timeline("unusual.jsonl", [
            {"n": 0, "frame": 0, "t": 0, "x": float("nan"),
             "custom": {"x": 3, "shared": -1}, "counts": {"shared": 2}},
            {"n": 1, "frame": 1, "t": 1, "x": float("inf"),
             "custom": {"x": -5, "shared": 4}, "counts": {"shared": 0}},
        ])
        corrupt = root / "corrupt.jsonl"
        corrupt.write_text('{"meta": true}\ninvalid\n', encoding="utf-8")
        missing = str(root / "missing.jsonl")
        rules = ["--monotonic", "state:A,B,C", "--max", "speed:2",
                 "--max", "missing:1", "--min", "speed:3@gate<2",
                 "--ready-before", "arrival", "--ready-before", "absent",
                 "--together", "one,two", "--no-null", "cam",
                 "--no-null", "unknown", "--per-rule", "2"]
        cases = [
            ["--after", after], ["--after", after, *rules],
            ["--after", after, *rules, "--before", before],
            ["--after", after, *rules, "--before", before, "--no-stats"],
            ["--after", after, "--max", "speed:1@gate<-1", "--per-rule", "0"],
            ["--after", old], ["--after", empty], ["--after", invalid],
            ["--after", unusual, "--before", unusual],
            ["--after", str(corrupt)], ["--after", missing],
            ["--after", after, "--before", str(corrupt)],
            ["--after", after, "--before", missing],
            ["--after", after, "--before", other],
            ["--after", after, "--max", "broken"],
            ["--after", after, "--window", "bad"],
        ]
        expected_codes = [0, 1, 1, 1, 1, 0, 1, 2, 0, 2, 2, 2, 2, 2, 2, 2]
        for index, (args, code) in enumerate(zip(cases, expected_codes)):
            right = subprocess.run([sys.executable, str(candidate), *args], capture_output=True, env=env)
            assert right.returncode == code, (args, right.returncode, right.stderr)
            if index == 2:
                out = right.stdout.decode("utf-8")
                assert out.index("monotonic state:") < out.index("max speed:") < out.index("min speed:")
                assert "before" in out and "after" in out and "delta" in out
            if baseline:
                left = subprocess.run([sys.executable, str(baseline), *args], capture_output=True, env=env)
                assert (left.returncode, left.stdout, left.stderr) == (right.returncode, right.stdout, right.stderr), args
        print("journey CLI: %d cases passed%s" % (len(cases), " with baseline parity" if baseline else ""))


if __name__ == "__main__":
    main()
