---
name: reference-inspired-art
description: "Turn visual references into original illustrations, props, textures, graphic assets and coherent asset families. Use when a reference should guide the medium and visual language while the new work needs its own concept and identity; exact recreation uses its existing task skill."
license: MIT
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Reference-inspired art

Use the reference's visual relationships to develop work with its own meaning, motifs and composition. Adapted from MengTo's reference-inspired brand-world workflow for both UI and non-UI assets.

## Read the reference

Inspect each supplied image before prompting or drawing. Distinguish:

- **Style reference:** guides medium, palette relationships, lighting and mark-making.
- **Content or identity anchor:** preserves an existing character, object or project identity.
- **Edit target:** preserves the specific features the user asks to retain.

For a new direction, use [art-direct](../art-direct/SKILL.md) to connect the asset to its purpose and emotional beat. Use existing project art as the primary authority when a visual language already exists.

Extract a short visual brief: composition and depth; silhouette/proportions; palette and value relationships; material, marks and edges; light quality; typography when present. Explain why the reference works instead of listing surface adjectives.

Separate those relationships from distinctive source subjects, poses, motif arrangements, logos and compositions. For original work, develop new versions of those elements around this project's meaning. For an owned character/edit target, preserve the identity the user requested.

## Develop the original

Choose a specific subject, action or human trace and one signature motif that belongs to the brief. When exploring alternatives, vary the concept, composition or material deliberately. Color swaps alone do not establish a new identity.

For a family, hold a small set of relevant rules constant: view angle, relative scale, palette, outline/edge treatment, material response, lighting or canvas/ground line. Give siblings distinct roles and silhouettes. Establish one convincing visual anchor before generating the rest.

Use one generation request per distinct asset when using an image tool. Reference the anchor for consistent characters/objects; repeating adjectives or reusing a seed alone does not establish identity. Keep the requested variant count bounded.

Use this brief spine as needed:

```text
Asset and job:
Original concept / story connection:
Reference roles:
Shared visual grammar:
New subject, action and signature motif:
Composition, view and display scale:
Material, edges, light and palette:
Identity/features that must remain:
Exact text, only when required:
Delivery format and transparency:
```

Use the installed image-generation skill when the matching tool is available; its reference, alpha, saving and iteration rules govern execution. Use native vectors/3D or [procedural-illustration](../procedural-illustration/SKILL.md) when those media fit. Keep dynamic UI text and controls editable during Unity integration.

## Review the result

Compare the result with the reference and the intended neighbours at actual viewing size. Check that:

- The asset's purpose and emotional beat are visible without a written explanation.
- Its concept, silhouette and composition have a project-specific identity.
- The chosen reference relationships survived without accidental source marks or copied arrangements.
- The family shares its material, lighting and scale rules while members remain distinguishable.
- Required identity, exact text, alpha and delivery dimensions are correct.

Revise the failed dimension while preserving successful decisions. Describe similarity qualitatively; a percentage is not an objective originality measure. Save versioned siblings and retain source/method notes.

The [original entrypoint](UPSTREAM.md), [worked prompts](references/example-prompts.md) and their bundled example artwork are optional study material. They demonstrate one campaign family, not a default palette, a required brand campaign or a template for WattzUp. Source and license are retained; do not follow the archived automatic commit instruction.
