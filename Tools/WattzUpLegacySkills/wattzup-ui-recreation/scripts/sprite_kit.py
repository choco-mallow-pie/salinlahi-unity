"""Sprite primitives for recreating WattzUp reference UI. Textures are 2x (K); arguments are 1x UI units.

Import from your own generator (keep generators in the scratchpad, not in Assets):
    import sys; sys.path.insert(0, r'<skill>/scripts'); from sprite_kit import *
Self-check:  python -I sprite_kit.py <out_dir>

Linear colour space (WattzUp): Unity blends UI in linear light, so a translucent sprite built from sRGB-sampled
colours looks brighter than the reference. Prefer opaque fills; bake glows over a known flat backdrop with
baked_radial(); keep low-alpha bright overlays to a minimum (8-bit alpha bands near black).
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

K, SS = 2, 4  # texture scale, supersampling

def hexc(h, a=255):
    h = h.lstrip('#'); return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)

def rrect(w, h, r, fill, border=0, bcol=None, margin=0):
    """Rounded rect (optionally bordered). 9-slice border in texture px = (margin + r + 2) * K."""
    s = K * SS; W, H = int((w + 2 * margin) * s), int((h + 2 * margin) * s); m = margin * s
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    if border:
        d.rounded_rectangle([m, m, m + w * s - 1, m + h * s - 1], r * s, fill=bcol); b = border * s
        d.rounded_rectangle([m + b, m + b, m + w * s - 1 - b, m + h * s - 1 - b], max(0, r - border) * s, fill=fill)
    else:
        d.rounded_rectangle([m, m, m + w * s - 1, m + h * s - 1], r * s, fill=fill)
    return img.resize((W // SS, H // SS), Image.LANCZOS)

def glow_panel(w, h, r, fill, border, bcol, glow_hex, margin=28, blur=10, strength=.22):
    """Panel with a soft outer glow (e.g. the mint modal). Image rect = panel rect grown by `margin`."""
    body = rrect(w, h, r, fill, border, bcol, margin)
    a = np.asarray(rrect(w, h, r, (255, 255, 255, 255), margin=margin).split()[3].filter(ImageFilter.GaussianBlur(blur * K))).astype(float) * strength
    g = Image.fromarray(np.dstack([np.full(a.shape, c, np.uint8) for c in hexc(glow_hex)[:3]] + [a.clip(0, 255).astype(np.uint8)]), 'RGBA')
    g.alpha_composite(body); return g

def vgradient_rrect(w, h, r, top_hex, bottom_hex):
    """Fixed-size button with a vertical gradient (use Image.Type.Simple at exactly w x h)."""
    t = np.linspace(0, 1, h * K)[:, None]; out = np.zeros((h * K, w * K, 4), np.uint8)
    for i, (a, b) in enumerate(zip(hexc(top_hex)[:3], hexc(bottom_hex)[:3])): out[..., i] = a + (b - a) * t
    out[..., 3] = np.asarray(rrect(w, h, r, (255, 255, 255, 255)).split()[3]); return Image.fromarray(out, 'RGBA')

def glyph(size, fn, blur=0.0, glow=0.0):
    """White mask sprite from fn(u, v) on [-1, 1]^2 (tint it in Unity). Optional soft halo."""
    n = size * K * SS; yy, xx = np.mgrid[0:n, 0:n]; u = (xx + .5) / n * 2 - 1; v = (yy + .5) / n * 2 - 1
    m = Image.fromarray((fn(u, v).astype(float) * 255).astype(np.uint8), 'L').resize((size * K,) * 2, Image.LANCZOS)
    a = np.asarray(m).astype(float)
    if blur: a = np.maximum(a, np.asarray(m.filter(ImageFilter.GaussianBlur(blur * K))).astype(float) * glow)
    return Image.fromarray(np.dstack([np.full(a.shape, 255, np.uint8)] * 3 + [a.clip(0, 255).astype(np.uint8)]), 'RGBA')

def sparkle_fn(p=.46, span=.95):
    """Concave 4-point sparkle; p ~ .46 matches the item-review stage sparkles."""
    return lambda u, v: (np.abs(u / span) ** p + np.abs(v / span) ** p) <= 1

def star_fn(ratio=.5, shift=.05):
    """Five-point star (inner/outer radius ratio). Fills ~18x17.5 of a 20px sprite; place at 22px."""
    a1 = math.pi / 5
    def f(u, v):
        v = v + shift; ang = np.arctan2(u, -v); rad = np.hypot(u, v)
        k = (ang % (2 * a1)) / (2 * a1); th = np.where(k < .5, k, 1 - k) * 2 * a1
        p0 = np.array([0, 1.0]); p1 = np.array([ratio * math.sin(a1), ratio * math.cos(a1)]); dx, dy = p1 - p0
        t = (p0[0] * np.cos(th) - p0[1] * np.sin(th)) / (dy * np.sin(th) - dx * np.cos(th))
        return rad <= np.hypot(p0[0] + t * dx, p0[1] + t * dy)
    return f

def ellipse_shadow(w, h, alpha=.70, rgb=(2, 8, 6), soft=.65, power=1.3):
    n = (w * K, h * K); yy, xx = np.mgrid[0:n[1], 0:n[0]]
    u = (xx + .5) / n[0] * 2 - 1; v = (yy + .5) / n[1] * 2 - 1
    a = np.clip((1 - np.hypot(u, v)) / soft, 0, 1) ** power * alpha * 255
    return Image.fromarray(np.dstack([np.full(a.shape, c, np.uint8) for c in rgb] + [a.astype(np.uint8)]), 'RGBA')

def baked_radial(ref_path, center, radius, xs, bg_hex):
    """Opaque radial glow reproducing the reference colours sampled along row center[1] at columns xs (skip
    pixels covered by foreground art). Valid only over a flat backdrop `bg_hex`; mask it with RectMask2D."""
    ref = np.asarray(Image.open(ref_path).convert('RGB')).astype(float); cx, cy = center; prof = {}
    for x in xs: prof.setdefault(abs(x - cx), []).append(ref[cy, x])
    rs = np.array(sorted(prof)); cols = np.array([np.mean(prof[q], 0) for q in rs]); bg = np.array(hexc(bg_hex)[:3], float)
    n = 2 * radius * K; yy, xx = np.mgrid[0:n, 0:n]; rr = np.hypot(xx + .5 - n / 2, yy + .5 - n / 2) / K
    col = np.stack([np.interp(rr, rs, cols[:, i], left=cols[0, i], right=bg[i]) for i in range(3)], -1)
    inner = rr < rs[0]; j = min(30, len(cols) - 1)
    col[inner] = cols[0] + (cols[0] - cols[j]) / max(1, rs[j] - rs[0]) * (rs[0] - rr[inner])[:, None] * .5
    a = np.clip((radius - rr) / 8, 0, 1)
    return Image.fromarray(np.dstack([col.clip(0, 255), a * 255]).astype(np.uint8), 'RGBA')

def save(img, out_dir, name):
    os.makedirs(out_dir, exist_ok=True); img.save(os.path.join(out_dir, name)); print(name, img.size)

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'
    tests = {'card.png': (rrect(48, 48, 19, hexc('#221C1D'), 1, hexc('#463E3C')), (96, 96)),
             'modal.png': (glow_panel(88, 88, 36, hexc('#150D11'), 3, hexc('#2DE5A5'), '#2DE5A5'), (288, 288)),
             'button.png': (vgradient_rrect(411, 93, 23, '#FCB021', '#F88D1D'), (822, 186)),
             'star.png': (glyph(20, star_fn()), (40, 40)), 'sparkle.png': (glyph(32, sparkle_fn(), 1.5, .15), (64, 64)),
             'shadow.png': (ellipse_shadow(200, 30), (400, 60))}
    for name, (img, size) in tests.items():
        assert img.size == size, (name, img.size); save(img, out, name)
    assert np.asarray(tests['card.png'][0])[48, 48, 3] == 255, 'card centre must be opaque'
    print('ok')
