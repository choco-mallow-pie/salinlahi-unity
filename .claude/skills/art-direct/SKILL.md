---
name: art-direct
description: "Develop distinctive visual concepts and art direction for original UI and non-UI assets: illustrations, props, textures, icons, story objects and cohesive asset sets. Use for visual identity, asset taste or art critique; exact reference recreation follows its existing task skill."
license: MIT
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Art direction

Make the asset specific to its purpose and world. Carry a recognizable visual language across a physical prop, a texture, an illustration and an interface. A polished generic concept still needs a better concept.

## Establish the direction

1. Read the request, relevant story/art notes and a few successful neighbouring assets. Identify the asset's job, emotional beat, audience, actual viewing size and constraints. Preserve pinned art, gameplay, factual content and the user's creative decisions.
2. When the concept is open, develop two or three materially different directions before committing. Explore a literal object, a human trace, an environmental detail, a metaphor or an unexpected interpretation when useful. Different palettes on the same generic object are one direction. For small refinements, use the existing direction directly.
3. Choose within the user's authorized creative scope and state the reason briefly. Ask only when a missing decision would materially block the work; existing creative authority does not need another approval gate.
4. Define the decisions that matter to this asset:
   - Signature shape or motif and its connection to the story or function.
   - Silhouette, proportions, composition, negative space and focal hierarchy.
   - Palette relationships, value range and semantic colors. Explain the emotional effect in context; avoid universal formulas such as "blue means trust."
   - Light direction, material response, edge treatment and texture scale.
   - Typography and motion when the asset actually uses them.
5. Choose the production medium after the visual direction. Use an available image-generation skill/tool for painterly illustrations and rich raster art, authored vectors for precise graphic forms, material-aware procedural rendering for suitable surfaces, and native Unity materials/geometry for objects that must respond in 3D. Python is useful for processing and intentional procedural art; convenient primitives must not cap the visual ambition.

Do not impose paper, rounded cards, glows, distressed texture or any other house style on every brief. Add a shadow when it explains contact, light or hierarchy; keep a deliberately flat treatment when that is the concept.

## Make one convincing asset

Build one representative asset or concept image before multiplying a new direction across a set. Carry it forward as a visual anchor with the shared palette, shape, edge, material and lighting rules. Make meaningful variants, not unrelated rerolls.

Inspect the rendered result at its real display size and with its intended neighbours. Check:

- The first read communicates the asset's job; silhouette and values remain legible.
- The concept has a memorable, relevant detail beyond an ordinary stock symbol.
- Materials behave consistently: paper has thickness, ink sits on a surface, cloth follows the form, and shadows share a light source where those treatments apply.
- Texture supports the focal hierarchy; wear has a cause and location.
- The result belongs to this project's world and adds something beyond its references.

If the concept is weak, revise the concept. If its execution is weak, fix the specific drawing, lighting or material problem. Stop once the requested asset meets the brief; a full art bible is optional.

## Work with the existing skills

- Use [reference-inspired-art](../reference-inspired-art/SKILL.md) when supplied references need to become original assets or a coherent family.
- Use [procedural-illustration](../procedural-illustration/SKILL.md) only when its material renderers fit the chosen medium.
- [autonomous-polish](../autonomous-polish/SKILL.md) owns component polish and behavior. This skill supplies its visual direction.
- Use [unity-game-ugui-design](../unity-game-ugui-design/SKILL.md) when the current project uses Canvas UI; use the existing UI Toolkit specialist for its USS/UXML surfaces. Preserve a supplied design reference.
- Use [unity-workflow-router](../unity-workflow-router/SKILL.md) for Unity integration. Art exploration and file work stay offline until Editor operations are needed.

Use the available generation/sourcing route without assuming another agent has the same tools. A missing image tool is a capability limit to report, not a reason to quietly replace illustration with placeholder shapes. This skill adds no service accounts, paid generation permission, package installation or automatic check-in.

The MIT-licensed [original Art Direct entrypoint](UPSTREAM.md) and optional [warm editorial](styles/editorial-warmth.yaml) / [bold minimal](styles/bold-minimalism.yaml) examples are retained for deeper concept study. Their provider/model recommendations and preset styles are not project defaults. The source and commit are pinned in `Tools/AgentSkills/skills.lock.json`.
