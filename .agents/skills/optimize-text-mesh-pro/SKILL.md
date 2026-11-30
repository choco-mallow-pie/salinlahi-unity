---
name: optimize-text-mesh-pro
description: "Diagnose Unity TMP glyph, atlas, font fallback, SDF appearance or text-update performance issues. Preserve WattzUp font choices and use measured visual comparisons."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# TextMeshPro diagnostics

Identify the symptom: missing glyph, clipping/weight, atlas memory, rebuild cost or build size. Use `wattzup-ui-recreation` for a reference match and `unity-profiling` for a demonstrated performance issue.

- Inspect the actual font, weight, fallback chain, atlas, material and TMP layout settings. Preserve the screen's authored font policy; WattzUp uses dynamic Baloo 2 for required glyphs including the peso sign. Do not replace it with a static font solely to follow a generic recommendation.
- Match point size, padding, margins, line metrics, wrapping and autosize to the intended layout. Use material presets rather than duplicating font data for visual variants when supported.
- Inspect long values near the end of generated lists and use shared formatting both during construction and refresh.
- Judge visual changes with a fresh matching-resolution Game View capture. Linear-space blending and TMP SDF rendering affect measured weight/color.
- Change atlas sizes, font import settings, Canvas boundaries or dynamic-data build settings only when evidence shows the need. Confirm installed TMP support before using a documented option.

Read [the pinned TMP reference](UPSTREAM.md) for the matching symptom. Its static-primary-font and numerical tuning defaults are starting points, not overrides of the project design contract.
