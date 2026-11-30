"""Measure a 1920x1080 UI reference image. Run with `python -I`.

  colors  REF x,y [x,y ...]                      hex colour at each point
  scan    REF row|col FIXED LO HI [THRESH]        positions where colour changes (edges, borders)
  radius  REF LEFT TOP OUTSIDE_HEX [THRESH]       corner radius of a box from its top-left corner
  text    REF FONT SIZE_HINT "TEXT" x0,y0,x1,y1 FG_HEX [TOL]
          fits font size from the ink width inside the box, prints the TMP rect origin
          (rect top = ascender line, as TMP Top alignment places it) and the ink box
  image   REF SPRITE x0,y0,x1,y1 BG_HEX MIN MAX [--opaque]
          least-squares size/position of a sprite over a flat background
          (--opaque: compare only opaque sprite pixels, for art on a gradient/glow)
"""
import sys
import numpy as np
from PIL import Image, ImageFont

def load(path): return np.asarray(Image.open(path).convert('RGB')).astype(float)
def hx(c): return '#%02X%02X%02X' % tuple(int(v) for v in c)
def rgb(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)
def box(s): return tuple(int(float(v)) for v in s.split(','))

def ink(im, b, fg, tol=90):
    x0, y0, x1, y1 = b; m = np.abs(im[y0:y1, x0:x1] - fg).sum(2) < tol
    ys, xs = np.nonzero(m)
    return None if len(xs) == 0 else (x0 + xs.min(), y0 + ys.min(), x0 + xs.max() + 1, y0 + ys.max() + 1)

def main(a):
    cmd, im = a[0], load(a[1])
    if cmd == 'colors':
        for p in a[2:]:
            x, y = box(p); print(p, hx(im[y, x]))
    elif cmd == 'scan':
        axis, fixed, lo, hi = a[2], int(a[3]), int(a[4]), int(a[5]); t = float(a[6]) if len(a) > 6 else 18
        prev = None
        for i in range(lo, hi):
            c = im[fixed, i] if axis == 'row' else im[i, fixed]
            if prev is not None and np.abs(c - prev).max() > t: print(i, hx(c))
            prev = c
    elif cmd == 'radius':
        left, top, out = int(a[2]), int(a[3]), rgb(a[4]); t = float(a[5]) if len(a) > 5 else 30
        ins = []
        for dy in range(40):
            row = np.abs(im[top + dy, left:left + 40] - out).sum(1) > t
            ins.append(int(np.argmax(row)) if row.any() else None)
        best = min(((sum((R - np.sqrt(max(0, R * R - (R - dy - .5) ** 2)) - v) ** 2
                         for dy, v in enumerate(ins) if v is not None and dy <= R), R) for R in range(2, 45)))
        print('radius', best[1], 'insets', ins[:16])
    elif cmd == 'text':
        font, hint, text, b, fg = a[2], float(a[3]), a[4], box(a[5]), rgb(a[6]); tol = float(a[7]) if len(a) > 7 else 90
        k = ink(im, b, fg, tol)
        if k is None: sys.exit('no ink: widen the box or raise TOL')
        w = k[2] - k[0]
        size = min((abs((lambda bb: bb[2] - bb[0])(ImageFont.truetype(font, s / 10).getbbox(text)) - w), s / 10)
                   for s in range(int(hint * 5), int(hint * 20)))[1]
        bb = ImageFont.truetype(font, size).getbbox(text)
        print(f'size={size} ink={tuple(int(q) for q in k)} inkW={w} pilW={bb[2] - bb[0]} inkH={k[3] - k[1]} pilH={bb[3] - bb[1]} '
              f'rectLeft={k[0] - bb[0]} rectTop={k[1] - bb[1]} inkCenterX={(k[0] + k[2]) / 2}')
        print('  (height mismatch => wrong font/weight; centred text: use inkCenterX)')
    elif cmd == 'image':
        spr = Image.open(a[2]).convert('RGBA'); x0, y0, x1, y1 = box(a[3]); bg = rgb(a[4]); lo, hi = int(a[5]), int(a[6])
        opaque = '--opaque' in a; tgt = im[y0:y1, x0:x1]; best = None
        c = diff = previous = None
        for s in range(lo, hi + 1):
            sp = np.asarray(spr.resize((s, s), Image.LANCZOS)).astype(float)
            if opaque:
                ys, xs = np.nonzero(sp[..., 3] > 250); col = sp[ys, xs, :3]
            else:
                al = sp[..., 3:] / 255
                blended = sp[..., :3] * al + bg * (1 - al)
            for ox in range(x0 - 6, x1 - s + 7):
                for oy in range(y0 - 6, y1 - s + 7):
                    if opaque:
                        yy, xx = oy + ys, ox + xs
                        if yy.min() < 0 or xx.min() < 0 or yy.max() >= im.shape[0] or xx.max() >= im.shape[1]: continue
                        e = ((im[yy, xx] - col) ** 2).mean()
                    else:
                        if c is None:
                            c = np.tile(bg, (y1 - y0, x1 - x0, 1))
                            if c.shape == tgt.shape: diff = np.empty_like(c)
                        # Restore the last footprint before placing the next candidate.
                        if previous is not None:
                            px0, py0, px1, py1 = previous
                            c[py0:py1, px0:px1] = bg
                        cx0, cy0, cx1, cy1 = max(ox, x0), max(oy, y0), min(ox + s, x1), min(oy + s, y1)
                        if cx1 <= cx0 or cy1 <= cy0:
                            previous = None
                            continue
                        previous = (cx0 - x0, cy0 - y0, cx1 - x0, cy1 - y0)
                        c[cy0 - y0:cy1 - y0, cx0 - x0:cx1 - x0] = blended[cy0 - oy:cy1 - oy, cx0 - ox:cx1 - ox]
                        if diff is None:
                            e = ((c - tgt) ** 2).mean()
                        else:
                            np.subtract(c, tgt, out=diff)
                            np.square(diff, out=diff)
                            e = diff.mean()
                    if best is None or e < best[0]: best = (e, s, ox, oy)
        print(f'size={best[1]} topLeft=({best[2]},{best[3]}) mse={best[0]:.1f}  (mse < ~10 => same art)')
    else:
        print(__doc__)

if __name__ == '__main__':
    main(sys.argv[1:]) if len(sys.argv) > 2 else print(__doc__)
