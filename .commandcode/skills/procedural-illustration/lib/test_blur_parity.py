"""Run directly to compare the shared blur with its original implementation."""
import numpy as np
from PIL import Image

import core
import papercut


def original_blur(a, sigma):
    if sigma <= 0: return a.copy()
    out = a.astype(np.float32)
    w = int(np.sqrt(12 * sigma * sigma / 3 + 1))
    w += (w % 2 == 0)
    r = w // 2
    for _ in range(3):
        for ax in (0, 1):
            pad = [(0, 0), (0, 0)]; pad[ax] = (r + 1, r)
            c = np.cumsum(np.pad(out, pad, mode='edge'), axis=ax, dtype=np.float64)
            hi = np.take(c, np.arange(w, c.shape[ax]), axis=ax)
            lo = np.take(c, np.arange(0, c.shape[ax] - w), axis=ax)
            out = ((hi - lo) / w).astype(np.float32)
    return out


def collage(blur):
    papercut.blur = blur
    c = papercut.Collage(160, 120, seed=42)
    c.background('#6289a1', 'crayon')
    c.piece([(20, 20), (140, 30), (130, 100), (30, 110)], '#d85845', 'paper')
    return c.composite()


def main():
    rng = np.random.default_rng(2026)
    arrays = [rng.random((19, 31), dtype=np.float32),
              rng.integers(0, 256, (15, 24), dtype=np.uint8),
              rng.normal(size=(21, 17)), np.ones((1, 1), np.float32),
              rng.random((24, 34), dtype=np.float32)[::2, ::-2]]
    for a in arrays:
        for sigma in (-1, 0, .1, .35, .6, 1.5, 6, 32):
            before = original_blur(a, sigma)
            after = core.blur(a, sigma)
            assert after.shape == before.shape and after.dtype == before.dtype
            assert after.tobytes() == before.tobytes(), (a.shape, a.dtype, sigma)
            assert not np.shares_memory(after, a)
    before = collage(original_blur)
    after = collage(core.blur)
    assert (after.mode, after.size, after.tobytes()) == (before.mode, before.size, before.tobytes())
    assert collage(core.blur).tobytes() == after.tobytes()
    mask = np.zeros((31, 19), np.float32)
    mask[3:20, 5:14] = 1
    def rgba(blur):
        alpha = (blur(mask, 1.5) * 255).astype(np.uint8)
        image = Image.new('RGBA', (19, 31), (30, 60, 90, 0))
        image.putalpha(Image.fromarray(alpha))
        return image
    before, after = rgba(original_blur), rgba(core.blur)
    assert (after.mode, after.size, after.tobytes()) == (before.mode, before.size, before.tobytes())
    print('blur arrays, alpha, and seeded collage: byte-identical')


if __name__ == '__main__':
    main()
