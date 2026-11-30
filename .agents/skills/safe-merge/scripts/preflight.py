#!/usr/bin/env python3
"""Read-only Git merge preflight for the Salinlahi Unity repository."""
import argparse
import json
from pathlib import Path
import subprocess

def git(root,*args):
    try:
        p=subprocess.run(["git","-C",str(root),*args],capture_output=True,text=True,timeout=35)
        return p.returncode,p.stdout.strip()
    except (OSError,subprocess.TimeoutExpired):
        return 99,""

def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--repo",default=".")
    ap.add_argument("--remote",default="origin")
    ap.add_argument("--branch",default="main")
    ap.add_argument("--fetch",action="store_true")
    a=ap.parse_args()
    p=Path(a.repo).resolve()
    rc,root=git(p,"rev-parse","--show-toplevel")
    if rc or Path(root).resolve()!=p:
        print(json.dumps({"ok":False,"error":"not exact Git worktree root"}))
        return 2
    rc,url=git(p,"remote","get-url",a.remote)
    if rc or "choco-mallow-pie/salinlahi-unity" not in url.lower():
        print(json.dumps({"ok":False,"error":"unexpected Git remote"}))
        return 2
    if a.fetch and git(p,"fetch",a.remote,a.branch)[0]:
        print(json.dumps({"ok":False,"error":"Git fetch failed"}))
        return 2
    rc,head=git(p,"rev-parse","HEAD")
    rc2,ref=git(p,"rev-parse","--verify","refs/remotes/"+a.remote+"/"+a.branch)
    if rc or rc2:
        print(json.dumps({"ok":False,"error":"HEAD or remote tracking ref unavailable"}))
        return 2
    rc,branch=git(p,"branch","--show-current")
    rc,status=git(p,"status","--porcelain=v1","--untracked-files=normal")
    dirty=bool(status) or rc!=0
    tracking="refs/remotes/"+a.remote+"/"+a.branch
    h_ancestor=git(p,"merge-base","--is-ancestor","HEAD",tracking)[0]==0
    r_ancestor=git(p,"merge-base","--is-ancestor",tracking,"HEAD")[0]==0
    history="equal" if h_ancestor and r_ancestor else ("behind_fast_forward" if h_ancestor else ("ahead" if r_ancestor else "diverged"))
    decision=("stop: preserve dirty changes" if dirty else
              "stop: diverged commits require a supervised merge" if history=="diverged" else
              "fast-forward available: git merge --ff-only "+a.remote+"/"+a.branch if history=="behind_fast_forward" else
              "already synchronized" if history=="equal" else
              "ahead: preserve local commits and review before push")
    report=dict(project=str(p),branch=branch,head=head,remote_ref=ref,dirty=dirty,changed_entries=len(status.splitlines()),history=history,decision=decision,ok=not(dirty or history=="diverged"))
    print(json.dumps(report,indent=2))
    return 0 if report["ok"] else 2

if __name__=="__main__":
    raise SystemExit(main())
