"""Benchmark either queue CLI against disposable projects, never the live queue."""

import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import closing
from datetime import datetime, timezone
import json
import math
from pathlib import Path
import platform
import sqlite3
import statistics
import subprocess
import sys
import tempfile
import time


HERE = Path(__file__).resolve().parent


def invoke(command, project, *args):
    start = time.perf_counter()
    result = subprocess.run(
        [*command, "--project", str(project), *args],
        capture_output=True, timeout=30, check=True,
    )
    elapsed = (time.perf_counter() - start) * 1000
    return elapsed, json.loads(result.stdout)


def project_at(root, name, command):
    project = root / name
    (project / "ProjectSettings").mkdir(parents=True)
    (project / "ProjectSettings/ProjectVersion.txt").write_text("benchmark only", encoding="utf-8")
    invoke(command, project, "status")
    return project


def seed_waiters(project, count):
    now = time.time()
    database = project / "UserSettings/AgentUnity/queue.sqlite3"
    with closing(sqlite3.connect(database)) as db, db:
        db.executemany(
            "INSERT INTO requests (ticket, agent, intent, state, requested_at, touched_at, expires_at) "
            "VALUES (?, ?, ?, 'waiting', ?, ?, ?)",
            [(f"{i:032x}", f"agent-{i}", "benchmark", now, now, now + 600) for i in range(count)],
        )


def stats(samples):
    ordered = sorted(samples)
    return {
        "samples": len(samples),
        "median_ms": round(statistics.median(samples), 2),
        "p95_ms": round(ordered[math.ceil(0.95 * len(ordered)) - 1], 2),
    }


def run(command, samples, rounds, requests, clients):
    result = {"status": {}, "round_trip": {}, "concurrent_requests": {}}
    with tempfile.TemporaryDirectory(prefix="wattzup-queue-benchmark-") as scratch:
        root = Path(scratch)
        for size in (0, 100, 1000):
            project = project_at(root, f"status-{size}", command)
            seed_waiters(project, size)
            for _ in range(3):
                invoke(command, project, "status")
            durations = []
            for _ in range(samples):
                elapsed, snapshot = invoke(command, project, "status")
                assert len(snapshot["waiting"]) == size and snapshot["owner"] is None
                durations.append(elapsed)
            result["status"][str(size)] = stats(durations)

        project = project_at(root, "round-trips", command)
        durations = []
        for i in range(rounds):
            start = time.perf_counter()
            _, request = invoke(command, project, "request", "--agent", f"agent-{i}", "--intent", "benchmark")
            ticket = request["ticket"]
            assert invoke(command, project, "acquire", "--ticket", ticket)[1]["owns_editor"]
            assert invoke(command, project, "check", "--ticket", ticket)[1]["owns_editor"]
            assert not invoke(command, project, "release", "--ticket", ticket, "--note", "benchmark")[1]["owns_editor"]
            durations.append((time.perf_counter() - start) * 1000)
        result["round_trip"] = stats(durations)

        project = project_at(root, "contention", command)

        def register(i):
            elapsed, snapshot = invoke(command, project, "request", "--agent", f"agent-{i}", "--intent", "benchmark")
            assert snapshot["state"] == "waiting" and not snapshot["owns_editor"]
            return elapsed, snapshot["ticket"]

        start = time.perf_counter()
        with ThreadPoolExecutor(max_workers=clients) as pool:
            operations = list(pool.map(register, range(requests)))
        seconds = time.perf_counter() - start
        _, snapshot = invoke(command, project, "status")
        assert len(snapshot["waiting"]) == requests
        assert len({ticket for _, ticket in operations}) == requests
        result["concurrent_requests"] = {
            **stats([elapsed for elapsed, _ in operations]),
            "clients": clients,
            "total_seconds": round(seconds, 3),
            "requests_per_second": round(requests / seconds, 2),
        }
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", type=Path, help="Rust executable; omit to benchmark the existing Python CLI")
    parser.add_argument("--samples", type=int, default=20)
    parser.add_argument("--rounds", type=int, default=8)
    parser.add_argument("--requests", type=int, default=40)
    parser.add_argument("--clients", type=int, default=4)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    if min(args.samples, args.rounds, args.requests, args.clients) < 1 or args.clients > 4:
        parser.error("Counts must be positive and clients must not exceed four on this machine.")
    command = [str(args.exe.resolve())] if args.exe else [sys.executable, "-B", str(HERE / "editor_queue.py")]
    report = {
        "implementation": "rust" if args.exe else "python",
        "timestamp_utc": datetime.now(timezone.utc).isoformat(),
        "platform": platform.platform(),
        "python": platform.python_version(),
        "workload": {"status_sizes": [0, 100, 1000], "status_samples": args.samples,
                     "round_trips": args.rounds, "requests": args.requests, "clients": args.clients},
        "results": run(command, args.samples, args.rounds, args.requests, args.clients),
    }
    output = json.dumps(report, indent=2) + "\n"
    if args.output:
        args.output.write_text(output, encoding="utf-8")
    print(output, end="")


if __name__ == "__main__":
    main()
