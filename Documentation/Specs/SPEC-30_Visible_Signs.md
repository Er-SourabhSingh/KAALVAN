# SPEC-30: Visible signs (M05, M09, M10)

| Status | Stage | Depends on | Approved by / date |
|---|---|---|---|
| In Progress | 4 | SPEC-28 | The handoff names this as the next shared step, and the owner asked on 2027-01-02 to go on with it. They have not yet read this detailed spec |

## 1. Goal
What the player looks at lies on the ground. Today every "Look" step is only words.

## 2. Scope
**In:** tracks, drag mark, blood, torn leaves, a broken branch, cloth, a string of beads, hair on a thorn bush, pressed nettles; putting the signs of M05 in order.
**Not in this spec:** the calf, bungalow and lantern of M09, the pool and the 30-foot rock of M10. Each needs its own spec. Blood trails in free roaming can use the same signs later.

## 3. How they are made
All signs are calculated in the game, with no downloaded files and no licence to check.

- **Flat signs** (tracks, drag mark, blood, pressed plants) are small meshes that follow the ground a few millimetres above it. They share one picture atlas that is drawn once at the start.
- **Solid signs** (cloth, beads, branch, leaves, hair) are small meshes.
- One material for all flat signs, so that they cost little on a phone with 4 GB.

## 4. Signs of each mission

| Mission | Step | What lies there |
|---|---|---|
| M05 | Broken branch | A snapped oak branch with a pale break, torn leaves |
| M05 | Stone below the oak | A stone with a dark, dry stain |
| M05 | Soft earth | Bare earth with one clear print of the tigress, and a line of weaker ones |
| M05 | Stones | Flattened grass where she lay |
| M05 | Into the ravine | Drag mark that ends; then only her tracks |
| M05 | Bottom | A folded piece of dark cloth |
| M09 | Beside the calf | Leopard tracks: small and round |
| M09 | Spring | Old tracks of a large male in mud, with soft edges |
| M10 | Oak | A little blood, a torn string of blue beads |
| M10 | Trail | Long hair on a blackthorn; drops of blood |
| M10 | Downhill | Nettles pressed flat |
| M10 | Pool | Her fresh, wet tracks at the edge |

## 5. Requirements

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-30.01 | At every step of section 4 the sign can be seen from where "LOOK" is offered | StoryCheck takes a picture of each; owner judges. His own body hid the signs, so after "LOOK" the view bends down to the sign for about 4 s and comes back |
| R-30.02 | No plant or rock covers a sign, and no sign floats or sinks | StoryCheck: every corner of a flat sign is 0 to 2 cm above the ground, and no tree or rock stands on it. Grass and small plants are taken away round it |
| R-30.03 | Tracks show no claws, four toes and one pad. Left and right prints differ | Picture |
| R-30.04 | The three cats differ in size: leopard, tigress, male tiger | Test on the sizes |
| R-30.05 | No body, and no part of one, is ever shown. Blood is small and dark | Owner judges |
| R-30.06 | In M05, after the last sign, the player puts the signs in order. A wrong choice gives a hint and never fails the mission | Test of the order; StoryCheck plays one wrong and the right order |
| R-30.07 | The order survives saving: going on starts the ordering again, not the search | Test |
| R-30.08 | All signs of a mission together use at most 5,000 triangles and one 512 × 512 atlas | Count in StoryCheck |
| R-30.09 | 30 FPS on the test phones | Blocked until measured |

## 6. Starting values

| Print | Width of the front foot | Step length |
|---|---|---|
| Leopard | 8 cm | 0.9 m |
| Tigress | 13 cm | 1.3 m |
| Male tiger | 16 cm | 1.5 m |

These come from general knowledge, not from a source in HISTORICAL_RESEARCH. They must be checked against a field guide before release.

Order in M05: she lies in wait at the stones, comes over the soft earth, the branch breaks, the stone is stained, the drag mark, the cloth at the bottom.

## 7. Decided while building
M05 had five signs and MISSION_DESIGN asks for six, so a stained stone below the oak was added. The owner may still change this.

## 8. Change history

| Date | Change | Approved |
|---|---|---|
| 2027-01-02 | First version | See above |
| 2027-01-02 | Sixth sign in M05; the view bends down to a sign | See above |
