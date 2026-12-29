# Asset Inventory

**No asset has been downloaded.** "Candidate" means a place to look, not an approved choice.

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

Need: **R** required, **O** optional. Every item is planned as **free**; exceptions are marked. Impact = effect on phone performance.

### Characters and animals

| Item | Need | First source | Impact | Budget (LOD0) | If unavailable |
|---|---|---|---|---|---|
| Arjun, Meera | R | MakeHuman or Mixamo + Blender clothes | High | 12k triangles, 1024 texture ×2 | One body, two outfits |
| 6 main NPCs | R (M8) | Same base bodies | Medium | 6k each | Reuse with other clothes and hair |
| Villagers | O | Same | Medium | 3k each | Fewer people |
| Chital deer | R (M5) | Asset Store, Sketchfab | Medium | 5k | Any deer, retextured |
| **Bengal tiger** | R (M5) | **No accepted source yet** | Medium | 9k | See section 4 |
| Boar, langur, leopard | O | Same | Medium | 5k | Leave out |

### Animations

| Item | Need | Source | Impact | Replacement |
|---|---|---|---|---|
| Human: idle, walk, jog, run, jump, crouch, land | R | Mixamo | Low | Quaternius CC0 library |
| Human: interact, kneel, aim, drink, hurt | R | Mixamo | Low | One generic "use" |
| Deer: idle, graze, walk, run, alert | R | With model | Low | Animate in Blender |
| Tiger: idle, walk, run, stalk, attack, rest | R | With model | Low | Walk slowed for stalk |
| Tiger limp | R (M8) | Blender edit of walk | Low | Show through prints and sound |

### Environment

| Item | Need | Source | Impact | Budget | Replacement |
|---|---|---|---|---|---|
| Trees: sal, oak, pine (2–3 each) | R | Asset Store; Blender | **Very high** | 4k / 1.5k / 400 / billboard | Similar broadleaf trees |
| Grass, ferns, bushes (6) | R | Asset Store, Poly Haven | **Very high** | 50–300 | Fewer types |
| Rocks (6), cliffs (3) | R | Poly Haven, reduced | Medium | 300–2k | Rotate and scale fewer |
| Terrain textures (max 6 in a tile) | R | Poly Haven | Medium | 1024 | ambientCG |
| River water shader | R | Own shader | High | n/a | Flat animated texture |
| Sky | R | Poly Haven, own gradient | Low | 1024–2048 | Unity sky |
| Village kit (~15 parts) | R (M8) | Own, in Blender | Medium | 200–1k each | Free rural kit |
| Ranger post | R | Village kit | Low | 3k | Village house |
| Props (~25): pot, fire, fence, tent, trap | R | Poly Haven, own | Low | 100–800 | Reduce number |

### Equipment

| Item | Need | Source | Impact | Replacement |
|---|---|---|---|---|
| Torch, canteen, knife, binoculars, camera, rope | R | Poly Haven, Sketchfab | Low | Icon only |
| Bolt-action rifle (generic, no brand) | R | Sketchfab, own | Low | Simple own model |
| Dart gun | R (M8) | Edited rifle | Low | Same model, other colour |

### Audio

| Item | Need | Source | Impact | Replacement |
|---|---|---|---|---|
| Forest day and night, wind, river, rain | R | Freesound CC0 | Low | Own recordings |
| Footsteps ×4 surfaces | R | Freesound, Kenney | Low | 2 surfaces |
| Tiger growl, roar, moan | R | Freesound CC0/CC-BY | Low | Edited big-cat sounds |
| Chital alarm, langur call, birds | R | Freesound; field archives are often NC | Low | Similar species |
| Rifle, dart, fire, UI | R | Freesound, Kenney | Low | n/a |
| Music: menu, tension, calm, 3 endings | O | CC0/CC-BY composers | Low | Ambience only |

### UI

| Item | Need | Source | Impact | Replacement |
|---|---|---|---|---|
| Icons (~50) | R | Kenney, own | Low | Text labels |
| Paper textures, frames | R | Own | Low | Flat colour |
| Fonts | R | Google Fonts | Low | TextMeshPro default |

## 4. The tiger problem

The tiger is the centre of the game. A first search on 29 December 2026 found **no free tiger that is realistic, rigged, fully animated and clearly licensed**. Most were paid, with examples around US$12–40. One free "CC-BY" file came from a reupload-style page with unclear origin, so it is not accepted under rule 6.

Plan:
1. M5 logic is built with a placeholder animal. **AI work is not blocked.**
2. Spend at most 8 hours on a careful search of Sketchfab and the Asset Store.
3. If nothing passes, the owner decides Q-06: buy (needs approval), learn to make one (roughly 60–100 hours for a beginner), or choose a simpler art style.

## 5. Asset Register

| ID | Asset | Author | URL | Licence | Checked on | Credit text | Used in |
|---|---|---|---|---|---|---|---|
| *(none yet)* | | | | | | | |

The in-game Credits screen is made from this table.
