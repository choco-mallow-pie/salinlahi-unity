"""Map renderer GameObject names to material GUIDs in a Unity scene file, and say which GUIDs exist on disk.
usage: python -I scene_materials.py PROJECT SCENE [SCENE2 ...] RENDERER_NAME [...]   (read-only)
Compare the current scene with a previous revision (cm cat) or an author backup scene to map a missing GUID to its file."""
import os, re, sys
def guid_index(root):
    idx = {}
    for base, dirs, files in os.walk(root):
        dirs[:] = [d for d in dirs if d not in ('Library', 'Temp', 'Logs', '.plastic', 'obj')]
        for f in files:
            if f.endswith('.meta'):
                try:
                    m = re.search(r'^guid: ([0-9a-f]{32})', open(os.path.join(base, f), encoding='utf-8', errors='ignore').read(), re.M)
                except OSError: continue
                if m: idx[m.group(1)] = os.path.relpath(os.path.join(base, f[:-5]), root)
    return idx
def renderers(path):
    text = open(path, encoding='utf-8', errors='ignore').read()
    docs = re.split(r'^--- !u!(\d+) &(-?\d+).*$', text, flags=re.M)
    names, mats = {}, {}
    for i in range(1, len(docs) - 2, 3):
        cls, fid, body = docs[i], docs[i + 1], docs[i + 2]
        if cls == '1':
            m = re.search(r'm_Name: (.*)', body); names[fid] = m.group(1).strip() if m else '?'
        elif cls in ('23', '137'):
            go = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', body)
            block = re.search(r'm_Materials:\n((?:\s+- .*\n)+)', body)
            if go and block: mats.setdefault(go.group(1), []).append(re.findall(r'guid: ([0-9a-f]{32})', block.group(1)) or ['(fileID-only/none)'])
    return {names.get(g, g): v for g, v in mats.items()}
root, scenes, wanted = sys.argv[1], [a for a in sys.argv[2:] if a.endswith('.unity')], [a for a in sys.argv[2:] if not a.endswith('.unity')]
idx = guid_index(root)
for s in scenes:
    print('==', s); r = renderers(s)
    for n in wanted:
        for mats in r.get(n, [['(not found)']]):
            print(f'  {n}: ' + ', '.join(f"{g[:8]}={idx.get(g, 'MISSING')}" for g in mats))
