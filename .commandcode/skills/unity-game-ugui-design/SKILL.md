---
name: unity-game-ugui-design
description: "Design or refine Unity Canvas/RectTransform/TMP game UI. Use for uGUI HUDs, menus and layouts; use wattzup-ui-recreation for reference matching, motion and SFX."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Unity uGUI design

Use `unity-workflow-router` for Editor access and project instructions for behavior. Preserve the existing Canvas/RectTransform/TMP architecture. For a WattzUp PNG/Figma match, animation or UI SFX, use `wattzup-ui-recreation`. Check rest, hover, keyboard focus, pressed and disabled states separately; Start Game has no default glow.

- Use CodeGraph to identify the actual creator/refresh writers and story hooks before editing. Verify key serialized references descend from the active generated root; rebuild stale layouts when necessary.
- Read only the relevant part of [the design guide](references/design-guide.md). Its tool names and payloads belong to a different MCP provider: treat them as examples and discover the callable AnkleBreaker/Pipeline schema instead. The archived allowed-tools list is not an active restriction.
- Measure reference layouts; preserve editable text, authored fonts and current controls. Inspect long list values, scaling and relevant input states.
- For original art or a distinctive visual language, use [art-direct](../art-direct/SKILL.md); use [reference-inspired-art](../reference-inspired-art/SKILL.md) for inspired assets. Choose each asset's medium deliberately and keep functional text/controls editable.
- Batch edits and compile once. Verify with a fresh Game View capture that includes overlays and the smallest relevant functional flow.
- Use `unity-debug` for runtime failures and `optimize-text-mesh-pro` for TMP-specific symptoms. Close out through `verification-before-completion`; preserve saves and scene state.
