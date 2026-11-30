---
name: autonomous-polish
description: Take creative authority over a game component and ship it polished, in-theme and satisfying without waiting for the user to spell out each detail. Decide what to add, change or delete (art, typography, motion, SFX, micro-copy, states, transitions, feedback) from the game's vibe, the repo and the available skills. Use when the user says "make it look final/polished/real", "you decide", "go wild", "make it juicy", or hands over a placeholder screen, card, HUD element, popup or interaction with no design available.
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Autonomous polish

The user has delegated taste. Deliver a component that a player would believe was designed on purpose: one clear concept, authentic details, motion and sound that land on the right beats, and no placeholder leftovers. Add things nobody asked for when they clearly help. Remove things that cheapen the result. Then tell the user what you decided so they can veto it.

## Authority and bounds

**Allowed without asking:** any tool that gets the job done. That includes MCP servers and connectors, web search and fetch, downloading fonts, textures and sounds, Python/PIL/numpy/scipy generators, the Unity Editor through the project's route, and other skills. Adding elements outside the literal request is expected when they serve the component.

**Still binding:**
- **Project contract.** Follow AGENTS.md/CLAUDE.md decisions, such as menu behaviour, disabled auto-starts, UVCS rules and save protection. Explicit user decisions beat your taste.
- **Canon.** Do not contradict the screenplay or design docs. Read them for the scene's beat and for what must *not* be fabricated. The WattzUp S01 notice prints no kWh breakdown because the screenplay forbids one. Take numbers from the live data source (ledger, config) and use invented constants only where the docs give the value.
- **Licences.** Use self-generated (CC0), OFL, MIT, CC0 or CC-BY (credited) assets. Download to an empty scratch directory, inspect the file and its licence, then copy it into Assets with its licence file and add a credits line. Never ship unlicensed or unknown-source assets.
- **No real-world impersonation.** Use invented brands, utilities, logos and account numbers. Do not copy the look of a specific existing game.
- **Scope.** Polish the component and its direct hooks. Do not redesign gameplay, add packages or frameworks when native code works, or touch unrelated screens. If the component has shared callers, keep the shared path working (for example, a generic `Card` still used elsewhere).

## Procedure

1. **Read the vibe (offline, ~5 min).** Use CodeGraph/rg/fd to find the component, its callers and its data. Read the scene/screenplay beat, the palette, fonts and SFX catalogue (`wattzup-ui-recreation/references/wattzup-ui.md` for WattzUp), and a few finished neighbouring assets as the quality bar. Write a 3-line brief: *emotional beat*, *visual concept*, *hard constraints*. Use [art-direct](../art-direct/SKILL.md) for original UI and non-UI visuals.
2. **Inventory what exists.** Reuse suitable assets and helpers. WattzUp: `sprite_kit.py`, `gen_story_audio.py`, `ApplianceInfoMotion` (tween/idle/juice), `MainMenuUI.At/Pic/Txt`, `BuyPhaseUI.CreateBlurredScreenTexture`, `StoryAudio.Play`. Load only the matching production skill; convenient generators do not decide the art direction.
3. **Choose one concept** specific to the scene and asset. A diegetic bill, phone or note can fit a story beat; other assets may need illustration, graphic shapes or a physical 3D treatment. Keep the chosen shape, material, typography and light coherent. Use [reference-inspired-art](../reference-inspired-art/SKILL.md) when references should guide an original result.
4. **Run the polish checklist.** Decide each item explicitly and skip only with a reason:
   - Surface/material (texture, edges, shadow, depth against the backdrop: blur, scrim, vignette)
   - Typography matched to the object (printed mono/serif, handwriting, display), with a clear hierarchy (one hero value)
   - Authenticity details that reward a second look (IDs, fine print, barcodes, marginal notes, character touches)
   - States: rest, hover, focus, pressed, disabled, loading and empty where they apply
   - Entrance → **one hero impact moment** → idle life → exit, with input gated until the key information is readable (≤ ~1 s)
   - Sound on each physical beat, in the project's palette, with no harsh beeps
   - Skip, cancel, interrupt and re-entry paths, plus cleanup of textures and coroutines
   - Readability at 1080p, contrast and text scale
5. **Make assets in the chosen medium.** Use an available image-generation skill for rich raster art, authored vectors for precise graphics, native materials/geometry for 3D, or [procedural-illustration](../procedural-illustration/SKILL.md) for suitable material-driven artwork. Keep Python for intentional procedural art and processing; do not substitute primitive shapes for an illustration the brief needs. Reuse licensed sources when appropriate, retain provenance, and keep generators in scratch or `Tools~`. Inspect one convincing anchor at actual size before expanding the set, then preview the composite before Editor integration.
6. **Build the vertical slice.** Make one batch of edits, compile offline if the Editor is busy, refresh/compile once, then create import settings and data assets in one eval.
7. **Look, critique, iterate (max ~3 rounds).** Capture the real screen (Game View for overlay UI). Critique it against the checklist and the brief: what reads first, what looks placeholder, what fights the concept, what is clipped or misaligned. Measure suspicious colours rather than guessing (Linear colour space makes scrims and translucency read lighter). Fix and re-capture only after a change.
8. **Verify behaviour.** Check the natural flow that opens it, dismiss/advance, skip, no new console errors, and restored saves. After two failures of the same input harness, verify through code paths and report the limit.
9. **Report decisions.** List what you added, changed or removed and why (one line each), the assets and licences, and what was not verified. Invite vetoes. Follow the project's session-note and retrospective rules.

## Taste rules

- Restraint beats quantity. One hero moment (a stamp slam, a coin burst) carries the piece, and the rest supports it quietly.
- Motion is physical and quick: overshoot on angle rather than position, ease-out on entrance, ease-in on exit, idle drift in the low single-digit pixels. Use unscaled time when the game is paused.
- No glow or hover state at rest. Hover and focus feedback appear only on interaction.
- Keep SFX volumes .3–.85 and peaks −5 to −9 dBFS, and use a new clip only when an existing one does not fit the beat.
- Characters may leave traces (handwriting, doodles, circled numbers) when it fits the scene. Keep the text short and in the character's language.
- Delete placeholder copy such as "Press Space to continue" in a default font, flat boxes and debug colours, and replace them with in-world equivalents.

## Worked example: WattzUp S01 FINAL NOTICE (2026-11-03)

Brief: dread, then resolve. Metaphor: the actual printed bill Mara holds. Constraint: amounts are fictional narrative values, so no usage breakdown is printed.

The result was `FinalNoticeCard` + `FinalNoticeArt`:
- Generated 1x paper with grain, tri-fold creases, aged edges, a baked logo, barcode and perforation, and a 40 px shadow.
- IBM Plex Mono (OFL, downloaded) for print, with a distressed red rubber stamp.
- A billing-history bar pair that makes the doubling visceral, an inverted "PAST DUE" chip, a disconnection box and a payment stub.
- Mara's blue-pen circle (radial fill) and the note "doble?!" in NanumPen.
- Timeline: blurred backdrop with scrim .85; paper slides up with angle overshoot (`paper`); stamp slams at .9 s with a shake and press (`notice_stamp`, new); pen circle and note at 1.35–2.3 s (`notice_marker`, new); hint pulses; hand-held idle drift; slides down on dismiss.
- The generic `StoryDirector.Card` stayed for End of Act I.
