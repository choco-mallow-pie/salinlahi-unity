"""Isolated parity checks for skill mirror byte comparisons."""

import importlib.util
import json
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path
from unittest.mock import patch


SCRIPT = Path(__file__).with_name("manage.py")
NEW = "path.read_bytes() != destination.read_bytes()"
OLD = "digest(path) != digest(destination)"


def load(source, name):
    spec = importlib.util.spec_from_loader(name, loader=None)
    module = importlib.util.module_from_spec(spec)
    module.__file__ = str(SCRIPT)
    exec(compile(source, str(SCRIPT), "exec"), module.__dict__)
    return module


def fixture(root):
    source = root / ".agents/skills/example"
    source.mkdir(parents=True)
    (source / "SKILL.md").write_text("---\nname: example\ndescription: fixture\n---\n[ref](ref.md)\n", encoding="utf-8")
    (source / "ref.md").write_bytes(b"content\x00\xff")
    (source / "UPSTREAM.md").write_bytes(b"original")
    manifest = {"skills": [{"name": "example", "upstream_entry_sha256": __import__("hashlib").sha256(b"original").hexdigest()}]}
    for mirror in (".claude/skills", ".commandcode/skills"):
        shutil.copytree(source, root / mirror / "example")
    return source, manifest


def run_case(module, case):
    with tempfile.TemporaryDirectory(prefix="skill-compare-test-") as scratch:
        root = Path(scratch)
        source, manifest = fixture(root)
        first = root / module.MIRRORS[0] / "example"
        second = root / module.MIRRORS[1] / "example"
        if case == "drift":
            (first / "ref.md").write_bytes(b"CONTENT\x00\xff")
        elif case == "missing":
            (first / "ref.md").unlink()
        elif case == "extra":
            (first / "human.md").write_bytes(b"keep")
        elif case == "reference":
            (source / "ref.md").unlink()
        elif case == "provenance":
            (source / "UPSTREAM.md").write_bytes(b"changed")
        real_read = Path.read_bytes
        real_resolve = Path.resolve
        reads = []

        def read(path):
            reads.append(str(path.relative_to(root)))
            if case == "source_changed" and path == source / "ref.md" and reads.count(str(path.relative_to(root))) == 2:
                path.write_bytes(b"modified")
            if case == "mirror_changed" and path == first / "ref.md":
                path.write_bytes(b"modified")
            if ((case == "source_error" and path == source / "ref.md") or
                    (case == "mirror_error" and path == first / "ref.md")):
                raise PermissionError("fixture read error")
            return real_read(path)

        def resolve(path, *args, **kwargs):
            if case == "escape" and path == first / "ref.md":
                return root / "outside.md"
            return real_resolve(path, *args, **kwargs)

        try:
            with patch.object(Path, "read_bytes", read), patch.object(Path, "resolve", resolve):
                errors, changes = module.inspect(root, manifest, False)
            result = ([str(e).replace(str(root), "ROOT") for e in errors],
                      [(str(a.relative_to(root)), str(b.relative_to(root))) for a, b in changes])
        except OSError as exc:
            result = (type(exc).__name__, str(exc))
        if case == "extra":
            assert (first / "human.md").read_bytes() == b"keep"
        if case == "drift":
            backup = module.sync(changes)
            record = json.loads((backup / "paths.jsonl").read_text(encoding="utf-8"))
            assert Path(record["backup"]).read_bytes() == b"CONTENT\x00\xff"
            assert (first / "ref.md").read_bytes() == b"content\x00\xff"
            shutil.rmtree(backup)
        return result, reads


def main():
    source = SCRIPT.read_text(encoding="utf-8")
    assert source.count(NEW) == 1
    baseline = load(source.replace(NEW, OLD), "baseline")
    candidate = load(source, "candidate")
    cases = ("equal", "drift", "missing", "extra", "reference", "provenance", "escape",
             "source_changed", "mirror_changed", "source_error", "mirror_error")
    for case in cases:
        old = run_case(baseline, case)
        new = run_case(candidate, case)
        assert old == new, (case, old, new)
        result = new[0]
        if case == "equal":
            assert result == ([], [])
        elif case in ("drift", "missing", "source_changed", "mirror_changed"):
            assert not result[0] and len(result[1]) == 1
            assert result[1][0][1].startswith(".commandcode" if case == "source_changed" else ".claude")
        elif case.endswith("error"):
            assert result[0] == "PermissionError"
        else:
            expected = {"extra": "Unmanaged files", "reference": "Missing local reference",
                        "provenance": "Upstream entry changed", "escape": "Mirror escapes"}[case]
            assert any(expected in error for error in result[0])
        print(f"PASS {case}: {new[0]}")

    with tempfile.TemporaryDirectory(prefix="skill-cli-test-") as scratch:
        root = Path(scratch)
        _, manifest = fixture(root)
        folder = root / "Tools/AgentSkills"
        folder.mkdir(parents=True)
        script = folder / "manage.py"
        shutil.copy2(SCRIPT, script)
        (folder / "skills.lock.json").write_text(json.dumps(manifest), encoding="utf-8")
        env = dict(os.environ, TMP=scratch, TEMP=scratch)

        def cli(mode):
            return subprocess.run([sys.executable, str(script), mode], capture_output=True, text=True, env=env)

        assert cli("--check").returncode == 0
        mirror = root / ".claude/skills/example"
        (mirror / "ref.md").write_bytes(b"human edit")
        extra = mirror / "human.md"
        extra.write_bytes(b"preserve")
        refused = cli("--sync")
        assert refused.returncode == 1 and "Unmanaged files" in refused.stdout
        assert (mirror / "ref.md").read_bytes() == b"human edit" and extra.read_bytes() == b"preserve"
        extra.unlink()
        synced = cli("--sync")
        assert synced.returncode == 0 and "Synced 1 files" in synced.stdout
        records = list(root.glob("wattzup-skill-sync-*/paths.jsonl"))
        assert len(records) == 1
        backup = json.loads(records[0].read_text(encoding="utf-8"))
        assert Path(backup["backup"]).read_bytes() == b"human edit"
        assert cli("--check").returncode == 0
        print("PASS CLI check, refusal, sync, backup and recheck")


if __name__ == "__main__":
    main()
