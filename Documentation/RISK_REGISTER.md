# Risk Register

P = probability, I = impact (1 low to 5 high). Score = P × I. Reviewed at the end of every milestone.

## Overall feasibility

For one beginner at zero cost, the **complete** brief (four regions, realistic graphics, story and online co-op) is not realistic as a first release. A **single, dense region with a finished story and offline play** is difficult but possible over a long period. The plan is built so that stopping after M8 still leaves a small complete game.

## Risks

| ID | Risk | P | I | Score | Mitigation | Warning sign |
|---|---|---|---|---|---|---|
| RSK-01 | **Scope too large** | 5 | 5 | 25 | One region; "Not in Release 1" list; go/no-go gates; new ideas go to a backlog | A milestone passes 150% of its estimate |
| RSK-02 | **Motivation or time runs out** | 4 | 5 | 20 | Playable result every milestone; small tasks; honest dates | Two weeks without progress |
| RSK-03 | **Too slow on phones**, especially forest and grass | 4 | 5 | 20 | Budgets from day one; phone test every milestone; M4 beauty corner decides density | Over 28 ms in an empty forest |
| RSK-04 | **No realistic free tiger** | 4 | 4 | 16 | Placeholder first; 8-hour search; owner decision Q-06 | Search ends without result |
| RSK-05 | Multiplayer much harder than expected | 4 | 4 | 16 | After release (D-04); 2–4 players; host authority; network-ready structure | Prototype not stable in 40 hours |
| RSK-06 | PC too weak for Unity (i5-8350U, UHD 620, about 11 of 16 GB RAM in use) | 4 | 4 | 16 | Close other apps; judge visuals on the phone; small scenes; low editor quality | Import or Play takes minutes |
| RSK-07 | Phone heats up and slows down | 4 | 3 | 12 | 25 ms target; 30 FPS cap; 30-minute test | FPS falls after 10 minutes |
| RSK-08 | Asset licence problem | 3 | 4 | 12 | Register, saved licence, origin check | An asset with no row |
| RSK-09 | Bugs in new Unity 6.7 | 3 | 4 | 12 | M1 build test; fallback to 6.3; update only between milestones | Crash without our code |
| RSK-10 | Mixed free assets look inconsistent | 4 | 3 | 12 | Art rules; colour correction; few sources | Beauty corner looks patched together |
| RSK-11 | Wildlife feels stupid or unfair | 3 | 4 | 12 | Two species first; debug view of senses; player tests | Testers say "it cheated" |
| RSK-12 | Save lost or damaged | 2 | 5 | 10 | Safe write, backup, checksum, version upgrades, tests | Any failed save test |
| RSK-13 | Game title conflict | 3 | 3 | 9 | Search before going public; "Kaalvan" as alternative | Similar store listing |
| RSK-14 | Code written by AI is not understood by the owner | 4 | 3 | 12 | Small tasks; plain explanations; owner explains each system back before closing | Owner cannot find where to change something |
| RSK-15 | Google Play rules change or delay release | 3 | 3 | 9 | Recheck in M11; recruit 15–20 testers early (12 needed for 14 days) | Policy email |
| RSK-16 | Rejection over animal violence | 2 | 4 | 8 | No gore, no reward for killing; honest rating form | Review feedback |
| RSK-17 | Works on one phone, fails on others | 3 | 4 | 12 | Vulkan with fallback; friends' phones; Play pre-launch report | Graphics errors on one chip family |
| RSK-18 | Work lost (disk failure, mistake) | 2 | 5 | 10 | Private remote Git from M1; push after each session; Git LFS | Unpushed work older than a day |
| RSK-19 | Signing key lost or leaked | 1 | 5 | 5 | Two backups; never in Git; Play App Signing | n/a |
| RSK-20 | Hindi text shown incorrectly | 4 | 2 | 8 | M3 spike before choosing | Joined letters broken |
| RSK-21 | Free online limits exceeded or changed | 2 | 3 | 6 | Recheck at M10; usage alerts; no card registered without approval | Usage at 50% |
| RSK-22 | Culture or history portrayed badly | 2 | 4 | 8 | Fictional places; local reader; fact check | Reader feedback |
| RSK-23 | Git LFS free storage full | 3 | 2 | 6 | Keep source art outside Git; check limits in M1 | Push rejected |
| RSK-25 | Only test phone is a top model, so slowness on cheap phones stays hidden | 4 | 4 | 16 | Borrow a 4 GB phone by M4 (Q-08); keep the budgets; do not claim baseline support untested | No DEV-1 at M4 |
| RSK-24 | Cheating or modified saves | 3 | 1 | 3 | Accepted for single-player; host checks in co-op | n/a |

## Go / no-go gates

| Gate | When | Question | If no |
|---|---|---|---|
| G1 | End of M1 | Does a build run on the phone, and does the PC cope? | Unity 6.3 or hardware decision |
| G2 | Early M4 | Does the beauty corner hold 30 FPS and look acceptable? | Lower density or simpler style |
| G3 | End of M5 | Are deer and tiger believable? | Fix before any new species |
| G4 | End of M8 | Does the first playable pass its player test (GDD §20)? | Fix the core; no new content |
| G5 | Before M10 | Is single-player stable, and do players want co-op? | Skip multiplayer |
