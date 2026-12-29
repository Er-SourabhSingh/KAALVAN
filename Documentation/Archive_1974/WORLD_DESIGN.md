# World Design

## 1. Region 1: Kaalvan Valley, Kumaon

A fictional valley in the Himalayan foothills in winter: sal forest low down, oak and pine above, a cold river between. Place names are invented and need a final check against real places.

- **Full size (long-term target, D-03):** 2 × 2 km, 16 tiles of 500 × 500 m. The origin (0,0) is the south-west corner.
- **Height:** from 600 m (river exit) to 1,100 m (north ridge).
- **Borders:** cliffs north, ravine wall east, dense thorn and the forest road south, steep ridge west. A visible reason first, then a warning message, then a soft turn-back.

### Tile map (north is up)

| | A (west) | B | C | D (east) |
|---|---|---|---|---|
| **4** | Cliffs | Pine ridge, lookout | **Cave**, high ridge | Shrine, waterfall |
| **3** | Old quarry | **Oak forest** | **Banjkhet village**, terraces | Abandoned hamlet |
| **2** | Tall grassland | **River meadow** | **Ranger post**, sal edge | The Ravine |
| **1** | Forest road, gate | Deep sal forest | Rope bridge, lower river | Timber depot |

### Build stages

| Stage | Tiles | Used for |
|---|---|---|
| Two-day prototype | 300 × 300 m, simple shapes | SPEC-00 |
| Prototype | C2 | M4–M7 |
| First playable | C2, C3, B2, B3 (1 × 1 km) | M8, Chapter 1 and most of 2 |
| Full region | All 16 | Release 1, Chapters 2–6 |

Full-region tiles are built only after the first playable passes its player test (GDD §20). If time is short, A1, A3, A4 and D3 are cut or simplified first.

## 2. Forest layout

| Zone | Tiles | Look | Play purpose |
|---|---|---|---|
| Sal forest | B1, C1, C2 | Tall straight trunks, open floor | Learning to track; medium visibility |
| Oak forest | B3 | Twisted trunks, moss, dark | Tension; short visibility |
| Pine ridge | B4, C4 | Open, windy, needle floor | Views; scent carries far; few prints |
| Grassland | A2, B2 | Grass 1–1.5 m high | Deer herds; ambush risk |
| Ravine | D2 | Rock, shadow, water noise | Danger; hearing is unreliable |

Rule: the player should see something interesting (landmark, sign, animal, light) at least every 60–90 seconds of walking.

## 3. Banjkhet village (C3)

About 12 houses on three terraces, of which 4 can be entered. The river path is to the east, the forest edge to the west.

- **Upper terrace:** Pradhan's house, small temple.
- **Middle terrace:** courtyard with a large tree (meeting place), Kamla's house, store.
- **Lower terrace:** cattle sheds, fields, Gopal's house.
- **West edge:** thorn fence and four fire points used in mission 1.3.

Stone walls and slate roofs with painted wooden doors, based on traditional Kumaoni building. A small modular kit (about 15 pieces) builds every house.

## 4. River system

The Sarna river enters at D4 (waterfall), then flows D3 → C3 (east edge) → C2 (west side) → B2 → B1.

- Crossings: two fords in C2 and B2, stepping stones in C3, a rope bridge in the south.
- Depth: ankle water is walkable and slows the player. Deep water has blocked banks; **no swimming in Release 1**.
- Wet mud banks are the best places for footprints. This naturally leads players to water, as in real tracking.

## 5. Mountain terrain

Slopes above 45° cannot be walked. Marked ledges allow short climbs in fixed places. Three height bands (valley, slope, ridge) give clear orientation. The north ridge is visible from almost everywhere and acts as a natural compass.

## 6. Camps

| Camp | Tile | Unlock |
|---|---|---|
| Ranger post (main base) | C2 | Start |
| Meadow camp | B2 | Mission 1.2 |
| Oak hollow | B3 | Chapter 2 |
| Ridge lookout | B4 | Chapter 3 |
| Ravine shelter | D2 | Chapter 5 |

Camps allow save, sleep, cooking and storage. Fast travel between unlocked camps costs game time and is blocked during danger.

## 7. Wildlife territories

| Animal | Area | Routine |
|---|---|---|
| Chital herd 1 (6–8) | C2 ↔ B2 | Meadow at dawn and dusk; shade at noon |
| Chital herd 2 (5–6) | B1, A2 | Same |
| Kaali Rekha | B3, C3 edge, C4, D2 | Night and twilight; follows deer |
| Second tiger (male) | A2, B1 | Avoids people; false lead in Ch. 2 |
| Boar | C3 fields | Night |
| Langur | B3, C2 | Day; alarm calls |

Territories are data shapes placed on the map, not fixed spawn points. The region total can exceed the active limit in the architecture (§7) because distant animals are only numbers.

## 8. Mission locations

| Mission | Place |
|---|---|
| 1.1 | Forest road entry → ranger post → meadow edge, C2 |
| 1.2 | River path between C2 and C3 |
| 1.3 | West edge of Banjkhet, C3 |
| 2.1–2.3 | C3 pasture, B3 machan tree, B3 oak grove |
| 3.1–3.3 | C3, D3 hamlet, B1 |
| 4.1–4.3 | C1, D1 depot |
| 5.1–5.3 | D2 ravine |
| 6.1–6.3 | A1 gate, C4 cave |

## 9. Hidden places

One minor discovery per tile and one major per four tiles. Examples: a hunters' cave with old carvings, an abandoned machan with a diary, a spring with rare birds, Daju's hidden rifle, a trap store under the quarry.

Rewards are journal pages, evidence, useful tools or views; never "+10 coins".

## 10. Navigation

- **Landmarks first:** ridge, waterfall, temple flag, rope bridge, giant oak.
- Paper map that fills in as the player explores.
- Compass strip on the HUD. Mission markers show an **area**, not an exact point.
- Ranger-painted stones mark main paths.
- An optional accessibility setting gives exact markers.

## 11. Environmental storytelling

| Place | What it tells without words |
|---|---|
| River path | Broken water pot, one sandal: sudden attack |
| D3 hamlet | Meals left on tables: people fled |
| Quarry | New chain on an old store: someone is using it |
| Depot edge | Stumps older than the permit: illegal cutting |
| Cave | Small bones, two small bed hollows: cubs |

## 12. Future regions (ideas only; no work planned)

| Region | Idea | New challenge |
|---|---|---|
| River Wilderness | Wetlands and boats | Water travel, crocodiles |
| Mountain Frontier | Snow and high passes | Cold, snow leopard |
| Forgotten Reserve | Overgrown old estate | Legacy of trophy hunting |

Each would be a separate download, considered only after Release 1.
