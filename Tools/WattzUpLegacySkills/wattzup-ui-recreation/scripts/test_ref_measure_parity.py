"""Small isolated parity checks against the original image-mode algorithm."""
import contextlib
import importlib.util
import inspect
import io
import sys
import tempfile
import warnings
from pathlib import Path

import numpy as np
from PIL import Image

sys.dont_write_bytecode = True
spec = importlib.util.spec_from_file_location('ref_measure', Path(__file__).with_name('ref_measure.py'))
ref_measure = importlib.util.module_from_spec(spec)
spec.loader.exec_module(ref_measure)


def original(a):
    im = ref_measure.load(a[1])
    spr = Image.open(a[2]).convert('RGBA'); x0, y0, x1, y1 = ref_measure.box(a[3]); bg = ref_measure.rgb(a[4]); lo, hi = int(a[5]), int(a[6])
    opaque = '--opaque' in a; tgt = im[y0:y1, x0:x1]; best = None
    for s in range(lo, hi + 1):
        sp = np.asarray(spr.resize((s, s), Image.LANCZOS)).astype(float)
        if opaque:
            ys, xs = np.nonzero(sp[..., 3] > 250); col = sp[ys, xs, :3]
        for ox in range(x0 - 6, x1 - s + 7):
            for oy in range(y0 - 6, y1 - s + 7):
                if opaque:
                    yy, xx = oy + ys, ox + xs
                    if yy.min() < 0 or xx.min() < 0 or yy.max() >= im.shape[0] or xx.max() >= im.shape[1]: continue
                    e = ((im[yy, xx] - col) ** 2).mean()
                else:
                    c = np.tile(bg, (y1 - y0, x1 - x0, 1))
                    cx0, cy0, cx1, cy1 = max(ox, x0), max(oy, y0), min(ox + s, x1), min(oy + s, y1)
                    if cx1 <= cx0 or cy1 <= cy0: continue
                    sub = sp[cy0 - oy:cy1 - oy, cx0 - ox:cx1 - ox]; al = sub[..., 3:] / 255
                    c[cy0 - y0:cy1 - y0, cx0 - x0:cx1 - x0] = sub[..., :3] * al + c[cy0 - y0:cy1 - y0, cx0 - x0:cx1 - x0] * (1 - al)
                    e = ((c - tgt) ** 2).mean()
                if best is None or e < best[0]: best = (e, s, ox, oy)
    print(f'size={best[1]} topLeft=({best[2]},{best[3]}) mse={best[0]:.1f}  (mse < ~10 => same art)')


def result(fn, args, trace=False):
    out = io.StringIO()
    samples = []
    if trace:
        lines, start = inspect.getsourcelines(fn)
        target = start + next(i for i, line in enumerate(lines) if 'if best is None or e < best[0]' in line)

        def capture(frame, event, arg):
            if event == 'line' and frame.f_code is fn.__code__ and frame.f_lineno == target:
                v = frame.f_locals
                samples.append((v['s'], v['ox'], v['oy'], float(v['e']).hex()))
            return capture

        sys.settrace(capture)
    try:
        with contextlib.redirect_stdout(out), warnings.catch_warnings():
            warnings.simplefilter('ignore', RuntimeWarning)
            fn(args)
        return ('ok', out.getvalue(), samples) if trace else ('ok', out.getvalue())
    except Exception as exc:
        result = ('error', type(exc), str(exc))
        return result + (samples,) if trace else result
    finally:
        if trace: sys.settrace(None)


def main():
    rng = np.random.default_rng(6427)
    with tempfile.TemporaryDirectory(prefix='ref-measure-parity-') as tmp:
        ref, sprite = Path(tmp) / 'reference.png', Path(tmp) / 'sprite.png'
        count = 0
        for i in range(48):
            pixels = rng.integers(0, 256, (12, 14, 3), dtype=np.uint8)
            rgba = rng.integers(0, 256, (5, 5, 4), dtype=np.uint8)
            # Include ties, fully opaque, fully transparent, and threshold-adjacent alpha.
            if i % 8 == 0: pixels[:] = [30, 70, 90]; rgba[..., 3] = 0
            elif i % 8 == 1: rgba[..., 3] = 255
            elif i % 8 == 2: rgba[..., 3] = rng.choice([0, 1, 127, 250, 251, 254, 255], (5, 5))
            Image.fromarray(pixels).save(ref); Image.fromarray(rgba).save(sprite)
            # Bounds exercise clipping, offscreen candidates and broadcast/error cases.
            bounds = [(0, 0, 8, 8), (3, 2, 10, 9), (8, 6, 14, 12),
                      (-2, 0, 5, 6), (10, 8, 16, 14), (2, 2, 3, 3)][i % 6]
            for opaque in (False, True):
                args = ['image', str(ref), str(sprite), ','.join(map(str, bounds)), '1E465A', '2', '4']
                if opaque: args.append('--opaque')
                expected, actual = result(original, args), result(ref_measure.main, args)
                assert actual == expected, (i, args[3:], expected, actual)
                if i < 8:
                    expected, actual = result(original, args, trace=True), result(ref_measure.main, args, trace=True)
                    assert actual == expected, (i, args[3:], expected[:2], actual[:2])
                count += 1
        # A transparent sprite yields exact ties: the first size/position must win.
        Image.fromarray(np.full((10, 10, 3), [30, 70, 90], np.uint8)).save(ref)
        Image.fromarray(np.zeros((3, 3, 4), np.uint8)).save(sprite)
        args = ['image', str(ref), str(sprite), '1,1,9,9', '1E465A', '2', '3']
        assert result(ref_measure.main, args) == ('ok', 'size=2 topLeft=(0,0) mse=0.0  (mse < ~10 => same art)\n')
        print(f'{count + 1} parity cases passed')


if __name__ == '__main__':
    main()
