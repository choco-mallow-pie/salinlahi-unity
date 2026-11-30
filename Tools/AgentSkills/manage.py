"""Check or sync the shared skill library without starting agents or Unity."""

import argparse
import hashlib
import json
import re
import shutil
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
LOCK = Path("Tools/AgentSkills/skills.lock.json")
MIRRORS = (".claude/skills", ".commandcode/skills")


def skill_files(folder):
    return {
        p.relative_to(folder): p
        for p in folder.rglob("*")
        if p.is_file() and "__pycache__" not in p.parts and p.suffix != ".pyc"
    }


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def inspect(root, manifest, include_global=True):
    errors, changes = [], []
    canonical = root / ".agents/skills"
    names = [s["name"] for s in manifest["skills"]]
    if len(names) != len(set(names)):
        errors.append("Duplicate skill names in lock file")
    installed = {p.parent.name for p in canonical.glob("*/SKILL.md")}
    if installed != set(names):
        errors.append(f"Canonical inventory differs from lock: {sorted(installed ^ set(names))}")
    for spec in manifest["skills"]:
        name = spec["name"]
        if not re.fullmatch(r"[a-z0-9-]{1,64}", name):
            errors.append(f"Invalid skill name: {name}")
            continue
        source = canonical / name
        entry = source / "SKILL.md"
        if not entry.is_file():
            errors.append(f"Missing entrypoint: {entry}")
            continue
        text = entry.read_text(encoding="utf-8-sig")
        header = text.split("---", 2)
        if len(header) != 3 or header[0].strip():
            errors.append(f"Missing frontmatter: {entry}")
        else:
            match = re.search(r"^name:\s*([^\r\n]+)", header[1], re.M)
            if not match or match[1].strip().strip("\"'") != name:
                errors.append(f"Name does not match directory: {entry}")
            if not re.search(r"^description:\s*\S", header[1], re.M):
                errors.append(f"Missing description: {entry}")
        for link in re.findall(r"\]\(([^)]+)\)", text):
            if "://" in link or link.startswith("#"):
                continue
            relative = link.split("#", 1)[0]
            if relative and not (source / relative).exists():
                errors.append(f"Missing local reference in {name}: {link}")
        if spec.get("upstream_entry_sha256"):
            original = source / "UPSTREAM.md"
            if not original.is_file() or digest(original) != spec["upstream_entry_sha256"]:
                errors.append(f"Upstream entry changed without provenance update: {name}")
        targets = [root / mirror / name for mirror in MIRRORS]
        if include_global and name == "unity-workflow-router":
            targets.extend(Path.home() / p for p in manifest.get("global_router_mirrors", []))
        expected = skill_files(source)
        for target in targets:
            actual = skill_files(target)
            extras = set(actual) - set(expected)
            if extras:
                errors.append(f"Unmanaged files in {target}; preserve/reconcile first: {sorted(map(str, extras))}")
            for rel, path in expected.items():
                destination = target / rel
                if not destination.resolve().is_relative_to(target.resolve()):
                    errors.append(f"Mirror escapes its skill directory: {destination}")
                    continue
                if not destination.is_file() or path.read_bytes() != destination.read_bytes():
                    changes.append((path, destination))
    return errors, changes


def sync(changes):
    backup = None
    for i, (source, target) in enumerate(changes):
        if target.exists():
            if backup is None:
                backup = Path(tempfile.mkdtemp(prefix="wattzup-skill-sync-"))
            shutil.copy2(target, backup / str(i))
            with (backup / "paths.jsonl").open("a", encoding="utf-8") as handle:
                handle.write(json.dumps({"original": str(target), "backup": str(backup / str(i))}) + "\n")
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(source, target)
    return backup


def self_check():
    with tempfile.TemporaryDirectory(prefix="wattzup-skill-check-") as scratch:
        root = Path(scratch)
        skill = root / ".agents/skills/example"
        skill.mkdir(parents=True)
        (skill / "SKILL.md").write_text("---\nname: example\ndescription: Test fixture.\n---\n", encoding="utf-8")
        manifest = {"skills": [{"name": "example"}]}
        errors, changes = inspect(root, manifest, False)
        assert not errors and len(changes) == 2, (errors, changes)
        sync(changes)
        assert inspect(root, manifest, False) == ([], [])
        mirror = root / MIRRORS[0] / "example/SKILL.md"
        mirror.write_text("drift", encoding="utf-8")
        assert len(inspect(root, manifest, False)[1]) == 1
        extra = mirror.parent / "human-notes.md"
        extra.write_text("Preserve this", encoding="utf-8")
        errors, _ = inspect(root, manifest, False)
        assert errors and extra.read_text() == "Preserve this"
        extra.unlink()
        (skill / "SKILL.md").write_text("---\nname: example\ndescription: Fixture.\n---\n[missing](absent.md)\n", encoding="utf-8")
        assert any("Missing local reference" in e for e in inspect(root, manifest, False)[0])
    print("Self-check passed: sync, byte parity, drift, unknown-file protection, missing references")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--check", action="store_true")
    mode.add_argument("--sync", action="store_true")
    mode.add_argument("--self-check", action="store_true")
    args = parser.parse_args()
    if args.self_check:
        self_check()
        return 0
    manifest = json.loads((ROOT / LOCK).read_text(encoding="utf-8"))
    errors, changes = inspect(ROOT, manifest)
    if errors:
        for error in errors:
            print("ERROR:", error)
        return 1
    if args.sync and changes:
        backup = sync(changes)
        print(f"Synced {len(changes)} files; previous bytes: {backup or 'all destinations were new'}")
        errors, changes = inspect(ROOT, manifest)
    if changes:
        print(f"DRIFT: {len(changes)} files; run python Tools/AgentSkills/manage.py --sync")
        for _, target in changes[:20]:
            print(" ", target)
        return 1
    if errors:
        print("\n".join(errors))
        return 1
    print(f"OK: {len(manifest['skills'])} skills; canonical, Claude, Command Code and global routers agree")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
