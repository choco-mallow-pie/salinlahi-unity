"""Exercise the CLI against its original float64 image-array behavior."""
import json
from pathlib import Path
import subprocess
import sys
import tempfile

import numpy as np
from PIL import Image


SCRIPT = Path(__file__).with_name('ui_compare.py')
OLD = 'r, c = np.asarray(R).astype(float), np.asarray(C).astype(float)'
NEW = 'r, c = np.asarray(R), np.asarray(C)'


def run(script, *args):
    return subprocess.run([sys.executable, '-I', str(script), *map(str, args)],
                          capture_output=True, text=True)


def compare(original, ref, cap, spec, sheet=None):
    args = [ref, cap, spec] + ([sheet] if sheet else [])
    before = run(original, *args)
    pixels = np.asarray(Image.open(sheet)).copy() if sheet and sheet.exists() else None
    if sheet and sheet.exists():
        sheet.unlink()
    after = run(SCRIPT, *args)
    assert before.returncode == after.returncode, (before.stderr, after.stderr)
    assert before.stdout == after.stdout, (before.stdout, after.stdout)
    # Tracebacks contain different script paths; compare the final exception line.
    assert before.stderr.splitlines()[-1:] == after.stderr.splitlines()[-1:]
    if pixels is not None:
        assert np.array_equal(pixels, np.asarray(Image.open(sheet)))
    else:
        assert not sheet or not sheet.exists()
    return after


def main():
    source = SCRIPT.read_text(encoding='utf-8')
    assert source.count(NEW) == 1 and OLD not in source
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        original = root / 'original.py'
        original.write_text(source.replace(NEW, OLD), encoding='utf-8')
        rng = np.random.default_rng(593)
        a = rng.integers(0, 256, (19, 23, 4), dtype=np.uint8)
        b = rng.integers(0, 256, (19, 23, 4), dtype=np.uint8)
        a[1, :5, :3] = [[0, 0, 0], [255, 255, 255], [1, 2, 3], [255, 0, 128], [0, 255, 127]]
        b[1, :5, :3] = a[1, :5, :3]
        ref, cap, spec, sheet = (root / p for p in ('ref.png', 'cap.png', 'spec.json', 'sheet.png'))
        Image.fromarray(a, 'RGBA').save(ref)
        Image.fromarray(b, 'RGBA').save(cap)
        cases = [
            {'ink': [{'name': f'tol{tol}', 'box': [0, 1, 5, 2], 'fg': '#000000', 'tol': tol}
                     for tol in [0, 0.5, 1, 6, 6.0001, 382, 383, 765, 766]],
             'points': [[0, 1], [1, 1], [3, 1], [-1, -1]],
             'crops': [[0, 0, 12, 10], [3, 5, 23, 19]]},
            {'ink': [{'name': 'default', 'box': [0, 0, 23, 19], 'fg': '#80ff00'},
                     {'name': 'empty', 'box': [5, 3, 5, 7], 'fg': 'ffffff'},
                     {'name': 'negative', 'box': [-10, -8, 30, 40], 'fg': '#fff3e0', 'tol': 300.5}]},
            {'points': [[23, 0]]},
            {'ink': [{'name': 'bad', 'box': [0, 0, 2, 2], 'fg': '#xyzxyz'}]},
            {'crops': [[0, 0, 0, 5]]},
        ]
        for case in cases:
            spec.write_text(json.dumps(case), encoding='utf-8')
            compare(original, ref, cap, spec, sheet)
            if sheet.exists():
                sheet.unlink()
            compare(original, ref, cap, spec)
        spec.write_text(json.dumps(cases[0]), encoding='utf-8')
        result = compare(original, ref, cap, spec, sheet)
        assert 'tol6         ref=(0, 1, 1, 2)' in result.stdout
        assert 'tol6.0001    ref=(0, 1, 3, 2)' in result.stdout
        assert 'point 3,1: ref #FF0080 cap #FF0080' in result.stdout
        sheet.unlink()
        Image.fromarray(a[..., 0], 'L').save(cap)
        compare(original, ref, cap, spec, sheet)
        sheet.unlink()
        Image.new('RGB', (1001, 4), (9, 42, 255)).save(ref)
        Image.new('RGB', (1001, 4), (255, 42, 9)).save(cap)
        spec.write_text(json.dumps({'crops': [[0, 0, 1001, 4]]}), encoding='utf-8')
        compare(original, ref, cap, spec, sheet)
        assert Image.open(sheet).size == (1810, 9)
        sheet.unlink()
        Image.fromarray(a, 'RGBA').save(ref)
        Image.new('RGB', (2, 2)).save(cap)
        assert compare(original, ref, cap, spec).returncode != 0
        spec.write_text('{invalid json', encoding='utf-8')
        Image.fromarray(b, 'RGBA').save(cap)
        assert compare(original, ref, cap, spec).returncode != 0
        assert compare(original, root / 'missing.png', cap, spec).returncode != 0
        assert run(original).stdout == run(SCRIPT).stdout
    print('ui_compare CLI parity passed')


if __name__ == '__main__':
    main()
