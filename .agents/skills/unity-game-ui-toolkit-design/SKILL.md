---
name: unity-game-ui-toolkit-design
description: "Design or refine existing Unity UI Toolkit UXML/USS/PanelSettings surfaces. Use for Toolkit-specific layout and styling, not existing uGUI screens."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Unity UI Toolkit design

Use `unity-workflow-router` for Editor access and project instructions for behavior. Use this skill only for existing or explicitly requested UI Toolkit surfaces. Inspect the actual UXML, USS, PanelSettings, runtime bindings, scaling and input behavior. WattzUp existing uGUI screens retain uGUI; do not migrate them as part of styling.

- Use CodeGraph to identify the actual creator/refresh writers and story hooks before editing. Verify key serialized references descend from the active generated root; rebuild stale layouts when necessary.
- Read only the relevant part of [the design guide](references/design-guide.md). Its tool names and payloads belong to a different MCP provider: treat them as examples and discover the callable AnkleBreaker/Pipeline schema instead. The archived allowed-tools list is not an active restriction.
- Measure reference layouts; preserve editable text, authored fonts and current controls. Inspect long list values, scaling and relevant input states.
- Batch edits and compile once. Verify with a fresh Game View capture that includes overlays and the smallest relevant functional flow.
- Use `unity-debug` for runtime failures and `optimize-text-mesh-pro` for TMP-specific symptoms. Close out through `verification-before-completion`; preserve saves and scene state.
