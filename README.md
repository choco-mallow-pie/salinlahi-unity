# SALINLAHI: Ang Unang Pilipino (Unity)

This is the Unity production build of Team Choco Mallow Pie's game about José Rizal's last afternoon in Fort Santiago. It is a first-person, hands-forward piece set in three rooms: the death cell (29 December 1896), Berlin (March 1887) and Hong Kong (June 1892). Match shots on a shared prop carry the player between them.

The browser prototype and the screenplay live in [choco-mallow-pie/salinlahi](https://github.com/choco-mallow-pie/salinlahi). This repository holds only the Unity project.

## Open it

1. Install Unity **6000.3.29f1** (6.3 LTS) with *Windows Build Support (Mono)*.
2. Clone it: `git clone https://github.com/choco-mallow-pie/salinlahi-unity`. It's about 250 MB and needs no Git LFS.
3. In Unity Hub, choose **Add ▸ Add project from disk**, pick the clone, then open `Assets/_Salinlahi/Scenes/Main.unity` and press Play.

The four scenes are generated. If they are missing or stale, run **Salinlahi ▸ Build Everything**. That command sets up the project and the URP quality tiers, then creates the materials, remaps the models and builds the scenes. **Salinlahi ▸ Fetch CC0 Textures (Poly Haven)** re-downloads the surface scans.

## Menu

| Item | What it does |
|---|---|
| Salinlahi ▸ Build Everything | Builds the whole project (steps 1–5) |
| Salinlahi ▸ Build Windows (64-bit) | Writes `Builds/Windows/Salinlahi.exe` |
| Salinlahi ▸ QA ▸ Run Critical Path / Run Full Afternoon / Run Menus | Editor-only automated playthroughs. They write captures and a report to `QA/` |
| Salinlahi ▸ QA ▸ Record Full Afternoon | Uses Unity Recorder to make a 1080p30 MP4 of the full playthrough |

QA and recording code lives in the Editor assembly. It never ships, and none of it shows in the game's UI.

## Layout

```
Assets/_Salinlahi/
  Art/Models        Blender-generated FBX: arms (20-bone rig), FortSantiago, Berlin, HongKong
  Art/Textures      procedural sets + Poly Haven CC0 scans; prop textures (pages, proof, letters…)
  Resources/        Audio (Voice/en|fil, SFX, Ambience, UI, Music), Localization, Credits
  Scripts/Runtime   Core · Player · Interaction · Hands · Rooms · Transitions · Audio · Rendering · UI
  Scripts/Editor    builder, import rules, texture fetch, QA driver, recorder
  Shaders           MatchComposite, LightShaft, Flame
  UI                USS theme
Docs/               ASSET_MANIFEST.md (sources, licences, what is reconstructed), TEXTURE_SOURCES.txt
```

## Integration hooks

`Salinlahi.Core.GameEvents` raises these events:

- `HoldCompleted`
- `ActionCompleted`
- `Tapped`
- `HoldCancelled`
- `RoomEntered`
- `TransitionStarted`
- `CueStarted` and `CueFinished`
- `Gazed`
- `IdleHint`
- `RecordOffered`

Analytics, achievements or a teacher dashboard can subscribe to them without touching the room code.

Game state is the screenplay's state table (`GameStore.State`). It is written only when an action completes and is saved to `persistentDataPath/salinlahi_save.json`.

## Credits and licences

See `Assets/_Salinlahi/Resources/Credits.txt` and `Docs/ASSET_MANIFEST.md`:

- **Paid assets:** none are used.
- **Scans and sounds:** surface scans are Poly Haven (CC0), and recorded sounds are BigSoundBank (CC0).
- **Fonts:** under the SIL Open Font License.
- **Voices:** stock TTS voices, as recorded by the team.
- **Historical texts:** the poem and the Noli are in the public domain.
- **Reconstructed details:** furnishings and paperwork are reconstructions, and each one is labelled as such in the manifest.
