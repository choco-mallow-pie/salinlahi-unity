---
name: wattzup-ui-recreation
description: Recreate a WattzUp UI screen 1:1 from a reference PNG or Figma export (Assets/Art/References, Assets/Figma) as code-built uGUI in the running Unity Editor, with measured coordinates, generated 2x sprites, dynamic TMP fonts, a capture-vs-reference compare loop, and entrance/idle/hover motion with generated SFX. Use when asked to rebuild, restyle, re-lay out, animate or add sound to a WattzUp panel/menu/modal, match it to a reference image or Figma frame, or check how closely a built screen matches its reference.
---

# WattzUp UI recreation

Deliver a screen whose capture matches the reference: text ink within ±2 px, opaque fills exactly equal, and functional controls. Keep story hooks working and leave the user's saves untouched. "Looks close" is not evidence; the compare script is.

Read `references/wattzup-ui.md` first (canvases, fonts, palette, asset locations, known-bad sources, the Appliance Info worked example). Follow AGENTS.md: CodeGraph/rg/fd for code, Pipeline for the Editor, a single compile per batch, and no scene YAML edits while the Editor is open.

Load `unity-workflow-router` before live Editor operations; use its discovered route and command schemas. Use `unity-debug` for fresh runtime/capture evidence and `verification-before-completion` at closeout. Keep this skill as the screen-specific procedure; read other references only for a demonstrated issue. The canonical copy is `.agents/skills/wattzup-ui-recreation`; sync all clients with `python Tools/AgentSkills/manage.py --sync` after changes.

For faithful recreation, the supplied reference owns the visual direction. When the task also needs original artwork absent from the reference, use [art-direct](../art-direct/SKILL.md) and, for inspired originals, [reference-inspired-art](../reference-inspired-art/SKILL.md). Use `sprite_kit` for suitable geometry; choose illustration/image generation or [procedural-illustration](../procedural-illustration/SKILL.md) for richer art rather than approximating it with primitives.

## Scripts (run Python with `python -I`; keep generators and captures in the scratchpad)

| Script | Use |
|---|---|
| `scripts/ref_measure.py` | `colors`, `scan row/col` (edges), `radius`, `text` (fit font size, prints TMP rect origin), `image` (fit sprite size and position) |
| `scripts/sprite_kit.py` | 2x sprite primitives: `rrect`, `glow_panel`, `vgradient_rrect`, `glyph` + `sparkle_fn`/`star_fn`, `ellipse_shadow`, `baked_radial`. Self-check: `python -I sprite_kit.py <dir>` |
| `scripts/editor_setup_template.cs` | Copy, edit its CONFIG, then run through `script eval_file`: import settings, slice borders, dynamic TMP fonts with dilate, missing-reference check |
| `scripts/ui_compare.py` | `REF CAPTURE SPEC.json [SHEET]`: ink-box deltas, colour points, side-by-side sheet. `references/appliance-info.spec.json` is an example spec |

## Workflow

1. **Orient (no Editor).** Find the reference PNG and its Figma folder. Use CodeGraph to identify the screen creator, refresh writers and story/tutorial hooks. Use `rg` for literal GameObject names and strings that CodeGraph does not cover. Those names and fields are a contract; keep them.
2. **Measure.** Treat the reference as 1920x1080 frame coordinates. Run `scan` for panel edges and borders, `radius` for corners, `colors` for fills, `text` for every label (font file, size, rect top-left), and `image` for icons and art (use `--opaque` over glows). Write the numbers down; do not eyeball them. Check whether the reference shows a hovered or selected state (AGENTS.md: rest, hover, focus, pressed and disabled states are separate).
3. **Check sources before trusting them.** Figma PNGs can be blank or have text baked in, and existing code/sprites for a similar screen may use wrong coordinates or colours. Compare each candidate asset with `image` (mse below ~10 means the same art) and open it before use. Known-bad items are listed in the reference.
4. **Prepare sprites in the reference's medium.** Reuse valid source artwork; use `sprite_kit` from scratch for matching fills, borders, gradients and simple glyphs. Preserve illustrated detail with the appropriate artwork workflow. Final UI textures are 2x in `Assets/Art/ui/<Screen>/`; set `Image.pixelsPerUnitMultiplier = 2`. Prefer opaque fills. Bake reference glows over the known backdrop with `baked_radial`; do not stack translucent layers (see Lessons).
5. **Wire art through one ScriptableObject** in `Assets/Resources/UI/` (pattern: `ApplianceInfoArt` + `Resources.Load`), not through scene references or hard-coded `AssetDatabase` paths. Build the layout in code with absolute top-left placement inside a 1920x1080 "Frame" anchored at the centre (helpers `At`/`Place`/`Pic`/`Txt` in `MainMenuUI.Appliances.cs`). Use top-aligned TMP with no wrapping, no autosize and zero margins, so the rect top is the ascender line that `ref_measure text` reports.
6. **Compile once.** Batch every script/PNG/TTF write, run one `AssetDatabase.Refresh()` / recompile, wait for the domain reload and `editor status`, then read the console once. Then run your copy of `editor_setup_template.cs` once. If the Editor is busy, use `bash Tools/OfflineCompile/check.sh <workdir>` first.
7. **Capture.** Back up the saves (Safety), set the Game view to 1920x1080, enter Play, and open the screen. Gated screens can be opened by reflection (call the private build method directly, like `Open` → `Clear(page, title)` → `Build...`), but say in the report that the natural flow was not exercised. Discover the installed Game View capture schema (example: `capture game_view --width 1920 --height 1080 --max_resolution 1920`), then inspect and move the returned file to the scratchpad. Remove only your own imported capture artifacts; preserve unrelated `Assets/Temp` contents.
8. **Compare and iterate.** Run `ui_compare.py` with a spec covering every text block, the key fills and a crop. Fix flagged rows only. Re-capture only after a change. Stop when ink is within ±2 px and opaque fills match; remaining sub-pixel AA differences are expected.
9. **Add motion and SFX** if requested (section below), after the static layout matches.
10. **Verify behaviour,** in a bounded set: each button's action, close/back restores the previous UI and pause state, first-time/story variants, disabled/broken states, and no console errors. Then exit Play.
11. **Clean up and report.** Restore the saves and their original nonexistence, remove only your own capture/test artifacts, append the session note, and state what was not verified (natural flow, key input the harness could not send, untested states). Do not check in unless the user asks.

## Safety

- **Saves:** before the first Play, protect named game save files in `%USERPROFILE%/AppData/LocalLow/DefaultCompany/WattzUp/`, including `challenge-checkpoint-v1.json`, `schedule-ui-last-input-v1.json` and their associated backup files. Record bytes and initial nonexistence. After Play restore the original bytes, remove only protected files that the test created, and verify the result. Do not mirror/delete the whole directory; preserve live logs, analytics and unrelated files.
- **Editor:** pass the verified real Editor `--pid` to every `unity command` (`unity pipeline list` may list a stale duplicate; inspect the process/project and working set rather than comparing PID numbers). Re-discover after a restart. Discover Play Mode commands from the live schema (example: `editor.playmode start|stop`). Send one request at a time; a dropped connection during a reload is not a failed mutation, so re-check state before retrying. Never hand-edit `.unity`/`.prefab`/`.asset` YAML while the Editor is open.
- **Captures:** `capture game_view --save_path` rejects paths outside the project (2026-11-03: console error, no file). Pass a project-relative name, move the returned `savedPath` file to the scratchpad and delete its `.meta`. Older installs wrote inside `Assets/Temp/` instead. Use its returned path, move only your capture to the scratchpad and clean up that exact imported asset/metadata through the Editor. Remove the temporary folder only if it is empty and was created by this task. Never delete another agent's capture or unrelated temporary files.
- **Input harness:** `runtime simulate_key` (Escape, Space) and `runtime simulate_pointer` clicks did not reach gameplay/`DesktopControls`. After two failures with the same input route, stop, verify through code paths or reflection instead, and report it as a harness limit.
- **Check-in:** UVCS (`cm`), not Git. Respect any hold; check in only on request.

## Lessons (each one cost real iterations)

- **Baloo + Ellipsis (recurred 3x):** a TMP box shorter than Baloo 2's line height with `TextOverflowModes.Ellipsis` renders *nothing* (`characterCount` 0). Give Baloo labels at least ~1.8x the font size in height, or use NoWrap/Overflow.

- **Linear colour space.** The project renders in Linear space (`m_ActiveColorSpace: 1`), so UI alpha blending happens in linear light. A translucent sprite whose colours were sampled from an sRGB reference comes out brighter and washed out (a mint glow at 22% read as a pale haze). Fix: opaque fills, glows baked into opaque pixels over the known backdrop (`baked_radial` + `RectMask2D`), and only small or dark translucent layers. Re-check any translucent element with `ui_compare` points.
- **Alpha banding near black.** Low-alpha bright overlays on near-black backgrounds band visibly at 8-bit. Bake instead.
- **Shadows read lighter in Linear.** The stage shadow needed alpha .70 (not the .88 first estimate) to land on the reference (#082119 vs #0B201A). Tune with a colour point.
- **TMP autosize trap.** Baloo 2's line height is ~1.6 em. If the rect is shorter than that with autosize on, TMP silently shrinks the text. Turn autosize off and size rects from `ref_measure text`.
- **TMP renders thinner than the reference.** The SDF anti-aliasing in Linear space thins strokes. Set `_FaceDilate` on the font material (Baloo .12, Nunito .08) and compare ink widths.
- **Font assets.** The static `Baloo` SDF lacks ₱ (it renders as a box), so use the dynamic `Baloo2 ExtraBold Dynamic SDF`. `Nunito.asset` is ExtraLight, not body weight, so use `Nunito SemiBold SDF`/`Nunito Bold SDF`. The Nunito TTFs were instanced from the variable font with fontTools.
- **Existing shop code is not the reference.** The Buy-phase item modal looked like the same design but was wrong: stage 574 tall vs 523, gold #FFB04A vs #FFC83A, green #4DF0B0 vs #2DE5A5, pill 144x46 vs 134x38. Measure the PNG; do not copy numbers from neighbouring code.
- **Figma exports lie sometimes.** `Icon_Sparkle.png` is a blank square. `ReviewCartBtn.png` has "Review Cart →" baked into the art, so it cannot be relabelled. Child-node captures may include the parent frame (AGENTS.md). Open every asset before using it.
- **Game view size matters.** Captures at another resolution make every delta meaningless. Set 1920x1080 and pass `--width/--height/--max_resolution`.
- **Blurred backdrops need a frame.** Capture the screen at `WaitForEndOfFrame`, before the panel becomes visible (CanvasGroup alpha 0, then 1), or the blur contains the panel itself.
- **No EventTrigger in scroll content.** It implements every handler and swallows wheel/drag before the ScrollRect; use `UIPointerFeel` (via `ApplianceInfoMotion.Juice`). On rebuild, deactivate any root still fading out, or it lands in the blurred backdrop.
- **Re-entry clicks.** Rebuilding a page inside a click handler can let the same click hit the new button. Guard with `Time.frameCount > openFrame` (see `Wire`).
- **Pages share one container.** `MainMenuUI` pages are rebuilt by `Clear`; a full-screen overlay must be destroyed in `Clear`/`Close` and must restore the menu card it hid.

## Motion and SFX (pattern: `ApplianceInfoMotion.cs` + `BuildApplianceInfo`)

- **One motion component on the panel root.** It holds a tween list, idle callbacks and button feel, and dies with the panel, so nothing outlives a close. No DOTween/LeanTween in the project; don't add one.
- **Unscaled time only.** `MainMenuUI.Open` sets `Time.timeScale = 0` and `AudioListener.pause = true`. Use `Time.unscaledTime`, and play sounds with `StoryAudio.Play(id, volume)`: it ignores listener pause and follows the Effects volume setting.
- **Queue while building, start on reveal.** `Add` applies the t=0 state at once, so hidden-before-entrance holds on the first rendered frame. `Begin()` runs after the backdrop capture. Pop from scale 0 (a non-zero `from` shows the element early at that size).
- **Pivot before slide.** Popping, rotating or hover-scaling needs a centre pivot. Re-pivot (`ApplianceInfoMotion.Pivot`) before any tween captures a home position, or the element jumps by half its size.
- **Animate groups through frame-sized layers.** `At(f, "Layer", 0, 0, 1920, 1080)` + CanvasGroup keeps children in frame coordinates. Otherwise parent label/value/segments inside their card so the card moves as one.
- **Stagger by reading order,** with entrance done by ~0.9 s. Appliance Info: frame pop 0, art spring .14 (`info_pop`), stars .46 + .075i (`info_star1..5`, pentatonic), right column .16–.42, meter fill .62 (`info_charge`), count-ups .3–1.35 (`coin`), then idle loops (art bob ±5 px, glow breathe, sparkle twinkle, meter sweep every 2.8 s).
- **Buttons:** no glow at rest. Hover/focus lifts (scale), press dips to .95 and hover plays `ui_hover`. Click plays `ui_confirm`; the close button plays `ui_close` with a 0.17 s fade (`Leave`, also on Escape). Disabled buttons get no hover feel.
- **SFX source:** extend `Assets/Audio/Tools~/gen_story_audio.py` (procedural, CC0, same mallet/bell palette), render with `--only <names>` into `Resources/Audio/Story`, and add `Assets/Audio/CREDITS.md` lines. `PlayOneShot` has no per-call pitch, so a rising sequence needs one clip per note.
- **Verify motion by numbers.** A capture round trip (~3 s) lands after the entrance, and a paused Editor's Game view shows stale frames. Pin the timeline instead: in one eval, build, `StopAllCoroutines`, set the private `born` to `now - age`, invoke `Update` by reflection, and read scales/alphas. Get the new panel from `MainMenuUI.applianceInfo`: `FindAnyObjectByType` returns the old panel, which survives until the end of the frame after `Clear`.
- **Layout changes break the compare spec.** When you remove or move a reference element, re-space the column so its edges still line up with its neighbours (Appliance Info: right column ends at the stage bottom, y 780), and drop moved rows from the spec with a `_note`. Capture after the entrance finishes; the idle bob moves art.

## Story-hook contract

Story scripts find UI by GameObject name and by fields (for example, `WattsRow` and the `WattsRowGlow` pulse target on Appliance Info, and Mara's first-inspection ThoughtBubble bound with `StoryInspectionExchange.Bind`). When you rebuild a screen, keep those names on the equivalent element. Keep gating (`StoryS02.CanInspect || StoryActI.CanInspect`) and the side effects (`StoryS02.Inspect`, `StoryActI.Inspected`). Story-only extras that the reference lacks go beside the reference layout (Appliance Info uses a column at x 1544–1894), not inside it. Update the screenplay UI-hooks line if a hook moves.
