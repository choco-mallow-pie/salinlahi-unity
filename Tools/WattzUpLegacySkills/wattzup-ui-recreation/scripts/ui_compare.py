"""Compare a Unity Game-view capture with the reference (both 1920x1080). Run with `python -I`.

  python -I ui_compare.py REF CAPTURE SPEC.json [SHEET.png]

SPEC.json:
  {"ink":    [{"name": "title", "box": [435,160,840,225], "fg": "#FFF3E0", "tol": 90}, ...],
   "points": [[600,240], [660,262], ...],
   "crops":  [[395,115,1525,965], ...]}

ink    -> ink-box delta (x0,y0,x1,y1) per item; aim for |d| <= 2 px
points -> reference vs capture colour; opaque fills should match exactly
crops  -> optional side-by-side sheet (reference left, capture right) for a visual pass
"""
import json, sys
import numpy as np
from PIL import Image

def ink(im, b, fg, tol):
    x0, y0, x1, y1 = b; m = np.abs(im[y0:y1, x0:x1] - fg).sum(2) < tol
    ys, xs = np.nonzero(m)
    return None if len(xs) == 0 else (int(x0 + xs.min()), int(y0 + ys.min()), int(x0 + xs.max() + 1), int(y0 + ys.max() + 1))

def main(ref_path, cap_path, spec_path, sheet=None):
    R, C = Image.open(ref_path).convert('RGB'), Image.open(cap_path).convert('RGB')
    if R.size != C.size: sys.exit(f'size mismatch {R.size} vs {C.size}: capture with --width 1920 --height 1080 --max_resolution 1920')
    r, c = np.asarray(R), np.asarray(C)
    spec = json.load(open(spec_path, encoding='utf-8'))
    for it in spec.get('ink', []):
        fg = np.array([int(it['fg'].lstrip('#')[i:i + 2], 16) for i in (0, 2, 4)], float)
        a, b = ink(r, it['box'], fg, it.get('tol', 90)), ink(c, it['box'], fg, it.get('tol', 90))
        d = None if not (a and b) else tuple(q - p for p, q in zip(a, b))
        flag = '' if d and max(map(abs, d)) <= 2 else '  <-- check'
        print(f"{it['name']:12s} ref={a} cap={b} d={d}{flag}")
    hx = lambda v: '#%02X%02X%02X' % tuple(int(q) for q in v)
    for x, y in spec.get('points', []):
        print(f'point {x},{y}: ref {hx(r[y, x])} cap {hx(c[y, x])}')
    if sheet and spec.get('crops'):
        rows = []
        for b in spec['crops']:
            a2, b2 = R.crop(b), C.crop(b); s = min(1.0, 900 / a2.width)
            a2 = a2.resize((int(a2.width * s), int(a2.height * s))); b2 = b2.resize(a2.size)
            row = Image.new('RGB', (a2.width * 2 + 10, a2.height), (255, 0, 255)); row.paste(a2, (0, 0)); row.paste(b2, (a2.width + 10, 0)); rows.append(row)
        out = Image.new('RGB', (max(x.width for x in rows), sum(x.height + 6 for x in rows)), (255, 0, 255)); y = 0
        for row in rows: out.paste(row, (0, y)); y += row.height + 6
        out.save(sheet); print('sheet', sheet)

if __name__ == '__main__':
    main(*sys.argv[1:5]) if len(sys.argv) >= 4 else print(__doc__)
