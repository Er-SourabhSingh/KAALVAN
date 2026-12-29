# Technical Architecture

Written for a beginner: each choice says **what**, **why**, and what we avoided. Only the small prototype has been built; the rest is design. Budgets are targets. For the 1907 game, `ANDROID_OPTIMIZATION.md` holds the current performance numbers.

## 1. Principles

1. **Small parts, one job each.** No giant `GameManager`.
2. **Data separate from logic.** Numbers live in ScriptableObjects (Unity data files edited in the Inspector).
3. **Logic does not know about UI.** Gameplay announces "health changed"; the UI listens.
4. **Pure C# where possible.** Rules such as inventory weight do not need Unity, so they can be tested automatically in milliseconds.
5. **Simplest thing that works.** Add a tool only when a measured problem needs it.

### Layers (each may use only those below it)

```
UI            screens, HUD, touch controls
Gameplay      player, animals, missions, hunting, tracking
Core          events, save, time, scene loading, shared interfaces
Data          ScriptableObject definitions
```

### Technology choices

| Choice | Why | Avoided |
|---|---|---|
| Unity 6.7 LTS + C# (D-01) | Large learning community; strong Android support | Unreal (heavier for a beginner on mobile) |
| URP | Unity's scalable pipeline for phones | HDRP (not for mobile) |
| Input System package | Touch, keyboard and gamepad through one set of actions | Old Input Manager |
| Cinemachine | Proven camera follow and collision | Custom camera code |
| AI Navigation (NavMesh) | Standard pathfinding | Custom pathfinding |
| uGUI + TextMeshPro (D-06) | Most tutorials and touch examples | Mixing two UI systems |
| Newtonsoft JSON package | Handles dictionaries and versions; readable saves | `BinaryFormatter` (unsafe) |
| No dependency-injection framework | One bootstrap script is enough | Zenject, VContainer |
| No Addressables at first | Extra complexity; add only if memory or download size requires it | Early optimisation |

## 2. Project structure

```
c:\KAALVAN\
├─ README.md
├─ Documentation\          all planning and QA documents
│  └─ Specs\               one spec per milestone
└─ Game\                   Unity project 
   ├─ Assets\
   │  ├─ _Project\
   │  │  ├─ Art\           Characters, Animals, Environment, Vegetation, Materials
   │  │  ├─ Animations\    Player, Animals
   │  │  ├─ Audio\         Music, Wildlife, Environment
   │  │  ├─ Prefabs\       Player, Animals, Environment, UI
   │  │  ├─ Scenes\        Boot, MainMenu, World, Pali, Roads, Sets
   │  │  ├─ Scripts\       Core, Data, Player, Camera, Animals, Tracking, Missions,
   │  │  │                 Inventory, Survival, World, UI, Audio, SaveSystem
   │  │  ├─ ScriptableObjects\
   │  │  ├─ Settings\      URP assets, input actions, quality
   │  │  ├─ UI\            sprites, fonts
   │  │  └─ Tests\         EditMode, PlayMode
   │  └─ ThirdParty\       one folder per outside asset, each with LICENSE.txt
   ├─ Packages\
   └─ ProjectSettings\
```

Folders are created when first needed; empty ones are not added. Differences from the brief:
- `Scripts\AI` is merged into `Scripts\Animals`, because all AI here is animal AI.
- `Tracking` and `Data` are added.
- `Scenes\World` holds the map squares; Pali and the road stages are separate scenes.

**Assembly definitions** divide code into `Kaalvan.Core`, `.Data`, `.Gameplay`, `.UI`, `.App` (startup), `.Editor` and `.Tests`. This enforces the layers and speeds up compiling.

## 3. URP configuration

Three quality levels, chosen at first start and changeable in Settings.

| Setting | Low (baseline) | Medium | High |
|---|---|---|---|
| Target FPS | 30 | 30 | 60 where stable |
| Render scale | 0.70 | 0.85 | 1.0 |
| Shadow distance / cascades | 25 m / 1 | 40 m / 2 | 60 m / 2 |
| Shadow map | 1024 | 2048 | 2048 |
| MSAA | Off | 2× | 4× |
| HDR | Off | Off | On |
| Post-processing | None | Colour + vignette | + light bloom |
| Additional lights | 1 per object | 2 | 4 |
| Grass distance | 20 m | 35 m | 50 m |

- One real-time shadow light only: the sun or moon.
- **Forward rendering to begin with.** In stage 1 we compare it with Forward+ and GPU Resident Drawer on the phone. The latter can cut CPU work in repeated scenery such as forests, but can also add GPU cost, so we measure.
- No real-time global illumination, screen-space reflections or volumetric fog. Mist uses distance fog plus soft planes.
- Water: one simple shader; no planar reflection.

## 4. Scenes and world streaming

| Scene | Contents |
|---|---|
| `Boot` | Starts services, then the menu |
| `MainMenu` | UI |
| `Core` | Player, camera, HUD, sun, weather, managers |
| `Champawat_<square>` | One 500 m square, for example `Champawat_G3` (100 in all) |
| `Champawat_Far` | Light model of the whole 5 × 5 km area, always loaded |
| `Pali`, `Road_1` to `Road_3`, `Sets_Prologue` | Separate small maps |

`WorldStreamer` keeps the current square and neighbours within 150 m, at most 9, and drops squares beyond 250 m. The gap prevents repeated loading at a border. Positions stay within 2.5 km of the centre, so number precision is not a problem.

Terrain is edited as Unity Terrain and exported to meshes with three detail levels. Trees come from a small placement file per square, not from saved objects. Stages 1 and 2 need only four squares, so the streamer is written in stage 2 and tested with those.

`GameBootstrap` creates services in a fixed order and passes them to those who need them.

## 5. Player

| Component | Job |
|---|---|
| `PlayerInputReader` | Turns touch or keys into intentions (move, look, jump) |
| `PlayerMotor` | Moves the `CharacterController`; gravity, slopes, jumping |
| `PlayerStateMachine` | Grounded, Airborne, Crouched, Aiming, Climbing, InTree, Building, Disabled |
| `PlayerAnimator` | Sends speed and state to the Animator |
| `PlayerInteractor` | Finds the best nearby `IInteractable` |
| `PlayerNoise` | Reports noise radius to animals |
| `FearModel` | Pure C#: fear sources in, heartbeat and sway out. Tested without Unity |
| `TreeClimber` | Moves the player along marked climb points |
| `MachanBuilder` | Fixed build steps at marked forks; no free building |

**Why `CharacterController`, not Rigidbody?** Predictable movement on slopes and steps with no sliding or physics surprises.

`PlayerMotor` receives intentions and never reads touch directly.

## 6. Camera and animation

**Camera:** Cinemachine cameras for Explore, Aim (first-person or close shoulder), Focus and Dialogue. Collision pulls the camera in; it never goes through terrain.

**Human animation:** Unity *Humanoid* rigs, so one animation set works for every character. A blend tree mixes idle, walk, jog and run by speed. An upper-body layer handles aiming and carrying.

**Animal animation:** *Generic* rigs, since each species has its own skeleton. Movement speed drives animation speed to reduce sliding feet. Animator culling is on, and distant animals update less often.

## 7. Animal AI

A hand-written **state machine** (D-11): easy to read, easy to debug and cheap to run. Behaviour trees would be considered only if a species needs more than about 12 states.

```
AnimalBrain (chooses state)
 ├─ AnimalSenses   sight cone, hearing, smell with wind
 ├─ DailyPlan      place by hour, weather, fear
 ├─ AnimalMotor    NavMeshAgent movement
 ├─ AnimalAnimator
 └─ SpeciesData    ScriptableObject with every number
```

States and cost levels are defined in `WILDLIFE_AI_DESIGN.md`. The tigress uses the same body but takes orders from `StoryDirector`, never from chance.

**Noise:** the player or a gun calls `NoiseSystem.Emit(position, radius)`. Only animals in range are told; animals never search for sounds.

Thinking is spread across frames. At most **12 thinking animals**, 6 fully animated.

NavMesh is baked per square and loaded with it. Fixed story movements use hand-made paths.

## 8. Tracking

- `Sign` data: type, species, position, direction, time made, individual ID, attributes.
- **Mission trails** are placed by hand, so the story always works.
- **Living trails** are recorded by animals every 1.5 m on soft ground, with a fixed-size list (300 per square); the oldest are removed first.
- Visible prints come from an object pool, maximum 60, only within 25 m.
- Age is calculated from game time when viewed. Nothing updates every frame.
- Ground softness is read from the painted terrain layer.

## 9. Missions and dialogue

- `MissionDefinition` (data): ID, prerequisites, ordered objectives, checkpoints, results.
- `MissionRunner` (logic): Locked → Available → Active → Completed or Failed.
- Objectives are small reusable types: *Reach, Talk, CollectSigns, Order, Guard, Escort, Hunt, Cinematic*. A new mission should normally need no new code.
- Objectives **listen for events** ("sign examined") instead of checking every frame.
- `StoryState` holds flags and village trust. History never changes with trust.
- Dialogue is a node table: line, speaker, choices, conditions, effects. We build this small system rather than add a large tool.

## 10. Hunting, cartridges and supplies

- `HitZone` colliders on each animal: Head, Neck, HeartLung, Body, Limb. `HuntRules` (pure C#) turns zone and angle into *Kill, DelayedKill, Wound*.
- Story shots in M11 have a `ScriptedOutcome`, so a perfect early shot cannot break history.
- `Weapon` data: barrels, load time, sway, sight offset by distance, sound, smoke.
- `CartridgeBag` (pure C#): counts per type. `TryTake` returns success or a reason. The same count is saved at each checkpoint, so reloading never adds cartridges.
- `Ledger` (pure C#): credit, work done, orders with delivery day. No connection to any payment system.
- `GameClock` is the single source of time for light, animals, sign age and deliveries.

There is no hunger or thirst meter: the brief asks for no unnecessary survival systems. Rest and food appear in the story.

## 11. Saving

| Topic | Design |
|---|---|
| Format | JSON with a `version` number |
| Location | `Application.persistentDataPath/saves/` |
| Slots | 3 manual + 1 autosave |
| Safe writing | Write temporary file → verify → keep old as `.bak` → rename |
| Damage detection | Checksum; if invalid, load `.bak` and tell the player |
| When | Mission checkpoint, sleeping, app going to background |
| Versions | Step-by-step upgrades (v1→v2→v3), each with a test |

Each system implements `ISaveable` and owns its part of the file. Saves refer to stable text IDs, never object names. The checksum finds damage; it does not stop cheating, which is acceptable for a single-player game.

Settings are stored separately, so a damaged save never loses them.

## 12. Audio

- Mixer groups: Music, Ambience, Wildlife, Effects, UI.
- Maximum 24 voices; `AudioSource` objects are pooled.
- Ambience is built from layers: wind, birds, insects, water, chosen by zone, time and weather.
- **Silence is information:** birds and insects fade when the tiger is near.
- Long sounds stream (Vorbis); short sounds load compressed.

## 13. UI

- uGUI with a Canvas Scaler (reference 1920 × 1080, match height).
- Separate canvases for static and frequently changing HUD parts, which reduces redraw cost.
- `ScreenManager` keeps a stack of screens, so Android Back always closes the top one.
- Screens read data and listen to events. They never contain game rules.
- All text uses keys (Localization package), even when only English exists.

## 14. Events and data flow

C# events on the owning object, for example `SurvivalStats.Changed`. Only truly global messages go through a small `GameEvents` class: sign examined, animal killed, mission changed, day changed.

Listeners subscribe in `OnEnable` and unsubscribe in `OnDisable`. Forgetting this is a common beginner bug, so it is a review item.

## 15. Multiplayer

Not planned. The true story has one hunter. The old design is in `Archive_1974/`.

## 16. Backend

None. Fully offline, no account, no personal data, no analytics.

## 17. Android build

| Setting | Value |
|---|---|
| Scripting backend | IL2CPP |
| Architecture | ARM64 only |
| Minimum / target API | 29 / 36 or Play's current requirement |
| Graphics API | Vulkan first, OpenGL ES 3 as fallback |
| Texture compression | ASTC |
| Orientation | Landscape, both directions |
| Testing format | APK, Development Build |
| Release format | AAB, signed |

- 16 KB memory pages are required by Google Play. Every native plug-in must support them; we check in stage 1 and before release.
- Large content uses Play Asset Delivery if the base download exceeds Play's limit (recheck the number in stage 7).
- **The signing key is never in Git.** Keep two backups in separate places. Passwords go in a password manager.
- Builds use one editor menu command, so every build has the same settings and a version number.
- No paid build server; local builds are enough.

## 18. Performance

Budgets, streaming and measuring rules are in `ANDROID_OPTIMIZATION.md`.

### Monitoring

- Development builds show FPS, frame time, memory and animal count.
- Unity Profiler and Frame Debugger over USB; Memory Profiler package at each stage.
- Every stage records the same 5-minute walk in `TEST_EXECUTION_REPORT.md`, so slowdowns are found early.
- Adaptive Performance is evaluated in stage 7.

### Standard techniques

LOD groups (3 levels, then removed), occlusion culling in village and ravine, GPU instancing for vegetation, texture atlases, baked light for village interiors, object pools, and no `Find` or `GetComponent` inside `Update`. Frustum culling is automatic.

## 19. Error handling

- Missing data asset: log an error with its ID, use a visible placeholder and continue.
- Validation tests check for duplicate IDs, missing text keys and missions that cannot be reached.
- Release builds keep a small local log that the player can share. No analytics in Release 1.
