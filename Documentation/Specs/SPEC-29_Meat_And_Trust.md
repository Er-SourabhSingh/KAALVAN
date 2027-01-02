# SPEC-29: Meat and Trust (M04) in its full form

| Status | Stage | Depends on | Approved by / date |
|---|---|---|---|
| In Progress | 4 | SPEC-25, SPEC-28 | The owner asked on 2027-01-02 to go on and complete the game from the handoff, which puts M04 first. They have not yet read this detailed spec |

## 1. Goal
The long shot of the chapter (E12) as real play: climb down a hillside, lie down by a pine, and shoot three ghooral on the other side of a valley with an old single-shot rifle.

## 2. Scope
**In:** a real valley from the measured land, a single-shot Martini-Henry, lying down with a rest, a pine, three ghooral about 200 yards away, failing and trying again, the return to Pali.
**Not in:** a modelled carcass being carried, voices, a new lying-down clip (the pose is calculated).

## 3. Places
The true place is not known, so this one is **R**. It was chosen by searching the height data for a valley of the right width with a clear line across.

| Place | x, z (m) | Note |
|---|---|---|
| Middle of the built land | -300, -350 | must be a multiple of 50 |
| Start | -210, -449 | about 15 m above the pine |
| Pine, the shooting place | -280, -430 | |
| Ghooral grass | -343, -258 | 183 m = 200 yards from the pine, slope about 34° facing the player |

The valley between them is up to 49 m deep. The line of the bullet is at least 7 m above the measured ground.

## 4. The mission

| Step | The player | Fails when |
|---|---|---|
| 1 Down the hill | Follows the guides' directions to the pine | n/a |
| 2 Spot them | Turns the view to the ghooral. Doing it before the guide points is the optional aim | n/a |
| 3 The shots | Lies down, aims, fires, loads, three times | Cartridges are used up, or a person is shot: again from the pine |
| 4 Return | Goes into the yard of Pali, hears the story grow, talks to the headman | n/a |

## 5. Requirements

| ID | Requirement | Acceptance criteria |
|---|---|---|
| R-29.01 | A mission may have parts in different places. The save file keeps the part | Test; StoryCheck plays both parts |
| R-29.02 | The Martini-Henry holds one cartridge. Loading takes about 3 s, longer when afraid | Test: a second shot without loading is impossible |
| R-29.03 | Black powder: a thick cloud hides the target for 1 to 2 s | Picture; owner judges |
| R-29.04 | Lying down is offered at the pine. The rest makes the sights much steadier. Pushing the stick stands up | StoryCheck; test of the sway |
| R-29.05 | No tree, rock or ground is in the line from the pine to the ghooral | StoryCheck: a ray from the lying eye to the heart of each ghooral |
| R-29.06 | After a far shot the ghooral run a short way and stand again. They cannot tell where it came from | StoryCheck: they stay within reach after the first shot |
| R-29.07 | Eight cartridges. When they are used up the mission goes on from the pine. This replaces R-28.08 | Played by hand; not in StoryCheck |
| R-29.08 | D-18 holds: head or heart kills, another hit wounds, the next hit ends it | Existing tests |
| R-29.09 | 30 FPS on the test phones | Blocked until measured |

## 6. Starting values
Lying eye 0.34 m above the ground. View over the sights 4.5° (7° was tried first: the animal was too small) instead of 19°. Sway times 0.22. Short flight 14 m.

## 7. Differences from the chapter (label F)
- The player may need more than three shots; Corbett did not.
- The guides wait beside the pine.

## 8. Change history

| Date | Change | Approved |
|---|---|---|
| 2027-01-02 | First version | See above |
