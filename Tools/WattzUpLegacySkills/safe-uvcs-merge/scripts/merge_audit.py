"""Read-only UVCS workspace snapshot/check, Unity GUID audit and asset-closure check. Python 3.9+."""
import argparse
import collections
import contextlib
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import xml.etree.ElementTree as ET


def digest(data):
    return hashlib.sha256(data).hexdigest()


def inside(root, value):
    path = (root / value).resolve()
    path.relative_to(root)  # Reject traversal and symlinks outside the workspace.
    return path


def snapshot(args):
    root, backup = args.root.resolve(), args.backup.resolve()
    if backup == root or root in backup.parents:
        raise ValueError("Backup must be outside the workspace")
    result = subprocess.run(
        ["cm", "status", "--xml", "--changed", "--controlledchanged"],
        cwd=root, capture_output=True, check=True,
    )
    status = ET.fromstring(result.stdout)
    changes = [dict((child.tag, child.text or "") for child in change)
               for change in status.findall("./Changes/Change")]
    paths = {c["Path"] for c in changes} | set(args.include)
    # Read first; a missing explicit private file or bad path must not look backed up.
    captured = []
    for value in sorted(paths):
        path = inside(root, value)
        if value in args.include and not path.is_file():
            raise ValueError("Explicit include is not a file: " + value)
        data = path.read_bytes() if path.is_file() else None
        captured.append((path.relative_to(root).as_posix(), data))
    backup.mkdir(parents=True, exist_ok=False)
    (backup / "status.xml").write_bytes(result.stdout)
    manifest = []
    for relative, data in captured:
        if data is not None:
            target = backup / "files" / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(data)
        manifest.append({"path": relative, "sha256": digest(data) if data is not None else None})
    (backup / "manifest.json").write_text(json.dumps(
        {"root": str(root), "changes": changes, "files": manifest}, indent=2), encoding="utf-8")
    print(json.dumps({"backup": str(backup), "files": sum(x["sha256"] is not None for x in manifest)}))


def check(args):
    root = args.root.resolve()
    manifest = json.loads((args.backup / "manifest.json").read_text(encoding="utf-8"))
    differences = []
    for row in manifest["files"]:
        if row["sha256"] is None:
            continue  # Directory/deletion state is recorded in status.xml, not a file hash.
        path = inside(root, row["path"])
        if not path.is_file() or digest(path.read_bytes()) != row["sha256"]:
            differences.append(row["path"])
        saved = args.backup / "files" / row["path"]
        if not saved.is_file() or digest(saved.read_bytes()) != row["sha256"]:
            differences.append("BACKUP DAMAGED: " + row["path"])
    print(json.dumps({"differences": differences}, indent=2))
    return bool(differences)


def guids(args):
    root = args.root.resolve()
    owners = collections.defaultdict(list)
    for path in (root / "Assets").rglob("*.meta"):
        match = re.search(r"^guid: ([0-9a-fA-F]{32})\s*$", path.read_text(errors="replace"), re.M)
        if match:
            owners[match[1].lower()].append(path.relative_to(root).as_posix())
    duplicates = {k: v for k, v in owners.items() if len(v) > 1}
    candidates = {}
    for relative in args.reference:
        path = inside(root, relative)
        refs = set(re.findall(r"guid: ([0-9a-fA-F]{32})", path.read_text(errors="replace")))
        candidates[relative] = sorted(g.lower() for g in refs if g.lower() not in owners and
                                       not g.startswith("0000000000000000"))
    print(json.dumps({"duplicates": duplicates,
                      "unresolved_candidates_may_include_packages": candidates}, indent=2))
    return bool(duplicates)


def closure(args):
    """Every GUID a scene/prefab/material references must resolve to an asset teammates also get.
    Missing = no .meta in Assets/Packages/Library/PackageCache (pink/missing on load). Private = the asset or
    its .meta exists here but is not under UVCS, so it breaks for everyone else after check-in."""
    root = args.root.resolve()
    owners = {}
    for base in ("Assets", "Packages", "Library/PackageCache"):
        for path in (root / base).rglob("*.meta") if (root / base).is_dir() else ():
            match = re.search(r"^guid: ([0-9a-fA-F]{32})\s*$", path.read_text(errors="replace"), re.M)
            if match:
                owners.setdefault(match[1].lower(), path)
    private = set()
    if not args.no_cm:
        out = subprocess.run(["cm", "status", "--private", "--short", "--noheader", str(root)],
                             capture_output=True, text=True, check=True).stdout
        for line in out.splitlines():
            line = line.strip()
            if line:
                with contextlib.suppress(ValueError):
                    private.add(Path(line).resolve().relative_to(root).as_posix().lower())
    report, bad = {}, False
    referenced_paths = {}
    present = {}
    for relative in args.reference:
        text = inside(root, relative).read_text(errors="replace")
        missing, unshared = {}, []
        for prop, guid in re.findall(r"(?<!\w)(\w+|-)\s*:?\s*\{fileID: -?\d+, guid: ([0-9a-fA-F]{32})", text):
            guid = guid.lower()
            if guid.startswith("0000000000000000"):
                continue
            meta = owners.get(guid)
            if meta is not None and guid not in present:
                present[guid] = meta.exists() and Path(str(meta)[:-5]).exists()
            if meta is None or not present[guid]:
                entry = missing.setdefault(guid, {"properties": set(), "count": 0})
                entry["properties"].add("list item" if prop == "-" else prop)
                entry["count"] += 1
            if meta is not None and private:
                if guid not in referenced_paths:
                    referenced_paths[guid] = meta.relative_to(root).as_posix()
                meta = referenced_paths[guid]
                if meta.lower() in private or meta[:-5].lower() in private:
                    unshared.append(meta[:-5])
        report[relative] = {"missing": {g: {"properties": sorted(v["properties"]), "count": v["count"]}
                                        for g, v in sorted(missing.items())},
                            "private": sorted(set(unshared))}
        bad = bad or bool(missing) or bool(unshared)
    print(json.dumps(report, indent=2))
    return bad


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    subs = parser.add_subparsers(dest="command", required=True)
    for name in ("snapshot", "check", "guids", "closure"):
        sub = subs.add_parser(name)
        sub.add_argument("--root", type=Path, required=True)
        if name in ("snapshot", "check"):
            sub.add_argument("--backup", type=Path, required=True)
        if name == "snapshot":
            sub.add_argument("--include", action="append", default=[])
        if name in ("guids", "closure"):
            sub.add_argument("--reference", action="append", default=[])
        if name == "closure":
            sub.add_argument("--no-cm", action="store_true", help="skip the UVCS private-file check")
    args = parser.parse_args()
    try:
        return int(bool(globals()[args.command](args)))
    except (OSError, ValueError, ET.ParseError, subprocess.CalledProcessError) as error:
        print(str(error), file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
