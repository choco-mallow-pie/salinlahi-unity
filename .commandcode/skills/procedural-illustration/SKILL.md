---
name: procedural-illustration
description: "Create richer code-drawn illustrations and material studies using paper, collage, stickers, notebook marks, gouache or clay renderers. Use when these procedural media suit an original UI or non-UI asset; choose the medium through art-direct rather than defaulting to Python for all artwork."
license: MIT
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Procedural illustration

Selected material renderers from cloveric's Claude Drawing library, with a provider-neutral entrypoint. Use them for artwork whose material and controlled composition benefit from code. Keep the asset's own concept and the project's visual language.

Start with [art-direct](../art-direct/SKILL.md); use [reference-inspired-art](../reference-inspired-art/SKILL.md) for supplied style/identity references. These renderers are optional production tools, not a procedural-first requirement. Rich raster illustration can use the available image-generation skill instead.

## Choose the material

| Module | Useful techniques |
|---|---|
| `lib/papercut.py` | Torn fibrous edges, layered paper contact shadows, crayon texture |
| `lib/newscollage.py` | Printed halftone objects, cut edges, pasted sheets, tape and worn stamps |
| `lib/sticker.py` | Die-cut borders, vinyl thickness/gloss, peeled corners, thermal receipts |
| `lib/notebook.py` | Paper tooth, pressure-varied pencil, ink overlap, highlighter and curled notes |
| `lib/gouache.py` | Opaque brush deposits, dry-brush breakup, form shading, knitted/felt surfaces |
| `lib/clay.py` | Pressed height fields, fingerprints, saturated contact shadows and soft studio light |

`lib/core.py` supplies shared noise, masks, lighting and font helpers. Read [the material guide](references/materials.md) and only the module matching the task. The full [original entrypoint](UPSTREAM.md) is retained for provenance; it describes many styles whose modules are intentionally not installed.

## Execute and inspect

1. Identify the asset's focal shape, composition, material, light direction and texture scale before writing a generator. Construct the object and its marks deliberately; scattering noise over primitives does not supply a concept or believable material.
2. Run outside Unity Assets and write previews to an external scratch folder. Put the invoked skill's `lib` directory on the generator's import path explicitly; do not depend on the agent client's skill folder or current working directory. Disable bytecode writes to keep vendor folders clean.
3. The selected helpers use NumPy and Pillow, listed in [requirements.txt](requirements.txt). Check the existing environment before use. Do not auto-install dependencies or change the project's environment. On this host both are already present; other agents must check their environment.
4. Prototype at a modest size and avoid retaining stage buffers unnecessarily on the 8 GB host. Set a seed for reproducibility. Keep generators with the source notes rather than inside shipping Assets.
5. Model the material's behavior: one coherent light source where relevant, contact before broad cast shadow, distinct cut/soft edges, localized wear, and texture following the form. Borrow techniques without inheriting a demo's subject, palette or layout.
6. Inspect the output at final display size, against its intended background and alongside related assets. Check focal hierarchy, silhouette, value separation, edge quality, clipping and texture density. Compare alternatives by changing one meaningful variable.
7. Export the required dimensions and real alpha when needed. These renderers often produce opaque photographed boards; that is not an isolated transparent sprite. Keep dynamic text separate for editable Unity UI, and use native materials/geometry for a prop that must respond in 3D.
8. Integrate only the selected final asset through [unity-workflow-router](../unity-workflow-router/SKILL.md); use the current project UI specialist for screen-reference matching.

Report the selected renderer, source/seed, final paths and what was visually checked. The pinned MIT license applies to the bundled helpers; fonts and outside source assets retain their own licenses. Importing this skill does not define a new art style for the whole game.
