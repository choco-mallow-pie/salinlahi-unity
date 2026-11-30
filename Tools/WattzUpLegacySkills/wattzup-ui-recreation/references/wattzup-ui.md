# WattzUp UI observations (as of 2026-11-03)

## How UI is built

- Almost all runtime UI is **code-generated uGUI**, not prefabs. Each controller builds its own canvas in code. Edit the C#, not the scene.
- Every runtime canvas is **Screen Space Overlay** with `CanvasScaler` reference 1920x1080, `matchWidthOrHeight = 0.5`. Overlay UI does not appear in camera-based captures; use `capture game_view`.
- Shared builders:
  - `HouseholdSetupWidgets` (`Rect`, `Label`, ...): anchor-based helpers.
  - `GameUITheme` (static) + `HouseholdUIStyle` ScriptableObject at `Resources/UI/HouseholdUIStyle.asset`: shared surfaces and colours (`GameUITheme.Surface`).
  - `BuyPhaseUI`: `CreateUi*` helpers and a top-left `SetUiRect`, plus `PowerLevel(watts, segments, out active)` and `CreateBlurredScreenTexture()` (both `internal static`, reusable).
  - `MainMenuUI.Appliances.cs`: absolute 1920x1080 frame helpers `At`/`Place`/`Pic`/`Txt` for reference-exact screens.
- Runtime-built overlay UI can be captured without Play Mode: move it into an `EditorSceneManager.NewPreviewScene`, switch its canvas to ScreenSpaceCamera on a preview camera with a RenderTexture, and drive layout/animation by reflection (worked example: quest tracker, 2026-11-06). `S10UIFacade.ReducedMotion` may be on in the local profile; override it in memory for motion frames.
- `SettingsService` rescans every `TMP_Text` about once per second and applies the user's text scale. Newly built text gets scaled too, so compare captures with the default text scale.
- `MainMenuUI` is one canvas with numbered pages rebuilt by `Clear(page, title)` into `panel`/`contents`. Page 11 is Appliance Info. `menuCard`/`menuShade` are the default card and shade, which full-screen pages hide and restore.

## Canvas sorting orders

| Order | Canvas |
|---|---|
| 32767 | SceneTransitionUI |
| 151000 | StoryS02 overlay |
| 150000 | MainMenuUI (pause menu, title pages, Appliance Info) |
| 99999 | debug overlays |
| 9500 | BuyPhaseUI (shop) |
| 9000 | StoryDirector (above dialogue, below ScreenFadeUI 9999) |
| 2300 / 2000 | ChallengeCompletionUI / TutorialUI |
| 1700 | FamilyMemberHoverPanelUI |
| 1600 | FamilyDialogueUI, DayTransitionUI |
| 1550 | FamilyRequestUI |
| 1510 | ApplianceScheduleUI |
| 1500 | DashboardUI, RoomUIController |
| 1400 | HouseholdActivityUI |
| 350 / 250 / 245 / 240 | RecommendationNavigation / crosshair / HouseholdNavigationUI / ObjectiveUI |
| 180 | BirdsEyeViewUI |

A click-owning overlay also needs its own `GraphicRaycaster` and a raycastable blocker (AGENTS.md rule 13).

- **Fades show every layer.** A CanvasGroup fade makes each Graphic translucent separately, so a bright border image placed *under* a dark surface shows through as a solid colour mid-fade. Use outline-only (ring) sprites for borders, and give faces/portraits their own `ignoreParentGroups` CanvasGroup when they should pop in opaque (character callouts, 2026-11-03).

## Fonts

- Headings, values, buttons: **Baloo 2 ExtraBold**. Use `Assets/Art/fonts/Baloo2 ExtraBold Dynamic SDF.asset` (dynamic, has ₱, `_FaceDilate` .12). The older static Baloo SDF lacks ₱.
- Body, captions: **Nunito SemiBold / Bold**. Use `Assets/Art/fonts/Nunito/Nunito SemiBold SDF.asset` and `Nunito Bold SDF.asset` (`_FaceDilate` .08). `Nunito.asset` is ExtraLight.
- Captions in the references are uppercase Nunito Bold with no letter spacing (e.g. "FUNDS AFTER PURCHASE", 15 px).
- Printed documents (bills, receipts): `Assets/Art/fonts/IBMPlexMono/IBMPlexMono Regular/Bold SDF.asset` (OFL, dynamic, has ₱, `_FaceDilate` .06). Handwriting: `NanumPenScript SDF`.

## Palette (sampled from the Item Review reference)

| Use | Hex |
|---|---|
| Modal fill (opaque) | #150D11 |
| Modal border, positive values, meters | #2DE5A5 (mint, 3 px border + soft outer glow) |
| Money / numbers / category pill text | #FFC83A (gold) |
| Primary text | #FFF3E0 (cream) |
| Card captions | #BDB3A6 |
| Soft captions | #B9AEA2 |
| Secondary label | #DED3C3 |
| Card fill / border | #221C1D / #463E3C |
| Divider | #31292A |
| Inactive meter segment | #413938 |
| Inactive star | #4C4F49 |
| Primary button gradient | #FCB021 → #F88D1D, ink #0B1F17 |
| Close button | #D90000 |

Treat these as starting points for other screens. Sample each reference again; screens drift.

## Asset locations

- References (1920x1080 PNGs) in `Assets/Art/References/`: Best Actions, Costs, Dashboard, Day-end, In-Game Screen, Room, Schedule, Shopping, Shopping - Item Review, ShoppingUIv1, Start Menu, Week Spend, Week-end, Weekly Budget.
- Figma exports (2x): `Assets/Figma/<Screen>UI/` and `Assets/Figma/_Shared/`. The manifest is `Assets/Figma/_Manifest/EXPORT_REPORT.md` + `manifest.json`. Older exports live in `Assets/Art/Figma/{InGameUI,ShoppingUI,StartUI}` and `Assets/_Project/HouseholdScheduleUI`.
- Appliance art: `Assets/Art/Appliances/` (500x500, named by model; `ApplianceInfoArt.For(model)` matches by sprite name).
- Generated screen sprites: `Assets/Art/ui/<Screen>/` (e.g. `Appliance Info/`).
- Title art: `Assets/Art/ui/Main Menu/main_menu_bg.png`, `Assets/Art/ui/wattzup_logo.png`.
- Known-bad sources: `Icon_Sparkle.png` (blank), `ReviewCartBtn.png` (label baked in), and the BuyPhaseUI item-modal numbers (they do not match the reference; see SKILL.md).

## Sound

- UI and story SFX: `StoryAudio.Play("<id>", volume)` with clips in `Assets/Resources/Audio/Story/`, generated by `Assets/Audio/Tools~/gen_story_audio.py`. They play while paused and follow the Effects volume.
- UI set: `ui_hover` (tiny tick), `ui_click`, `ui_confirm` (C6–G6 bells), `ui_deny` (two low thumps), `ui_open`/`ui_close` (airy swish), `ui_tab`, `coin`, `purchase`, `notify`, `objective_update`/`objective_complete` (mallets).
- Appliance Info adds `info_pop`, `info_star1..5` (C6 D6 E6 G6 A6 mallets) and `info_charge` (electric glide into an E6 ping).
- S01 Final Notice adds `notice_stamp` (drop whoosh, impact 0.12 s in: wood clack + saturated thump + paper slap + quiet D4/Eb4 rub) and `notice_marker` (ballpoint scribble); it reuses `paper` for slide in/out.
- The sound is soft, warm mallets and bells with airy swishes, no harsh beeps. Keep impacts audible on laptop speakers: most energy at 400–2000 Hz, not below 150 Hz (the first `notice_stamp` was 83% sub-150 Hz and inaudible), and match the ~-12 to -14 dB short-window RMS of `ui_confirm`/`purchase`. Keep new clips at -5 to -6 dBFS and play them at volume .3–.8 when several overlap.

## Data conventions on screens

- Money: reference screens use `₱` + thousands separators (`MainMenuUI.Peso`). Story text uses `"PHP 1,234"` (`StoryText.Peso`) because the static font lacks ₱. Pick one per screen; don't mix them. Funds: `StoryActI.Active ? StoryLedger.Cash : PlayerInventory.Budget`.
- Power meter: 12 segments via `BuyPhaseUI.PowerLevel` (labels like "Very Low").
- Appliance type: spaced enum name (`Light`, not `LED`, by catalogue policy). Profile: TitleCase of `EnergyRating`. On Power: rated watts ("7 Watts").
- Catalogue lookup: `ShopApplianceCatalogue.FindForSave(appliance.CatalogueVariantId)` when `appliance.UsesCatalogueEnergy`.

## Worked example: Appliance Info (`MainMenuUI.Appliances.cs`)

> **Superseded 2026-11-08 (K004):** the panel no longer follows the shop reference. It keeps the modal, stage, name and pill, and shows a status badge, a watts card (907, 257, 574x250) and a today's-schedule card (907, 527, 574x250) with the Schedule button at 1070, 797. The table below still describes the shop's item review in `BuyPhaseUI`.

Reference: `Shopping UI - Item Review.png`, with Add to Cart replaced by Schedule and the quantity row removed (2026-11-03; the right column was re-spaced to end at y 780, level with the stage). Frame coordinates are top-left x, y, w, h in px:

| Element | Rect | Notes |
|---|---|---|
| Modal | 372, 92, 1176, 896 | sprite includes a 28 px glow margin; 9-slice 136 |
| Title | 440, 154 | Baloo 47.7, cream |
| Close | 1425, 165, 56, 56 | |
| Item stage | 439, 257, 440, 523 | glow 410² masked by RectMask2D; shadow 565, 545, 190, 24 |
| Appliance art | 514, 274, 294, 294 | |
| Name | centred in 447.5, 592, 422 | Baloo 43.2 |
| Category pill | centred on x 659, y 678, h 38 | text Baloo 22.2 gold |
| Efficiency + 5 stars | 551, 730.5 / stars 634 + 28i, 734, 22² | |
| Description card | 907, 255, 574, 145 | Nunito 18.3, vertically centred (reference: h 109) |
| Stat cards 277x100 | 907/1204, 420 and 540 (gaps 20) | icon 44² at 17, 28; caption at 76, 19 (Nunito 13.9); value at 76, 38 (Baloo 25.2). Reference: 280x86 at 907/1201, 378/478 |
| Power meter | 907, 660, 574, 120 | segments 21 + 45i, 56, 39x18 inside; LOW/HIGH labels at y 88 (reference: 907, 578, 574x81) |
| Divider | 439, 806, 1042, 2 | |
| Funds | caption 440, 837 (Nunito Bold 15); value 440, 856 (Baloo 39.2, mint) | |
| Schedule button | 1070, 832, 411, 93 | gradient sprite, Simple type; label Baloo 35.5 |
| Story column | x 1544–1894 | today's 24 h strip (270 wide), status, glossary |

Timings: build with the CanvasGroup at alpha 0, capture the blurred backdrop at `WaitForEndOfFrame`, then `ApplianceInfoMotion.Begin()` fades it in over 0.2 s (the full motion timeline is in SKILL.md). Black scrim at .3 over the blur. Result: text ink within ±1–2 px of the reference, fills exact, and the shadow within 3 levels after tuning.

## Worked example: Day-end report (`StoryDailyReportUI`)

Reference `Day-end UI.png`; the Figma manifest (`Assets/Figma/_Manifest/manifest.json`, frame `DayEndUI`) gives exact rects and 9-slice borders, so read it before measuring. Sprites copied to `Assets/Art/ui/Day End/` (pill and badge made white so one sprite serves mint and amber); fonts Baloo 2 dynamic plus `Inter Regular/SemiBold SDF` (instanced from `inter.ttf`, opsz 14). Captions are Inter SemiBold with `characterSpacing` 14 (Figma 2.8 px at 20 px).

- **Figma glass alphas must be re-derived for Linear space.** Solve `a_lin = (T - P) / (S - P)` per channel in linear light (T = reference pixel, P = backdrop, S = sprite colour) and set `Image.color.a = a_lin / sprite_alpha`. Results: row card .11, week track .2, row track .3, pill .15–.2, badge .33, black scrim .78 (Figma .5), panel alpha raised 199 → 240. Before this the panel and rows read grey.
- Measured sizes (frame px): total Baloo 143.7 with cents `<size=71.7>`; names shrink to fit 225 px from 30 (the reference's 25 px "Presko Standard 2.5" is the same rule); cost Baloo 30; kWh Inter 19.3; "Next day" Baloo 33.3 ink #0B1F17. Result: ink within ±2 px except caption letter-spacing (≤5 px over a full line).

## Worked example: Dashboard tablet (`DashboardTablet`)

Reference `Dashboard UI.png`: a tablet in Ramon's left hand, first person. `Char_TabletBorder.png` is not usable as the bezel; the bezel, hand, forearm and glass were generated in Python (`Assets/Resources/UI/Dashboard/`, 34 sprites, maxTextureSize 4096 so the 2866 px screen is not halved).

- **TMP kerning cancels `characterSpacing`.** Pair adjustments ignore the spacing, so letters bunch up unevenly ("C O ST"). Clear `fontFeatures` and use the Figma em value (2.08 px at 13 px = 0.16 em, i.e. 16).
- Baloo 2 in TMP renders at the Figma point size; `ref_measure` PIL fits read ~3% small. Use the Figma sizes (30, 168, 24.43, 44).
- 3D lift: while moving, the tablet canvas is ScreenSpaceCamera through a private perspective camera into a RenderTexture shown in the backdrop canvas. At rest (tilt 0) it switches to ScreenSpaceOverlay, which is invisible. A view inside a fading CanvasGroup needs its own CanvasGroup with `ignoreParentGroups`, or the tablet fades with the scrim.
- Glass from Figma alpha: use the alpha as `clip(alpha / interior alpha)` for the shape, not as the mask itself, then composite in sRGB. Result: text ±2–4 px, fills within 0–2 levels.
- Detail pages (`DashboardTablet.Pages.cs`): keep the shared screen plain and make every glass panel a baked piece, so pages can swap panels. Use push navigation inside the held device (old layer eases in out, new one eases out in from the other side) rather than closing and reopening it.
- Hover plate in Linear space: a white ColorTint of .045 alpha read as a grey slab over the dark glass; .014 gives a soft lift. Scroll lists use `RectMask2D.softness` for faded edges. Rings are two `Filled/Radial360` Images (track + sweep) from one generated ring sprite.
