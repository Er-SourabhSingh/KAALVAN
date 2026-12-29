# Art Direction

Defines the look for Phase 2 (visual prototyping). No images or assets exist yet. Concept images must always be labelled "concept" and never presented as game screenshots.

## 1. Look: grounded realism (D-10)

Real proportions, real light, limited detail. On a phone screen, **light, fog, colour and animal movement** create realism more than polygon count.

Three words: **quiet, cold, watchful.**

## 2. Colour

| Use | Colour | Hex |
|---|---|---|
| Forest shadow | Deep green-black | `#1C2620` |
| Foliage | Dry olive | `#5C6B42` |
| Winter grass | Straw | `#B59F6B` |
| Mist | Cool grey-blue | `#A9B7BC` |
| Stone and slate | Grey-brown | `#75706A` |
| Fire, safety, homes | Warm amber | `#E0953A` |
| Tiger | Burnt orange | `#C4672B` |
| Danger (UI only) | Brick red | `#B23A2E` |

**Rule:** strong orange appears only for fire, village light and tigers. The player's eye learns that orange matters.

## 3. Light by time

| Time | Mood |
|---|---|
| Dawn | Blue mist, long soft light |
| Day | Pale sun, clear depth |
| Dusk | Amber and long shadows |
| Night | Blue moonlight; dark but always readable on a phone outdoors |

## 4. Characters

- Practical 1970s field clothes: wool sweater, canvas jacket, strong shoes, cloth scarf.
- Each character is recognisable by **silhouette** at 30 m: Arjun by shawl and long rifle bag, Meera by medical satchel and short jacket.
- No fantasy armour, no modern tactical gear.

## 5. Animals

- Correct anatomy and gait matter more than fur detail. Fur is painted texture, not strands.
- Kaali Rekha: lean, dark shoulder stripe, limps on the left front paw.
- Never cute, never monstrous.

## 6. Environment

- Forest built in layers: ground, low plants, trunks, canopy, fog. Fog hides distance and helps performance.
- Village: stone, slate, carved and painted wood, smoke, drying crops.
- Few models, reused with rotation, scale and tint.

## 7. UI look

Field notebook: paper texture, ink lines, stamps. Inside gameplay the HUD is thin and white with a dark outline. Details: `UI_UX_DESIGN.md`.

## 8. Consistency rules for free assets

Free assets come from many artists and can look mismatched. Before an asset is accepted:
1. Scale checked against a 1.75 m reference person.
2. Colours adjusted towards the palette.
3. Texture density matches: 256–512 pixels per metre for the world.
4. The same simple URP material setup.
5. Viewed next to existing assets **on a phone**.

## 9. Phase 2 deliverables

| # | Item | Form |
|---|---|---|
| V-01 | Mood board of licensed or public-domain references | Image board with sources |
| V-02 | Main menu, HUD, inventory, mission, character screens | Clickable or static wireframes |
| V-03 | Arjun and Meera | Reference sheet |
| V-04 | Chital and tiger | Reference sheet with size chart |
| V-05 | Forest | 50 × 50 m Unity "beauty corner" at dawn |
| V-06 | Village | One finished house and courtyard |

V-05 is the most important: it proves the look **and** the speed on a phone. It needs Unity, so it follows M1 and becomes the start of M4.
