import copy
import json
import unittest
from pathlib import Path
from triage import classify

class TriageTests(unittest.TestCase):
    def setUp(self):
        self.m = json.loads((Path(__file__).resolve().parents[1]/'references/manifest.example.json').read_text())
        self.m.update(inventory_complete=True,heads_verified=True,workspace_safe=True,locks_clear=True,pending_work=False,preview={'status':'clean','evidence':'fixture'})
    def test_disjoint(self):
        self.assertEqual(classify(self.m)['lane'],'FAST_CANDIDATE')
    def test_stale(self):
        self.m['heads_verified']=False
        self.assertEqual(classify(self.m)['lane'],'BLOCKED')
    def test_conflicts(self):
        self.m['preview']['status']='conflicts'
        self.assertEqual(classify(self.m)['lane'],'BLOCKED')
    def test_dirty(self):
        self.m['pending_work']=True
        self.assertEqual(classify(self.m)['lane'],'REVIEW')
    def test_overlap(self):
        self.m['destination']['changes']=[{'op':'M','path':'assets/_salinlahi/scripts/example.CS','item_id':'different'}]
        self.assertIn('path overlap',str(classify(self.m)['review']))
    def test_identity(self):
        self.m['destination']['changes'][0]['item_id']='example-1'
        self.assertIn('item identity overlap',str(classify(self.m)['review']))
    def test_rename(self):
        self.m['destination']['changes']=[{'op':'R','path':'Docs/Other.md','old_path':'Assets/_Salinlahi/Scripts/Example.cs','item_id':'different'}]
        self.assertEqual(classify(self.m)['lane'],'REVIEW')
        self.assertIn('path overlap',str(classify(self.m)['review']))
    def test_ancestor(self):
        self.m['destination']['changes']=[{'op':'D','path':'Assets/_Salinlahi/Scripts','item_id':'different'}]
        self.assertIn('path overlap',str(classify(self.m)['review']))
    def test_asset(self):
        self.m['destination']['changes'][0]['path']='Assets/Scene.unity'
        self.assertEqual(classify(self.m)['lane'],'REVIEW')
    def test_invalid(self):
        self.m['source']['changes'][0]['path']='../secret'
        self.assertEqual(classify(self.m)['lane'],'BLOCKED')
    def test_preview_evidence(self):
        self.m['preview']['evidence']=None
        self.assertEqual(classify(self.m)['lane'],'BLOCKED')
    def test_unknown_identity(self):
        self.m['source']['changes'][0].pop('item_id')
        self.assertEqual(classify(self.m)['lane'],'REVIEW')
if __name__=='__main__': unittest.main()
