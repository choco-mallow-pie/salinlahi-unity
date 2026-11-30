"""Run with: python -m unittest discover -s scripts -p test_merge_audit.py"""
import argparse
import contextlib
import io
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import time
import unittest
from unittest.mock import patch

import merge_audit as audit


class MergeAuditTest(unittest.TestCase):
    def test_snapshot_detects_work_and_backup_changes_and_rejects_unsafe_paths(self):
        with tempfile.TemporaryDirectory() as folder, contextlib.redirect_stdout(io.StringIO()):
            parent = Path(folder)
            root = parent / "project"
            root.mkdir()
            (root / "scene.unity").write_bytes(b"local authored work")
            (root / "private.md").write_bytes(b"uncommitted session")
            args = argparse.Namespace(root=root, backup=parent / "backup", include=["private.md"])
            status = b"<StatusOutput><Changes><Change><Path>scene.unity</Path><Type>CH</Type></Change></Changes></StatusOutput>"
            with patch.object(subprocess, "run", return_value=subprocess.CompletedProcess([], 0, stdout=status)):
                audit.snapshot(args)
                self.assertFalse(audit.check(args))
                (root / "scene.unity").write_bytes(b"concurrent edit")
                self.assertTrue(audit.check(args))
                (root / "scene.unity").write_bytes(b"local authored work")
                (args.backup / "files/private.md").write_bytes(b"corrupted recovery")
                self.assertTrue(audit.check(args))
                with self.assertRaises(FileExistsError):
                    audit.snapshot(args)
                args.backup = root / "nested-backup"
                with self.assertRaises(ValueError):
                    audit.snapshot(args)
                args.backup = parent / "second-backup"
                args.include = ["../outside.md"]
                with self.assertRaises(ValueError):
                    audit.snapshot(args)

    def test_guid_audit_distinguishes_duplicate_ownership_from_external_candidates(self):
        with tempfile.TemporaryDirectory() as folder, contextlib.redirect_stdout(io.StringIO()):
            root = Path(folder)
            assets = root / "Assets"
            assets.mkdir()
            guid = "a" * 32
            (assets / "one.meta").write_text("guid: " + guid)
            (assets / "test.unity").write_text("guid: " + "b" * 32)
            args = argparse.Namespace(root=root, reference=["Assets/test.unity"])
            self.assertFalse(audit.guids(args))
            (assets / "two.meta").write_text("guid: " + guid)
            self.assertTrue(audit.guids(args))

    def test_closure_resolves_packages_and_flags_missing_and_private_assets(self):
        with tempfile.TemporaryDirectory() as folder, contextlib.redirect_stdout(io.StringIO()):
            root = Path(folder)
            (root / "Assets").mkdir()
            (root / "Library/PackageCache/pkg").mkdir(parents=True)
            shader, mat, gone = "c" * 32, "d" * 32, "e" * 32
            (root / "Library/PackageCache/pkg/Lit.shader").write_text("shader")
            (root / "Library/PackageCache/pkg/Lit.shader.meta").write_text("guid: " + shader)
            (root / "Assets/Wall.mat").write_text("material")
            (root / "Assets/Wall.mat.meta").write_text("guid: " + mat)
            (root / "Assets/scene.unity").write_text(
                f"  m_Shader: {{fileID: 4800000, guid: {shader}, type: 3}}\n  m_Materials:\n"
                f"  - {{fileID: 2100000, guid: {mat}, type: 2}}\n  - {{fileID: 2100000, guid: {gone}, type: 2}}\n")
            args = argparse.Namespace(root=root, reference=["Assets/scene.unity"], no_cm=False)
            clean = subprocess.CompletedProcess([], 0, stdout="")
            with patch.object(subprocess, "run", return_value=clean):
                self.assertTrue(audit.closure(args))  # gone is missing; the package shader resolves
            (root / "Assets/scene.unity").write_text(f"  - {{fileID: 2100000, guid: {mat}, type: 2}}\n")
            with patch.object(subprocess, "run", return_value=clean):
                self.assertFalse(audit.closure(args))
            unshared = subprocess.CompletedProcess([], 0, stdout=str(root / "Assets/Wall.mat") + "\n")
            with patch.object(subprocess, "run", return_value=unshared):
                self.assertTrue(audit.closure(args))  # present locally but private: teammates get pink

    def test_closure_handles_long_serialized_lines_and_still_reports_references(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "Assets").mkdir()
            missing = "f" * 32
            (root / "Assets/scene.unity").write_text(
                "  data: " + "a" * 100000 + "\n"
                + f"  m_Mesh: {{fileID: 43, guid: {missing}, type: 3}}\n")
            output = io.StringIO()
            start = time.monotonic()
            with contextlib.redirect_stdout(output):
                self.assertTrue(audit.closure(argparse.Namespace(
                    root=root, reference=["Assets/scene.unity"], no_cm=True)))
            self.assertLess(time.monotonic() - start, 5)
            self.assertIn(missing, output.getvalue())
            self.assertIn("m_Mesh", output.getvalue())

    def test_closure_scans_fresh_metadata_and_multiple_references(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder).resolve()
            assets = root / "Assets"
            package = root / "Library/PackageCache/pkg"
            assets.mkdir()
            package.mkdir(parents=True)
            local, pkg, missing = "a" * 32, "b" * 32, "c" * 32
            meta = assets / "Local.mat.meta"
            (assets / "Local.mat").write_text("material")
            meta.write_text("guid: " + local)
            # Assets wins over the later package duplicate, even if only it is private.
            (package / "Duplicate.meta").write_text("guid: " + local)
            (package / "Shader.meta").write_text("guid: " + pkg)
            (package / "Duplicate").write_text("duplicate")
            (package / "Shader").write_text("shader")
            (assets / "one.unity").write_text(
                f"m_Mat: {{fileID: 1, guid: {local}}}\n"
                f"- {{fileID: 2, guid: {missing}}}\n"
                f"m_Lost: {{fileID: 3, guid: {missing}}}\n")
            (assets / "two.prefab").write_text(
                f"m_Shader: {{fileID: 4, guid: {pkg}}}\n"
                "m_Builtin: {fileID: 5, guid: 0000000000000000ffffffffffffffff}\n"
                + f"m_Mat: {{fileID: 1, guid: {local}}}\n" * 100)
            args = argparse.Namespace(root=root, reference=["Assets/one.unity", "Assets/two.prefab"], no_cm=False)
            status = subprocess.CompletedProcess([], 0, stdout=str(meta) + "\n")

            def run():
                output = io.StringIO()
                with patch.object(subprocess, "run", return_value=status), contextlib.redirect_stdout(output):
                    bad = audit.closure(args)
                return bad, json.loads(output.getvalue())

            bad, report = run()
            self.assertTrue(bad)
            self.assertEqual(report["Assets/one.unity"], {
                "missing": {missing: {"properties": ["list item", "m_Lost"], "count": 2}},
                "private": ["Assets/Local.mat"]})
            self.assertEqual(report["Assets/two.prefab"], {"missing": {}, "private": ["Assets/Local.mat"]})

            # A later duplicate must not mask the missing asset of the first owner.
            (assets / "Local.mat").unlink()
            _, report = run()
            self.assertIn(local, report["Assets/one.unity"]["missing"])
            self.assertEqual(report["Assets/one.unity"]["private"], ["Assets/Local.mat"])
            (assets / "Local.mat").write_text("material")

            # New and removed metadata must be reflected on the next invocation.
            (assets / "Found.meta").write_text("guid: " + missing)
            (assets / "Found").write_text("found")
            (package / "Shader.meta").unlink()
            _, report = run()
            self.assertEqual(report["Assets/one.unity"]["missing"], {})
            self.assertIn(pkg, report["Assets/two.prefab"]["missing"])

            # Editing the original owner changes resolution to the package duplicate.
            meta.write_text("guid: " + "d" * 32)
            _, report = run()
            self.assertEqual(report["Assets/one.unity"]["private"], [])

            args.no_cm = True
            with patch.object(subprocess, "run", side_effect=AssertionError("cm must be skipped")):
                with contextlib.redirect_stdout(io.StringIO()):
                    self.assertTrue(audit.closure(args))  # missing package shader still fails

    def test_closure_rejects_missing_assets_including_packages_and_accepts_folders(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder).resolve()
            assets, package = root / "Assets", root / "Library/PackageCache/pkg"
            assets.mkdir()
            package.mkdir(parents=True)
            local, pkg, directory = "a" * 32, "b" * 32, "c" * 32
            (assets / "Missing.mat.meta").write_text("guid: " + local)
            (package / "Missing.shader.meta").write_text("guid: " + pkg)
            (assets / "Folder").mkdir()
            (assets / "Folder.meta").write_text("guid: " + directory)
            (assets / "scene.unity").write_text(
                f"m_First: {{fileID: 1, guid: {local}}}\n"
                f"- {{fileID: 2, guid: {local}}}\n"
                f"m_Shader: {{fileID: 3, guid: {pkg}}}\n"
                f"m_Folder: {{fileID: 4, guid: {directory}}}\n")
            args = argparse.Namespace(root=root, reference=["Assets/scene.unity"], no_cm=False)
            status = subprocess.CompletedProcess([], 0, stdout=str(assets / "Missing.mat.meta") + "\n")
            output = io.StringIO()
            with patch.object(subprocess, "run", return_value=status), contextlib.redirect_stdout(output):
                self.assertTrue(audit.closure(args))
            self.assertEqual(json.loads(output.getvalue())["Assets/scene.unity"], {
                "missing": {
                    local: {"properties": ["list item", "m_First"], "count": 2},
                    pkg: {"properties": ["m_Shader"], "count": 1}},
                "private": ["Assets/Missing.mat"]})
            argv = ["merge_audit.py", "closure", "--root", str(root),
                    "--reference", "Assets/scene.unity", "--no-cm"]
            with patch.object(sys, "argv", argv), contextlib.redirect_stdout(io.StringIO()):
                self.assertEqual(audit.main(), 1)
                (assets / "Missing.mat").write_text("material")
                (package / "Missing.shader").write_text("shader")
                self.assertEqual(audit.main(), 0)

    def test_closure_errors_keep_nonzero_exit(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "Assets").mkdir()
            (root / "Assets/scene.unity").write_text("")
            argv = ["merge_audit.py", "closure", "--root", str(root),
                    "--reference", "Assets/scene.unity"]
            with patch.object(sys, "argv", argv), contextlib.redirect_stderr(io.StringIO()):
                with patch.object(subprocess, "run", side_effect=subprocess.CalledProcessError(1, "cm")):
                    self.assertEqual(audit.main(), 2)
                # A metadata read error must fail even when the reference is empty.
                (root / "Assets/broken.meta").mkdir()
                with patch.object(subprocess, "run", return_value=subprocess.CompletedProcess([], 0, stdout="")):
                    self.assertEqual(audit.main(), 2)


if __name__ == "__main__":
    unittest.main()
