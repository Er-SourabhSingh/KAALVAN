# Asset Inventory

Everything taken from outside is listed in section 5. "First source" in the tables means a place to look, not an approved choice. Planned sounds are listed in `AUDIO_ASSET_INVENTORY.md`.

## 1. Rules

1. Nothing enters the project without a completed row in the Asset Register (section 5).
2. Accepted licences: **CC0**, **CC-BY** (credit needed), **OFL** (fonts), **Unity Asset Store EULA**, and the Mixamo terms.
3. Rejected: **NC** (non-commercial), **ND** (no changes), "editorial only", "personal use", unknown, or ripped from other games.
4. **CC-BY-SA** needs the owner's approval first, because it can affect how we share the work.
5. Check the *individual asset's* page. Sites such as Sketchfab and Freesound have a different licence on each item.
6. **Check who made it.** Free files are sometimes re-uploads by someone without the rights. If the original author cannot be found, reject it.
7. Save a dated copy of the licence page in `ThirdParty/<asset>/LICENSE.txt`.
8. Asset Store and Mixamo source files must not go into a *public* repository. Keep the Git repository private.
9. AI-generated assets: not used without owner approval; Google Play and store disclosure rules must be checked.

## 2. Sources

| Source | Good for | Licence | Checked? |
|---|---|---|---|
| [Poly Haven](https://polyhaven.com/license) | Ground, bark and rock textures, skies, some models | CC0 | Yes, official page, 29 Dec 2026 |
| ambientCG | Textures | Believed CC0 | **No** |
| [Mixamo](https://community.adobe.com/questions-696/mixamo-faq-licensing-royalties-ownership-eula-and-tos-589400) | Human animation and characters | Royalty-free in games; raw files may not be redistributed | Partly: Adobe community posts, not the legal page |
| Unity Asset Store (free) | Trees, terrain, props | Asset Store EULA; check each | **No** |
| Quaternius | Stylised animals; useful as placeholders | CC0 ([one pack](https://quaternius.itch.io/lowpoly-animated-animals) confirmed: cow, horse, llama, pig, pug; no deer) | Partly |
| Sketchfab | Animals, props | Per item | Per item |
| Freesound | Wildlife and nature sound | Per item; many are NC | Per item |
| Kenney | UI icons, placeholders | Believed CC0 | **No** |
| Google Fonts | Noto Sans, handwriting | Mostly OFL | **No** |
| Blender | Making and editing models | Free tool | n/a |
| MakeHuman | Base human bodies | Exported models believed CC0 | **No** |

## 3. Required assets

Stage = roadmap stage. Everything is planned as free or self-made, except where marked.

### People and animals

| Asset | Stage | First source | If unavailable |
|---|---|---|---|
| Corbett, body and clothes | 1 | MakeHuman, own clothes in Blender | Mixamo body with own clothes |
| Village man and woman, 5 heads, 4 outfits | 2–4 | Same | Fewer variations |
| Tahsildar, companion, headman, silent woman | 2–5 | Same with own face | Reuse faces |
| **Tigress** | 2 | Own, in Blender (D-22) | Simpler style |
| Barking deer | 1 | Not needed | Own model and own bark, made by script (`kakar.py`, `KakarVoice.cs`), done 2026-12-30 |
| Ghooral | 5 | Own | Edited goat |
| Leopard | 4 | Shares the tiger skeleton | Tracks only |
| Sambar, wild pig, bear, langur, rhesus | 6 | Per item | Sound and signs only |
| Kalij, vulture, small birds | 2–6 | Own, simple | Sound only |
| Cow, calf, goat, dog, pony | 4 | Quaternius as placeholders | Fewer |

### Animation

| Asset | Stage | Source |
|---|---|---|
| Walk, run, crouch, kneel, climb, aim | 1–2 | Mixamo; own corrections |
| Loading each rifle | 2 | Own |
| Drum, rope, sickle, carrying | 2–5 | Own |
| Tigress set (list in wildlife database) | 2 | With the model, or own |

### Land and buildings

| Asset | Stage | Source |
|---|---|---|
| Banj oak (3), rhododendron, chir pine (3), deodar | 1–4 | Own in Blender from real photographs; Asset Store |
| Fern, bracken, ringal, nettle, blackthorn, grass | 1–2 | Own cards from own photographs |
| Rocks, ground and bark textures | 1 | Poly Haven (CC0) |
| Village house kit, fort, temples, bungalow | 4–5 | Own in Blender |
| Water | 2 | Own simple shader |

### Equipment and props

| Asset | Stage | Source |
|---|---|---|
| .500 double, shotgun, cartridges | 2 | Own model from reference photographs |
| Martini-Henry | 5 | Own; check Sketchfab |
| .275 Rigby | 5 | Own |
| Drums, pots, torches, sickle, beads, lantern, camp kit | 2–5 | Own, Poly Haven |
| Machan parts | 6 | Own |

### Interface

| Asset | Stage | Source |
|---|---|---|
| Paper, pencil icons, animal sketches | 1–6 | Own |
| Fonts with Latin and Devanagari | 1 | Google Fonts (check OFL) |

## 4. The tiger problem

The search on 29 December 2026 found **no free tiger that is realistic, rigged, fully animated and clearly licensed**. Paid ones were seen at about US$12–40. One free "CC-BY" file and one free white tiger had unclear origin or licence, so they are not accepted.

| Way | Cost | Time |
|---|---|---|
| **Make it in Blender (chosen, D-22)** | Free | 80–150 h, uncertain result |
| Buy one with suitable animation | About US$40 | Rejected by the owner |
| Simpler painted style for the whole game | Free | Fallback if ours does not look right |

**Order of work:** skeleton and walk first, in grey. If the walk looks alive, add the body, then fur texture. The owner judges after each step. References: photographs with usable rights, never traced from a paid model.

## 5. Asset Register

| ID | Asset | Author | URL | Licence | Checked on | Credit text | Used in |
|---|---|---|---|---|---|---|---|
| AST-001 | Ground heights, 5 × 5 km | Mapzen / AWS Terrain Tiles and its data providers | [Registry](https://registry.opendata.aws/terrain-tiles/) | Open data, attribution; **read the full source list before release** | 2026-12-29 | To be copied from the source list | `Maps/` |
| AST-002 | Village positions | OpenStreetMap contributors | [Copyright](https://www.openstreetmap.org/copyright) | ODbL, attribution | 2026-12-29 | © OpenStreetMap contributors | `Maps/` |
| AST-003 | forest_leaves_03 | Rob Tuytel, Dimitrios Savva | [Poly Haven](https://polyhaven.com/a/forest_leaves_03) | [CC0](https://polyhaven.com/license) | 2026-12-29 | Not required; we thank Poly Haven and the author | Gorge ground, leaf litter |
| AST-004 | withered_grass | Charlotte Baglioni | [Poly Haven](https://polyhaven.com/a/withered_grass) | [CC0](https://polyhaven.com/license) | 2026-12-29 | Not required; we thank Poly Haven and the author | Gorge ground, dry grass |
| AST-005 | mossy_rock | Rob Tuytel | [Poly Haven](https://polyhaven.com/a/mossy_rock) | [CC0](https://polyhaven.com/license) | 2026-12-29 | Not required; we thank Poly Haven and the author | Gorge ground, rock; clouds in the sky |
| AST-006 | brown_mud_leaves_01 | Rob Tuytel | [Poly Haven](https://polyhaven.com/a/brown_mud_leaves_01) | [CC0](https://polyhaven.com/license) | 2026-12-29 | Not required; we thank Poly Haven and the author | Gorge ground, soil |
| AST-007 | jolcham_oak_bark_01 | Charlotte Baglioni | [Poly Haven](https://polyhaven.com/a/jolcham_oak_bark_01) | [CC0](https://polyhaven.com/license) | 2026-12-29 | Not required; we thank Poly Haven and the author | Oak bark |
| AST-008 | pine_bark | Dimitrios Savva | [Poly Haven](https://polyhaven.com/a/pine_bark) | [CC0](https://polyhaven.com/license) | 2026-12-29 | Not required; we thank Poly Haven and the author | Pine bark |
| AST-009 | fern_02 | Rob Tuytel, Rico Cilliers | [Poly Haven](https://polyhaven.com/a/fern_02) | [CC0](https://polyhaven.com/license) | 2026-12-29 | Not required; we thank Poly Haven and the author | Ferns. A look-alike, not a confirmed Himalayan species |
| AST-010 | boulder_01 | Rico Cilliers | [Poly Haven](https://polyhaven.com/a/boulder_01) | [CC0](https://polyhaven.com/license) | 2026-12-29 | Not required; we thank Poly Haven and the author | Boulders |
| AST-011 | rock_moss_set_01 | Kless Gyzen | [Poly Haven](https://polyhaven.com/a/rock_moss_set_01) | [CC0](https://polyhaven.com/license) | 2026-12-29 | Not required; we thank Poly Haven and the author | Mossy rocks |
| AST-012 | rock_07 | Jenelle van Heerden | [Poly Haven](https://polyhaven.com/a/rock_07) | [CC0](https://polyhaven.com/license) | 2026-12-29 | Not required; we thank Poly Haven and the author | Stones |
| AST-013 | dry_branches_medium_01 | Rico Cilliers | [Poly Haven](https://polyhaven.com/a/dry_branches_medium_01) | [CC0](https://polyhaven.com/license) | 2026-12-29 | Not required; we thank Poly Haven and the author | Dead branches |
| AST-014 | MPFB 2.0.18, human body generator for Blender (tool), and the body it makes | MakeHuman Community | [Blender extensions](https://extensions.blender.org/add-ons/mpfb/) | Tool GPL-3.0 (not shipped in the game); bodies and core assets [CC0](https://static.makehumancommunity.org/about/license.html) | 2026-12-30 | Not required; we thank the MakeHuman Community | Corbett: head, hands, knees, skeleton |
| AST-015 | MakeHuman system assets, CC0 pack: skin middleage_caucasian_male, hair short04, eyebrow012, eyelashes01, low-poly eyes with blue_eye | Data Collection AB, Joel Palmius, Jonas Hauquier | [MakeHuman](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) | CC0, also stated inside the files | 2026-12-30 | Not required; we thank the MakeHuman Community | Corbett: skin, hair, eyes |
| AST-029 | Same CC0 pack: skins young, middleage and old asian (male, female), hair short01 and short02, eyebrow001, brown_eye | As AST-015 | [MakeHuman](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) | CC0 | 2026-12-30 | Not required; we thank the MakeHuman Community | Village people and Tahsildar (SPEC-21) |
| AST-030 | castle_wall_slates (1k) | Rob Tuytel | [Poly Haven](https://polyhaven.com/a/castle_wall_slates) | [CC0](https://polyhaven.com/license) | 2026-12-31 | Not required; we thank Poly Haven and the author | House and field walls |
| AST-031 | weathered_planks (1k) | Dario Barresi, Dimitrios Savva | [Poly Haven](https://polyhaven.com/a/weathered_planks) | [CC0](https://polyhaven.com/license) | 2026-12-31 | Not required; we thank Poly Haven and the author | Doors, beams, window frames |
| AST-032 | stone_pathway (1k) | Amal Kumar | [Poly Haven](https://polyhaven.com/a/stone_pathway) | [CC0](https://polyhaven.com/license) | 2026-12-31 | Not required; we thank Poly Haven and the author | Paving of the yards |
| AST-033 | clay_plaster (1k) | Amal Kumar | [Poly Haven](https://polyhaven.com/a/clay_plaster) | [CC0](https://polyhaven.com/license) | 2026-12-31 | Not required; we thank Poly Haven and the author | Rooms, pots |
| AST-016 | strong-wind-and-trees-1 | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/strong-wind-and-trees-1-s1450.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Wind bed |
| AST-017 | mountain-stream-1 | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/mountain-stream-1-s2754.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Stream |
| AST-018 | cicadas | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/cicadas-s3002.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Insects of the afternoon |
| AST-019 | feet-in-leaves-2 | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/feet-in-leaves-2-s2889.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Steps on leaves |
| AST-020 | steps-on-the-twigs | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/steps-on-the-twigs-s1301.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Breaking twigs |
| AST-021 | man-breathing | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/man-breathing-s2195.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Calm breath |
| AST-022 | breathless-man | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/breathless-man-s1103.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Hard breath |
| AST-023 | cat-complaining | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/cat-complaining-s0658.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Tigress growls: a house cat, slowed to 46% and reworked |
| AST-024 | cat-roar-1, cat-roar-3 | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/cat-roar-1-s1881.html), [BigSoundBank](https://bigsoundbank.com/cat-roar-3-s1883.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Tigress roars: a house cat, slowed and reworked |
| AST-025 | shot-of-winchester-magnum-xtr | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/shot-of-winchester-magnum-xtr-s0397.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Rifle shot, with an added low tone and echo |
| AST-026 | rifle-shot-1, rifle-shot-2 | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/rifle-shot-1-s2853.html), [BigSoundBank](https://bigsoundbank.com/rifle-shot-2-s2854.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Shotgun and far shots |
| AST-027 | bass-tom-3 | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/bass-tom-3-s2340.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-30 | Not required; thanked in the game | Drums of the beat |
| AST-028 | Fantozzi's Footsteps (Grass/Sand & Stone) | Fantozzi, page on OpenGameArt | [OpenGameArt](https://opengameart.org/content/fantozzis-footsteps-grasssand-stone) | CC0, stated on the page | 2026-12-30 | Not required; thanked in the game | Steps on soil and rock |
| AST-034 | bleating-goat-1, bleating-goat-2, goat-1 | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/bleating-goat-1-s0279.html), [BigSoundBank](https://bigsoundbank.com/bleating-goat-2-s0280.html), [BigSoundBank](https://bigsoundbank.com/goat-1-s1380.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-31 | Not required; thanked in the game | Goats |
| AST-035 | annoyed-hen, hens-worried | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/annoyed-hen-s0453.html), [BigSoundBank](https://bigsoundbank.com/hens-worried-s1039.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-31 | Not required; thanked in the game | Hens |
| AST-036 | cock-song-1, cock-song-2 | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/cock-song-1-s0440.html), [BigSoundBank](https://bigsoundbank.com/cock-song-2-s0441.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-31 | Not required; thanked in the game | Cock |
| AST-037 | barking-dog-2 | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/barking-dog-2-s2954.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-31 | Not required; thanked in the game | Dog |
| AST-038 | cow-moos-2, cow-moos-3, cow-moos-4 | Joseph Sardin | [BigSoundBank](https://bigsoundbank.com/cow-moos-2-s2382.html), [BigSoundBank](https://bigsoundbank.com/cow-moos-3-s2383.html), [BigSoundBank](https://bigsoundbank.com/cow-moos-4-s2384.html) | [CC0](https://bigsoundbank.com/licenses.html), stated on the page of each sound | 2026-12-31 | Not required; thanked in the game | Cows; the buffalo is a cow, slowed |

Made by us with scripts, no licence needed: Corbett's clothes, hat, moustache and movements, clothes and movements of the village people, the guns (double rifle, shotgun, Martini-Henry), button pictures, app icon (from our own tigress), cow, goats, buffalo, dog, hens, ghooral, kakar, tigress, the signs on the ground (tracks, blood, cloth, beads, thorn bush, nettles; calculated in the game), banj oak, chir pine, grass, heartbeat sound.

The in-game Credits screen is made from this table.
