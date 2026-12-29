# Technical Architecture

Written for a beginner: each choice says **what**, **why**, and what we avoided. Nothing here has been built or measured yet. All budgets are design targets to be confirmed on a real phone.

## 1. Principles

1. **Small parts, one job each.** No giant `GameManager`.
2. **Data separate from logic.** Numbers live in ScriptableObjects (Unity data files edited in the Inspector).
3. **Logic does not know about UI.** Gameplay announces "health changed"; the UI listens.
4. **Pure C# where possible.** Rules such as inventory weight do not need Unity, so they can be tested automatically in milliseconds.
5. **Simplest thing that works.** Add a tool only when a measured problem needs it.

### Layers (each may use only those below it)

```
UI            screens, HUD, touch controls
Gameplay      player, animals, missions, survival, tracking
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
└─ Game\                   Unity project (created in M1)
   ├─ Assets\
   │  ├─ _Project\
   │  │  ├─ Art\           Characters, Animals, Environment, Vegetation, Materials
   │  │  ├─ Animations\    Player, Animals
   │  │  ├─ Audio\         Music, Wildlife, Environment
   │  │  ├─ Prefabs\       Player, Animals, Environment, UI
   │  │  ├─ Scenes\        Boot, MainMenu, CharacterSelection, World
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
- The forest and village are parts of one world, so they share `Scenes\World`.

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
- **Forward rendering to begin with.** In M4 we compare it with Forward+ and GPU Resident Drawer on the phone. The latter can cut CPU work in repeated scenery such as forests, but can also add GPU cost, so we measure.
- No real-time global illumination, screen-space reflections or volumetric fog. Mist uses distance fog plus soft planes.
- Water: one simple shader; no planar reflection.

## 4. Scenes and world streaming

| Scene | Contents |
|---|---|
| `Boot` | Starts services, then loads the menu |
| `MainMenu`, `CharacterSelection` | UI and preview stage |
| `World_Core` | Player, camera, HUD, sun, weather, managers |
| `World_<tile>` | One 500 m tile, e.g. `World_C2` |

Tiles load **additively** (on top of `World_Core`) and asynchronously: the current tile plus neighbours within 150 m. They unload beyond 250 m. The gap between the two distances prevents repeated loading at borders.

Distant hills are one low-detail mesh that is always loaded. M4–M7 use only C2, so `WorldStreamer` is not built until M8.

`GameBootstrap` creates services in a fixed order and passes them to those who need them. This is the only place that "knows everything".

## 5. Player

| Component | Job |
|---|---|
| `PlayerInputReader` | Turns touch or keys into intentions (move, look, jump) |
| `PlayerMotor` | Moves the `CharacterController`; gravity, slopes, jumping |
| `PlayerStateMachine` | Grounded, Airborne, Crouched, Aiming, Climbing, Disabled |
| `PlayerAnimator` | Sends speed and state to the Animator |
| `PlayerInteractor` | Finds the best nearby `IInteractable` |
| `PlayerNoise` | Reports noise radius to animals |

**Why `CharacterController`, not Rigidbody?** Predictable movement on slopes and steps with no sliding or physics surprises.

`PlayerMotor` receives intentions and never reads touch directly. The same motor can later be driven by the network.

## 6. Camera and animation

**Camera:** Cinemachine cameras for Explore, Aim (first-person or close shoulder), Focus and Dialogue. Collision pulls the camera in; it never goes through terrain.

**Human animation:** Unity *Humanoid* rigs, so one animation set works for every character. A blend tree mixes idle, walk, jog and run by speed. An upper-body layer handles aiming and carrying.

**Animal animation:** *Generic* rigs, since each species has its own skeleton. Movement speed drives animation speed to reduce sliding feet. Animator culling is on, and distant animals update less often.

## 7. Animal AI

A hand-written **state machine** (D-11): easy to read, easy to debug and cheap to run. Behaviour trees would be considered only if a species needs more than about 12 states.

```
AnimalBrain (chooses state)
 ├─ AnimalSenses   sight cone, hearing, smell with wind
 ├─ AnimalNeeds    hunger, thirst, tiredness, fear
 ├─ AnimalMotor    NavMeshAgent movement
 ├─ AnimalAnimator
 └─ SpeciesData    ScriptableObject with every number
```

| Deer states | Tiger states |
|---|---|
| Idle, Graze, Walk, Drink, Rest | Rest, Patrol, Drink, Investigate |
| Alert → Flee → Recover | Stalk → Charge → Attack → Retreat |

**Noise:** the player or a gun calls `NoiseSystem.Emit(position, radius)`. Only animals in range are told; animals never search for sounds.

**Cost control by distance:**

| Distance | Behaviour | Thinks |
|---|---|---|
| < 60 m | Full | 5 times per second |
| 60–120 m | Full, fewer sight checks | 2 times per second |
| 120–250 m | Simple movement, no senses | Once per 2 s |
| > 250 m | Number in territory data only | n/a |

Thinking is spread across frames. Limit on the baseline phone: **12 full animals**, 20 in total.

NavMesh is baked per tile. A tiger's charge is stopped by fire, water depth and closed doors.

## 8. Tracking

- `Sign` data: type, species, position, direction, time made, individual ID, attributes.
- **Mission trails** are placed by hand, so the story always works.
- **Living trails** are recorded by animals every 1.5 m on soft ground, with a fixed-size list (300 per tile); the oldest are removed first.
- Visible prints come from an object pool, maximum 60, only within 25 m.
- Age is calculated from game time when viewed. Nothing updates every frame.
- Ground softness is read from the painted terrain layer.

## 9. Missions and dialogue

- `MissionDefinition` (data): ID, prerequisites, ordered objectives, checkpoints, results.
- `MissionRunner` (logic): Locked → Available → Active → Completed or Failed.
- Objectives are small reusable types: *Reach, Talk, CollectSigns, Survive, Protect, UseItem, Choose*. A new mission should normally need no new code.
- Objectives **listen for events** ("sign examined") instead of checking every frame.
- `StoryState` holds flags, trust and forest health.
- Dialogue is a node table: line, speaker, choices, conditions, effects. We build this small system rather than add a large tool.

## 10. Inventory and survival

- `ItemDefinition` (data): ID, name key, weight, stack size, category, use effect.
- `Inventory` (pure C#): `TryAdd`, `TryRemove`, `TryMove`. Each returns success or a reason, and never half-completes.
- `SurvivalStats` (pure C#) receives elapsed game time, so "24 hours of hunger" is a unit test, not a day of waiting.
- `GameClock` is the single source of time for light, needs, sign age and animals.

## 11. Saving

| Topic | Design |
|---|---|
| Format | JSON with a `version` number |
| Location | `Application.persistentDataPath/saves/` |
| Slots | 3 manual + 1 autosave |
| Safe writing | Write temporary file → verify → keep old as `.bak` → rename |
| Damage detection | Checksum; if invalid, load `.bak` and tell the player |
| When | Camp, mission checkpoint, app going to background |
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

## 15. Multiplayer (M10)

| Topic | Decision |
|---|---|
| Library | Netcode for GameObjects |
| Model | One player's phone is host and authority; 2–4 players |
| Connection | Unity Relay, so no home-network setup; Lobby for join codes |
| Accounts | Unity Authentication, anonymous first; Google Play Games later |
| Movement | Each player controls their own character; the host checks speed and position limits |
| Animals, missions, items | Decided only by the host; guests send requests |
| Send rate | About 15 updates per second for players, 5–10 for animals |
| Reconnect | Host keeps a guest's place for 5 minutes |

**Why not a dedicated server?** It costs money every month and needs operations skill. Host-based play suits friends in co-op.

**Honest limitation:** "server validation" here means *the host* validates. A dishonest host can cheat. With private sessions and no competition, this is acceptable.

**What single-player code does now to be ready:**
1. Input is separate from movement.
2. Every animal, sign and item has a stable ID.
3. World changes go through methods such as `TryPickUp`, not direct edits.
4. No code assumes there is only one player object, except UI and camera.

We add no network code before M10.

## 16. Backend

| Stage | Needs |
|---|---|
| Release 1 | None. Fully offline |
| M10 | Unity Authentication, Lobby, Relay |
| Optional later | Cloud save |

Free-tier limits must be rechecked before M10. No custom server, no personal data beyond what sign-in requires.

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

- 16 KB memory pages are required by Google Play. Every native plug-in must support them; we check in M1 and before release.
- Large content uses Play Asset Delivery if the base download exceeds Play's limit (recheck the number in M11).
- **The signing key is never in Git.** Keep two backups in separate places. Passwords go in a password manager.
- Builds use one editor menu command, so every build has the same settings and a version number.
- No paid build server; local builds are enough.

## 18. Performance

### Budgets on the baseline phone (Low)

| Item | Target | Limit |
|---|---|---|
| Frame time | 25 ms | 33 ms (30 FPS) |
| Triangles visible | 200k | 300k |
| Batches | 150 | 250 |
| Game memory in total | 1.0 GB | 1.4 GB |
| Texture memory | 300 MB | 450 MB |
| Garbage per frame in play | 0 B | 1 KB |
| Load menu → world | 15 s | 25 s |
| Install size | 700 MB | 1 GB |
| 30-minute session | FPS stays within 10% of start | 15% drop |

Aiming for 25 ms instead of 33 ms leaves room for heat: phones slow down when hot.

### Monitoring

- Development builds show FPS, frame time, memory and animal count.
- Unity Profiler and Frame Debugger over USB; Memory Profiler package at each milestone.
- Every milestone records the same 5-minute walk in `TEST_EXECUTION_REPORT.md`, so slowdowns are found early.
- Adaptive Performance is evaluated in M11.

### Standard techniques

LOD groups (3 levels, then removed), occlusion culling in village and ravine, GPU instancing for vegetation, texture atlases, baked light for village interiors, object pools, and no `Find` or `GetComponent` inside `Update`. Frustum culling is automatic.

## 19. Error handling

- Missing data asset: log an error with its ID, use a visible placeholder and continue.
- Validation tests check for duplicate IDs, missing text keys and missions that cannot be reached.
- Release builds keep a small local log that the player can share. No analytics in Release 1.
