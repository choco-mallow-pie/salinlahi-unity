#!/usr/bin/env python3
"""Temporary repository tests for the safe-merge preflight."""
from pathlib import Path
import json
import subprocess
import sys
import tempfile
import unittest

SCRIPT=Path(__file__).with_name("preflight.py")

def run(cwd,*args,check=True):
    p=subprocess.run(list(args),cwd=str(cwd),capture_output=True,text=True)
    if check and p.returncode:
        raise RuntimeError(f"command failed: {args!r}: {p.stderr}")
    return p

class SafeMergePreflight(unittest.TestCase):
    def test_equal_dirty_and_behind(self):
        with tempfile.TemporaryDirectory() as td:
            repo=Path(td)/"repo"
            repo.mkdir()
            run(repo,"git","init","-b","main")
            run(repo,"git","config","user.name","Preflight Checker")
            run(repo,"git","config","user.email","test@example.invalid")
            run(repo,"git","remote","add","origin","https://github.com/choco-mallow-pie/salinlahi-unity.git")
            (repo/"README.md").write_text("baseline\n")
            run(repo,"git","add","README.md")
            run(repo,"git","commit","-m","initial")
            run(repo,"git","update-ref","refs/remotes/origin/main","HEAD")
            x=run(repo,sys.executable,str(SCRIPT),"--repo",str(repo))
            self.assertTrue(json.loads(x.stdout)["ok"])
            self.assertEqual(json.loads(x.stdout)["history"],"equal")
            (repo/"untracked.txt").write_text("important data\n")
            x=run(repo,sys.executable,str(SCRIPT),"--repo",str(repo),check=False)
            self.assertEqual(x.returncode,2)
            self.assertTrue(json.loads(x.stdout)["dirty"])
            self.assertTrue((repo/"untracked.txt").is_file())
            (repo/"untracked.txt").unlink()
            run(repo,"git","commit","--allow-empty","-m","new remote commit")
            run(repo,"git","update-ref","refs/remotes/origin/main","HEAD")
            run(repo,"git","reset","--soft","HEAD~1")
            x=run(repo,sys.executable,str(SCRIPT),"--repo",str(repo))
            self.assertEqual(json.loads(x.stdout)["history"],"behind_fast_forward")
            self.assertIn("--ff-only",json.loads(x.stdout)["decision"])
            self.assertTrue(json.loads(x.stdout)["ok"])

if __name__=="__main__":
    unittest.main()
