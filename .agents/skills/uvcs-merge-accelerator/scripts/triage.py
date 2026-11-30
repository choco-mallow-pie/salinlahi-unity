#!/usr/bin/env python3
"""Offline conservative path/identity triage. Never executes cm or authorizes a merge."""
import argparse
import json
import re
from pathlib import Path


def classify(m):
    blocked, review = [], []
    try:
        if m['schema'] != 1 or not isinstance(m['repository'], str) or not m['repository'].strip():
            raise ValueError('invalid schema/repository')
        for head in (m['base'], m['source']['head'], m['destination']['head']):
            if not isinstance(head, str) or not re.fullmatch(r'cs:\d+', head):
                raise ValueError('invalid pinned changeset')
        for k in ('inventory_complete','heads_verified','workspace_safe','locks_clear'):
            if m.get(k) is not True: blocked.append(k + ' not established')
        if m.get('pending_work') is not False: review.append('pending or unknown work')
        if m['preview']['status'] != 'clean' or not isinstance(m['preview'].get('evidence'), str) or not m['preview']['evidence'].strip():
            blocked.append('native preview not clean/evidenced')
        def side(obj):
            paths, ids = set(), set()
            if not isinstance(obj['branch'], str) or not obj['branch'].startswith('br:/'):
                raise ValueError('invalid branch')
            if not isinstance(obj['changes'], list): raise ValueError('changes must be a list')
            for c in obj['changes']:
                op = c['op']
                if op not in ('A','M','D','R'): raise ValueError('unknown operation')
                if op != 'M': review.append('add/delete/move requires review')
                if not c.get('item_id'): review.append('unknown item identity')
                else: ids.add(str(c['item_id']))
                for p in [c['path']] + ([c['old_path']] if op == 'R' else []):
                    if not isinstance(p, str) or not p or '\\' in p or ':' in p or any(x in ('','.','..') for x in p.split('/')):
                        raise ValueError('non-normalized path')
                    q = p.casefold()
                    paths.add(q)
                    if not (q.endswith('.cs') and q.startswith('assets/') or q.endswith(('.md','.txt')) and q.startswith('docs/')):
                        review.append('asset/settings/other: ' + p)
            return paths, ids
        a, ai = side(m['source']); b, bi = side(m['destination'])
        def ancestors(p):
            parts = p.split('/')
            return ('/'.join(parts[:i]) for i in range(1, len(parts)+1))
        overlap = sorted({x+' <> '+y for x in a for y in ancestors(x) if y in b} | {x+' <> '+y for y in b for x in ancestors(y) if x in a})
        if overlap: review.append('path overlap: ' + ', '.join(overlap))
        if ai & bi: review.append('item identity overlap: ' + ', '.join(sorted(ai & bi)))
    except (KeyError, TypeError, ValueError, AttributeError) as e:
        blocked.append('invalid manifest: ' + str(e))
    return {'lane': 'BLOCKED' if blocked else 'REVIEW' if review else 'FAST_CANDIDATE', 'blockers': sorted(set(blocked)), 'review': sorted(set(review)), 'note':'Advisory only; independently verify native preview, identity, dependencies, authorization and required QA.'}


def main():
    p = argparse.ArgumentParser(description=__doc__); p.add_argument('manifest'); args = p.parse_args()
    try: result = classify(json.loads(Path(args.manifest).read_text(encoding='utf-8')))
    except (OSError, ValueError) as e: result = {'lane':'BLOCKED','blockers':[str(e)]}
    print(json.dumps(result, indent=2)); return 2 if result['lane']=='BLOCKED' else 0

if __name__ == '__main__':
    raise SystemExit(main())
