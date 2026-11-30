"""Bounded warm-cache comparison; run: python .agents/skills/safe-uvcs-merge/scripts/benchmark_closure.py"""
import argparse
import contextlib
import hashlib
import io
import json
from pathlib import Path
import statistics
import subprocess
import tempfile
import time
import types
from unittest.mock import patch


def replace_once(text, old, new):
    assert text.count(old) == 1, "Baseline reconstruction no longer matches the candidate"
    return text.replace(old, new)


def main():
    source = Path(__file__).with_name("merge_audit.py").read_text(encoding="utf-8")
    baseline = replace_once(source, "owners.setdefault(match[1].lower(), path)",
                            "owners.setdefault(match[1].lower(), path.relative_to(root).as_posix())")
    baseline = replace_once(baseline, "    referenced_paths = {}\n    present = {}\n", "")
    baseline = replace_once(baseline,
        "            if meta is not None and guid not in present:\n"
        "                present[guid] = meta.exists() and Path(str(meta)[:-5]).exists()\n"
        "            if meta is None or not present[guid]:",
        "            if meta is None:")
    baseline = replace_once(baseline,
        "            if meta is not None and private:\n"
        "                if guid not in referenced_paths:\n"
        "                    referenced_paths[guid] = meta.relative_to(root).as_posix()\n"
        "                meta = referenced_paths[guid]\n"
        "                if meta.lower() in private or meta[:-5].lower() in private:\n"
        "                    unshared.append(meta[:-5])",
        "            elif meta.lower() in private or meta[:-5].lower() in private:\n"
        "                unshared.append(meta[:-5])")
    modules = {}
    for name, code in (("baseline", baseline), ("candidate", source)):
        modules[name] = types.ModuleType(name)
        exec(compile(code, name, "exec"), modules[name].__dict__)
    with tempfile.TemporaryDirectory() as folder:
        root = Path(folder).resolve()
        for group in range(10):
            directory = root / ("Assets" if group < 4 else "Library/PackageCache/pkg") / str(group)
            directory.mkdir(parents=True)
            for index in range(100):
                guid = format(0xa0000000000000000000000000000000 + group * 100 + index + 1, "032x")
                (directory / (str(index) + ".meta")).write_text("fileFormatVersion: 2\nguid: " + guid + "\n")
                if group == 0:
                    (directory / str(index)).write_text("asset")
        refs = "".join(f"m_Asset: {{fileID: 1, guid: {0xa0000000000000000000000000000000 + i + 1:032x}}}\n" for i in range(100))
        (root / "Assets/one.unity").write_text(refs * 10)
        (root / "Assets/two.prefab").write_text(refs + "m_Missing: {fileID: 1, guid: " + "f" * 32 + "}\n")
        args = argparse.Namespace(root=root, reference=["Assets/one.unity", "Assets/two.prefab"], no_cm=False)
        status = subprocess.CompletedProcess([], 0, stdout=str(root / "Assets/0/0") + "\n")
        times, results = {name: [] for name in modules}, []
        # Both implementations traverse the identical frozen fixture once before timing.
        for name in ("baseline", "candidate", "candidate", "baseline", "baseline", "candidate", "candidate", "baseline"):
            output = io.StringIO()
            start = time.perf_counter()
            with patch.object(subprocess, "run", return_value=status), contextlib.redirect_stdout(output):
                result = modules[name].closure(args)
            elapsed = time.perf_counter() - start
            results.append((result, output.getvalue()))
            if len(results) > 2:
                times[name].append(elapsed)
        assert all(result == results[0] for result in results)
        report = json.loads(results[0][1])
        assert results[0][0] and report["Assets/one.unity"]["private"] == ["Assets/0/0"]
        assert "f" * 32 in report["Assets/two.prefab"]["missing"]
        print(json.dumps({"candidate_sha256": hashlib.sha256(source.encode("utf-8")).hexdigest(),
                          "baseline_sha256": hashlib.sha256(baseline.encode("utf-8")).hexdigest(),
                          "metadata": 1000, "reference_entries": 1101,
                          "fixture": "synthetic, frozen; private status mocked; warmed before timing",
                          "equal_report_and_result": True,
                          "seconds": times,
                          "medians_seconds": {name: statistics.median(values) for name, values in times.items()}}, indent=2))


if __name__ == "__main__":
    main()
