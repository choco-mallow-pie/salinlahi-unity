# SALINLAHI Unity — asset and attribution manifest

Every asset in `Assets/_Salinlahi` falls into one of four classes:

- **Original**: made for this project by the production sprint. The team owns it.
- **CC0 / PD**: public domain or CC0. Credit is given anyway.
- **OFL**: under the SIL Open Font License.
- **Prototype**: reused from the team's browser prototype (`choco-mallow-pie/salinlahi`). Its original credit is carried over.

"Reconstructed" means that the record does not show this detail, so it was invented for play.

## 3D models (`Art/Models`): original

All models were generated procedurally in Blender 4.x. The sources are the scripts in the sprint workspace: `hands.py`, `fort.py` and `memories.py`. Ask for them if they need to be checked in.

| File | Contents | Historical status |
|---|---|---|
| RizalArms.fbx | Rizal's forearms and hands on a 20-bone armature. They wear a dark coat sleeve and a white cuff. | Clothing is reconstructed (dark suit, as in the 1896 trial photographs). |
| RelativeArms.fbx | The same rig at 0.91 scale, used for the relative's hands. | Reconstructed. |
| FortSantiago.fbx | The cell: stone courses, a window embrasure, the door, table, chair, cot, lamp, the alcohol stove (*cocinilla*), plate, inkwell and pen, the poem sheet, the proof, the envelope and the notebook. | The cell layout is reconstructed. The stove and the hidden poem follow the accepted account (Trinidad Rizal, "something in the small stove"). |
| Berlin.fbx | A rented room: desk with drawer, sash window, bentwood chair, the Noli manuscript, proof, loan slip, a meal tray, gloves and a bowler hat. | Reconstructed. The loan and the printing at Berliner Buchdruckerei-Actien-Gesellschaft (1887) are documented; the room itself is not. |
| HongKong.fbx | Clinic in D'Aguilar Street: desk, shutters, door glass, patient silhouettes, eye chart, clock, bag, ledger, letters, handbell, lens case and lunch tin. | Reconstructed. The ophthalmic practice (1891–92) is documented; the furnishings are not. |

## Textures

| Path | Source | Licence |
|---|---|---|
| `Art/Textures/Materials/*` | Procedural PBR sets (stone, plaster, planks, wood, brass, iron, linen, felt, canvas, leather, bread, cloth, mortar, painted wood), made by `materials.py`. | Original |
| Same slots, fetched by **Salinlahi ▸ Fetch CC0 Textures** (29 Nov 2026) | Poly Haven 2K scans: fort stone `worn_rock_natural_01`, lime plaster and whitewash `painted_plaster_wall`, worn planks `wood_floor_worn`, dark planks `dark_wooden_planks`, table `wood_table_worn`, dark wood `american_walnut_veneer`, leather `fabric_leather_02`, mortar `rough_plaster_brick`. Each is at polyhaven.com/a/&lt;id&gt;. Diffuse and GL normal are used as downloaded. The ARM map is repacked into the URP metallic/AO/smoothness layout. Full list in `Docs/TEXTURE_SOURCES.txt`. | CC0 1.0 |
| `Art/Textures/Props/page_*`, `pages_edge`, `paper_*` | The poem sheet. The Spanish text is stanzas 1–3 and 12–14 of the 1896 farewell poem. It was checked against Project Gutenberg #18600 and Wikisource. Editions differ in punctuation; this one uses modern accents. The handwriting is a script font plus ink-bleed filtering. It is **not** a facsimile of Rizal's hand. | Text PD. Image original. |
| `proof_*` | A Noli proof sheet with an 1887 Berlin imprint line. | Imprint wording **reconstructed**. Image original. |
| `manuscript_*` | Noli me tángere, chapter I, opening lines in Spanish. | Text PD (1887). Image original. |
| `envelope_*`, `letter_*` | Envelopes and letters. Only the address wording "A mi familia" / "A los filipinos" follows the record. | Reconstructed. Original. |
| `loan_slip`, `ledger_page`, `bag_tag`, `eye_chart`, `clock_face` | Period-style paperwork and objects. Names and figures are invented. | Reconstructed. Original. |
| `record_en_*`, `record_fil_*` | The in-game record pages, in English and Filipino. | Original |
| `berlin_outside` | Derived from the prototype's `scenery/berlin.webp`: Library of Congress item 2002713620. It is colour-graded, blurred and seen through glass. | LoC, no known restrictions per the prototype README. **Confirm on loc.gov** (the page was unreachable from the build machine). |
| `hk_outside` | Derived from the prototype's `scenery/harbour.webp`: John Thomson, "The harbour, Hong Kong", 1868–1871, Wellcome Collection (works/fyzgdx28). | PD by age. The Wellcome site states CC BY 4.0, so it is attributed in the credits. |
| `family_*`, `patient_*`, `pale_ring`, `frost*`, `fort_sky` | Silhouettes, ring, frost and sky. | Original |
| `UI/TitleShade.png`, `UI/Seal.png` | Title vignette and wax-seal emblem. | Original |

## Audio (`Resources/Audio`)

| Path | Source | Licence |
|---|---|---|
| `Voice/en/*.ogg`, `Voice/fil/*.ogg` | The prototype's `public/voice/en|tl/*.mp3`, converted to Vorbis q5 mono. F01 is trimmed at the caption stop time (6.35 s EN, 7.12 s FIL) with an 80 ms fade. The voices are Microsoft stock voices James, Angelo, Álvaro and Blessica, as the team recorded them. | Prototype. The team must confirm that the TTS terms allow the voices in a distributed build. |
| `SFX/AUD_HK_COUGH.wav` | Joseph SARDIN, "Man cough #9", https://bigsoundbank.com/man-cough-9-s2187.html. High-pass 180 Hz, low-pass 2.6 kHz and a short echo, so it sounds as if it is behind the glass. | CC0 |
| Every other `SFX/*`, `Ambience/*` and `UI/*` clip not listed below | Synthesized from `synth.py` (modal contact sounds, filtered noise, Karplus–Strong strings, convolution rooms). Every bed loops seamlessly with an equal-power crossfade. | Original |
| `Music/title.wav` | An original solo-guitar theme: A minor, 3/4, 66 bpm, 16 bars, Karplus–Strong plucked strings in a convolution room. | Original |

### Recorded sounds (BigSoundBank, CC0), added 29 Nov 2026

These replace the synthesized versions. The originals are by Joseph SARDIN, released on BigSoundBank under CC0 with no attribution required; they are credited anyway. Each clip was converted to Ogg Vorbis q5 at 48 kHz. The synthesized versions they replaced are kept in `QA/synth_replaced/`, outside the build.

| Clip | Source | Processing |
|---|---|---|
| `Ambience/hk_rain_shutters.ogg` | “Rain on car windshield #2” (bigsoundbank.com/s1297.html) | 8–58 s; high-pass 120 Hz, low-pass 8 kHz; 2.5 s equal-power loop seam |
| `Ambience/fs_wind_embrasure.ogg` | “Whistling of the Wind #1” (bigsoundbank.com/s147.html) | 4–58 s; band-limited 110 Hz–3.2 kHz (heard through the embrasure); 3 s loop seam |
| `Ambience/ber_street.ogg` | “Footsteps of horses rue Christine” (bigsoundbank.com/s979.html) | 2–52 s; low-pass 1.7 kHz and a short room (street heard through the closed sash); 2.5 s loop seam |
| `Ambience/hk_harbour_far.ogg` | “Gulls on the Harbor” (bigsoundbank.com/s2573.html) | 10–70 s; low-pass 2.6 kHz and distance reverb (harbour beyond the shutters); 3 s loop seam |
| `Ambience/hk_clock.ogg` | “Grandfather clock, ticking” (bigsoundbank.com/s1567.html) | six whole tick-tock cycles (13.01 s) cut on the beat so it loops without a seam |
| `SFX/AUD_BER_PRESS.ogg` | “Heidelberg printing press #1” (bigsoundbank.com/s3404.html) | 1–23 s; low-pass 2.4 kHz with room (the press works in the next building); 1.5 s loop seam |
| `SFX/AUD_HK_BELL.ogg` | “Bell #1” (bigsoundbank.com/s2113.html) | first 2.5 s of the shaken bell, 0.7 s fade, small clinic room |
| `SFX/drawer_open.ogg` | “Wooden drawer, opening” (bigsoundbank.com/s1499.html) | 0.55–1.17 s, trimmed to the action |
| `SFX/drawer_close.ogg` | “Wooden drawer, closing” (bigsoundbank.com/s1500.html) | 0.75–1.39 s, trimmed to the action |
| `SFX/book_close.ogg` | “Closed book #1” (bigsoundbank.com/s1410.html) | 0.3–1.22 s, trimmed to the action |
| `SFX/page_turn_1.ogg` | “Pages that turn #1” (bigsoundbank.com/s493.html) | 0.55–1.65 s: one page |
| `SFX/pencil_mark.ogg` | “Pencil #4” (bigsoundbank.com/s3235.html) | 0.55–1.85 s: two strokes |
| `SFX/paper_crease_1.ogg` | “Ball paper #5” (bigsoundbank.com/s1224.html) | 0.50–1.15 s |
| `SFX/paper_crease_2.ogg` | “Ball paper #5” (bigsoundbank.com/s1224.html) | 1.20–1.85 s |
| `SFX/AUD_FS_SENTRY.ogg` | “Step, Shoe on Stone Staircase” (bigsoundbank.com/s606.html); “Keys and lock #1” (bigsoundbank.com/s2414.html) | steps 1.40–4.40 s of #606 + keys 1.70–3.80 s of #2414; low-pass 1.8 kHz and room (through the door) |
| `SFX/AUD_FS_ARRIVAL.ogg` | “Marching in #2” (bigsoundbank.com/s3024.html); “Keys and lock #1” (bigsoundbank.com/s2414.html); “Lock” (bigsoundbank.com/s191.html); “Creaking door #3” (bigsoundbank.com/s3206.html) | marching 0–6.2 s of #3024 (rising), keys #2414, lock 1.2–3.7 s of #191, creak 0.1–3.2 s of #3206; low-pass 2.2 kHz with room |
| `SFX/AUD_FS_LEAVE.ogg` | “Creaking Door #2” (bigsoundbank.com/s3205.html); “Lock” (bigsoundbank.com/s191.html); “Marching in #2” (bigsoundbank.com/s3024.html) | creak 0.2–2.6 s of #3205, lock 6.9–9.4 s of #191, marching 0.5–6.7 s of #3024 (falling); low-pass 1.9 kHz with room |

## Fonts (`Fonts/`)

- Cormorant Garamond Medium and Medium Italic (Christian Thalmann): OFL 1.1.
- Barlow Regular and SemiBold (Jeremy Tribby): OFL 1.1.
- Allura (Robert Leuschke): OFL 1.1. It is baked into the handwriting textures only.

The licence texts sit next to the font files.

## Code and shaders

Everything in `Scripts/`, `Shaders/` and `UI/` is original.

The MCP for Unity package (CoplayDev, MIT) is an editor-only development dependency. **Remove it from `Packages/manifest.json` before a release build** if the team prefers.

## Paid or restricted assets

None. No paid resources were used or bought.
