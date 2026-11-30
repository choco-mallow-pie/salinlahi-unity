# Selected material renderers

The bundled modules retain their upstream implementations. Their opening docstrings explain the physical model; inspect the relevant API before composing an asset. The palette and geometry below demonstrate calling conventions, not WattzUp art direction.

## Import and workspace

In a scratch generator, resolve the invoked skill's actual folder and explicitly add its `lib` directory before importing. For a generator launched from this project root:

```python
from pathlib import Path
import sys

sys.dont_write_bytecode = True
skill = Path(".agents/skills/procedural-illustration").resolve()
sys.path.insert(0, str(skill / "lib"))
```

Run with `python -I <scratch-generator.py>`. Use an explicit output path outside Assets for previews. NumPy and Pillow are the only non-stdlib dependencies. Never assume `PYTHONPATH` survives `-I`.

## Paper

```python
from papercut import Collage

art = Collage(480, 320, seed=7)
art.background("#243a43", texture="crayon")
art.piece([(70, 70), (330, 50), (360, 240), (100, 260)],
          "#dfb85a", texture="kraft")
art.save(str(output_path))
```

`piece` gives paper texture, torn edges and a shadow. Compose purposeful silhouettes and overlaps; it cannot decide what makes an asset distinctive.

## Clay

```python
from clay import Clay

art = Clay(480, 320, seed=7)
art.backdrop("#c4d4d1")
art.pad(art.circle(240, 160, 90), "#c07947", height=14)
art.ball(220, 140, 18, "#d5b369")
art.save(str(output_path))
```

`save` renders the height field with directional shading, contact/occlusion and surface texture. These are 2D images of relief, not Unity meshes or normal maps.

## Additional APIs

- `sticker.Art` creates transparent local artwork; `Sticker.stick` adds a vinyl border, thickness, gloss and cast shadow. `Sticker.lay` handles matte paper; `Receipt` models thermal print. Inspect method signatures rather than treating a photographed board as a sprite cutout.
- `newscollage.Sheet` and `Photo` construct printed pieces; `NewsCollage` composes them with contact shadows and tape. Keep pseudo-newsprint decorative; use real, accurate copy for readable story content.
- `notebook.Notebook` models paper, ink, pencil and attached notes. Its font/coordinate choices are examples; preserve the project's authored text and typefaces.
- `gouache.GouachePortrait` is specialized for picture-book portraits. Use `keep_stages=False` for ordinary previews and read the module's stroke/knit methods to borrow techniques. Do not force its portrait proportions onto an unrelated character design.

Keep the renderers unchanged unless a demonstrated defect requires a deliberate vendor patch. Add project compositions in scratch generators and record the chosen seed. Font helpers search installed fonts; choose an explicit suitable font when exact lettering matters.
