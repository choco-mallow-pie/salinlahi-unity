---
name: unity-texture-face-animation
description: "Animate a Unity 3D character's face by swapping matching UV textures for idle, blinking, talking and sleeping; wire real dialogue states and optionally create a recording scene. Use for texture-based faces like Ced's NewBro pilot, not skeletal body animation, blendshapes or UI portraits."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Texture-swapped character faces

Start with [unity-workflow-router](../unity-workflow-router/SKILL.md). Use the existing renderer, shader and dialogue lifecycle. A small texture driver is enough for this style; separate Animator clips and materials per frame are unnecessary.

## Reuse the working pilot

Paths below are relative to the project root. Read current source through CodeGraph before adapting it.

| Purpose | Implementation |
|---|---|
| Runtime texture driver | [CedFaceAnimation.cs](../../../Assets/Scripts/Animation/CedFaceAnimation.cs) |
| Conversation/story-line speaker state | [FamilyDialogueUI.cs](../../../Assets/Scripts/UI/FamilyDialogueUI.cs), `TalkingSpeaker` |
| Callout speaker state | [StoryBarkUI.cs](../../../Assets/Scripts/Story/ActI/StoryBarkUI.cs), `TalkingSpeaker` |
| Prefab wiring through Editor APIs | [Setup.cs](../../../Tools/CedFacePilot/Setup.cs) |
| Recording scene builder | [BuildScene.cs](../../../Tools/CedFacePilot/BuildScene.cs) |
| Preview controls/loop | [CedFacePilotPreview.cs](../../../Assets/Scripts/Animation/CedFacePilotPreview.cs) |
| Repeatable live checks | [PreviewCheck.cs](../../../Tools/CedFacePilot/PreviewCheck.cs) |
| Named save backup/restore | [SaveProtection.cs](../../../Tools/CedFacePilot/SaveProtection.cs) |

Ced uses `Assets/Animations/Integrated/SceneCharacters/SampleScene/BrotherAnimated.prefab`. Its visible skinned renderer is a child named `Cube`; the root's helper renderer is not the face target. The material slot is 0 and the shader is URP/Lit. Textures live in `Assets/Art/Model_Tex_Temp`: `NewBro.jpg` is neutral, `NewBro_blink.jpg` closes the eyes, and `NewBro_Talk1.jpg` through `NewBro_Talk3.jpg` are mouth poses. The preview is `Assets/Scenes/CedFacePilot.unity`.

For Ced, reuse the driver and update its serialized references. For another character, adapt the driver and identity check; generalize into a shared component when the current request needs multiple characters. Do not copy Ced's name, slot or mesh name blindly.

## Establish the assets and state contract

- Inspect the images and actual prefab renderer/material slot. Frames must share dimensions and UV placement. Keep body, clothing and hair identical across frames. Prefer lossless PNG for future artwork to avoid whole-atlas JPEG changes.
- Identify exact dialogue names/roles and relevant presentation routes. Ced's aliases are `Ced`, `Son` and `Brother`. Match normalized identity exactly, not by substring.
- Define idle, speaking, resting and actual pause behaviour. Clock-paused conversations still animate; hidden/suspended callouts and another speaker do not move this character's mouth.

## Drive the texture without changing the shared material

Serialize the renderer, material index, neutral texture, blink texture and mouth array. Follow the existing per-slot `MaterialPropertyBlock` pattern: capture the original block on enable, read the current block before changing its texture, and apply to the same index. Use `_BaseMap` for URP/Lit; inspect other shaders before adapting. Write only when the texture changes, preserve other properties, and restore the original override on disable.

Avoid `renderer.material` allocations, per-frame materials and shared-material mutations. Keep the existing body Animator and root-motion contract.

Pilot timings are useful starting points:

- Idle: irregular blinks every 2.5–5.5 seconds, closed for about 0.12 seconds.
- Speaking: a different mouth pose every 0.09–0.16 seconds, including neutral as a brief rest.
- Blink: briefly takes priority. The supplied blink also closes the mouth; combined closed-eye/talking textures are a later upgrade if this interruption is noticeable.
- Resting: closed eyes while `HumanBehaviorAgent.CurrentState` is `RestingOnBed`, unless speech takes priority.

Use unscaled time so simulation speed does not accelerate the face and paused-clock dialogue works. Respect actual menu/input/save blockers. Keep preview hooks small: `SetPreviewTalking(bool)` and `Blink()` let a recording scene demonstrate the same driver.

## Connect speech to presentation

`FamilyDialogueUI.TalkingSpeaker` returns the normalized name only while dialogue is visible and typing. `StoryBarkUI.TalkingSpeaker` returns it only while a visible callout reveals text, after its entrance delay. The driver reads these states; audio is not required for the animation.

For a new dialogue route, expose equivalent real state at its owner. Stop the mouth when reveal finishes, the player reveals/skips the line, choices appear, another speaker takes over, or the UI closes/suspends. A loop tied to the whole panel lifetime would keep moving while the player reads. This is stylized speech motion, not phoneme lip sync.

## Wire and save through the Editor

Adapt `Setup.cs`: load prefab contents, find the textured skinned renderer, add/reuse the driver, assign direct references with `SerializedObject`, save and unload the prefab. Verify the serialized renderer belongs to that character's hierarchy. Direct references include textures in builds without moving them to Resources.

Execute builders outside Assets through the discovered Pipeline `script run` route. Batch edits before one explicit compile. Preserve dirty scenes and user data; leave the requested scene saved in Edit Mode. Never hand-edit scene/prefab YAML.

## Create a recording scene when requested

Adapt `BuildScene.cs` and `CedFacePilotPreview.cs`. The builder creates a new scene and replaces the active scene: preserve existing work and preview customizations before running it.

Use one prefab instance, a steady close-up camera framed from visible mesh bounds, frontal lighting and a quiet background. Keep its Animator, disable navigation/gameplay behaviours on this instance, and hide globally bootstrapped gameplay canvases only inside the preview. Preserve gameplay build order unless a change is requested.

The scene loops idle for 4 seconds, talking for 6, then deliberate blinks for 3. Buttons/keys are `A` auto, `I` idle, `T` talking, `B` blink, and `H` hide/show controls and cursor. Manual modes hold until changed. Reuse this preview instead of creating a second framework.

## Verify a bounded result

- Sample the renderer's per-slot override in Play Mode: neutral, blink and every mouth frame must appear. Check neutral restoration, disable/re-enable and a complete automatic cycle when a recording scene is requested.
- Use a long manual talking preview for random-pose coverage. A short native line need only demonstrate activation and cleanup; it cannot guarantee every random pose. Re-check whether the line is still typing before advancing, so a test does not close it and observe the next speaker.
- Wait for named auto stages, not a count of distinct captions: a stale manual caption can inflate that count. Confirm advancing frames and fresh, nonempty evidence.
- Smoke-check a real dialogue route and the other-speaker listener state when relevant. Distinguish callback tests from hardware input, full story journeys and actual recording-software checks.
- Capture Game View through `ScreenCapture` for overlay UI and inspect the image. Capture a blink within its active interval. Keep evidence outside shipping Assets in a fresh run directory; adapt the pilot check/save scripts' fixed evidence path before another run.

Stop after the required checks pass. Report scene path, controls, observed behaviour and material limits. Follow the project's session-note requirement.
