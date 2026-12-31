# Decisions, Assumptions and Open Questions

Status values: `Proposed` (waiting for owner), `Approved`, `Rejected`, `Replaced`.

## A. The new game (owner's brief of 29 December 2026)

The project is now **KAALVAN: The Champawat Man-Eater**, set in 1907. These come directly from the owner:

| ID | Decision | Status |
|---|---|---|
| D-15 | Kumaon, about 1907. Corbett is the player. The whole first chapter is told. Replaces D-02 | `Approved` by the brief |
| D-16 | Main map 5 × 5 km around Champawat. Places too far away get their own small maps. Replaces D-03 | `Approved` by the brief |
| D-17 | No multiplayer. Replaces D-04 and D-07 | `Approved` by owner |
| D-19 | Counted cartridges. Village work earns cartridges, guns and bait, only in free roaming, marked as fiction. The tigress never brings payment. No real money | `Approved` by owner |
| D-20 | "Bet" means **bait** (*chara*). Our detail, that it is only an animal the predator already killed, was shown to the owner without objection | `Approved` by owner |
| D-21 | Tree lookout in M07; machan only in free roaming, marked as fiction | `Approved` by owner |
| D-22 | The tigress is **made by ourselves, free**, in Blender. Nothing is bought | `Approved` by owner |
| D-23 | Stages 0 to 2 are approved; the rest is decided after them | `Approved` by owner, 2026-12-29 |
| D-27 | Realistic look; villages with people as in the story; the whole game plays as the chapter tells it. How we do it: SPEC-21 (draft) | Direction `Approved` by owner, 2026-12-30; SPEC-21 not yet |
| D-28 | Work goes on through the whole task list towards the final game without waiting for approval of each part. Every part is still finished, tested and shown. Paid things, new licences and large changes of direction still need approval | `Approved` by owner, 2026-12-30 |
| D-29 | A bullet kills people and all animals, not only the tigress. A mission ends when a person is shot and goes on from the last saved step; there is never a reward. Replaces the rule that the gun is taken down (R-21.09, R-23.08) | `Approved` by the owner's request of 2026-12-31 |
| D-30 | Free roaming feels like real life: Corbett gets hungry and thirsty, eats what he hunts, and people talk. The story missions have no hunger, because the chapter has none | `Approved` by the owner's request of 2026-12-31 |
| D-31 | The whole story is playable first in a simple form, then each mission gets its full form. Twelve missions share one set of steps (SPEC-28) | `Approved` by the owner's request of 2026-12-31 ("complete the game story") |

### Waiting for the owner's answer

| ID | Question | Our proposal | Needed before |
|---|---|---|---|
| D-18 | "Dies only with a proper head or heart hit" | Yes, for every animal. A bad hit wounds; the player must follow and finish. The last hunt keeps the historical order of shots, ending with the shoulder (heart-area) shot | Stage 2 |
| D-24 | How realistic? | Movement, light and sound first; judged on one finished corner. Refines D-10 | Stage 1 |
| D-25 | Languages | English text first, Hindi after the rendering test, Kumaoni voices by volunteers | Stage 4 |
| D-26 | Sensitive content | No bodies in detail, no smoking, content warning. Teen rating | Stage 2 |

### Our assumptions about the history

| ID | Assumption | If wrong |
|---|---|---|
| A-10 | Pali about 27 May, the beat about 5 June 1907 | Moon, crops and dates change |
| A-11 | Dudpokra lies near H10, the last village is Pungar, the gorge is at G3 | Places move; the land itself stays |
| A-12 | Forest in 1907 followed height and slope as in the gazetteer | Repaint the cover |
| A-13 | The Tahsildar's office could supply cartridges to villagers for work | Remains fiction |
| A-14 | Facts and events may be used; words may not | Legal check before release |

## B. Earlier decisions

**Still valid:** D-01, D-05, D-06, D-08, D-09, D-11, D-12, D-13. **Changed:** D-02, D-03 are `Replaced` by D-15, D-16. D-04 and D-07 are `Replaced` by D-17. D-10 is refined by D-24. D-14 continues in D-26. Where old text below mentions M1–M12, the new stages in the roadmap apply.

**Owner's answers, 29 December 2026:**

| ID | Status | Owner's instruction |
|---|---|---|
| D-01 | `Approved` | Unity 6.7 LTS. Do not fall back to 6.3 merely from fear of bugs; only for a confirmed blocker |
| D-02 | `Replaced` by D-15 | 1974 stays. Jim Corbett is historical inspiration only and never appears as a character |
| D-03 | `Replaced` by D-16 | 2 × 2 km is a long-term target, not final. First prototype is 300–500 m; we start with 300 m |
| D-04 | `Replaced` by D-17 | Single-player first, multiplayer after release |
| D-09 | `Approved` | Budget is zero, self-funded. The Play fee needs a separate yes later |
| D-13 | `Approved`, check open | The game is called **KAALVAN**. A name search is still needed before going public |
| D-05, D-06, D-08, D-10 to D-12, D-14 | `Proposed` | Not answered yet; used as working defaults |

## Decisions that shape the whole project

### D-01 Engine version: Unity 6.7 LTS (approved)
Unity 6.7 LTS was released on 9 December 2026 with two years of support. Unity 6.3 LTS is more proven, but its support ends in December 2027, probably before this game ships.
- **Risk:** 6.7 is only weeks old, so early bugs are likely.
- **Control:** Milestone 1 is a build test on a real phone. If a confirmed blocker appears there, we fall back to 6.3 LTS before any game content exists.
- We do not move to Unity 7 during development.

### D-02 (replaced) Setting: 1974, a fictional valley in Kumaon
The brief wants both classic hunting and modern conservation. The mid-1970s hold both: India's Wildlife (Protection) Act dates from 1972 and Project Tiger from 1973. Old hunters must become protectors. That *is* the story.
- Allows rifles, tranquilliser darts, film cameras and plaster casts. No mobile phones, drones or GPS, which would ruin tracking.
- **Alternatives:** 1930s (closer to Corbett, but rescue options become unbelievable) or present day (technology weakens tracking).
- Historical details must be fact-checked before release.

### D-03 (replaced) World size: 2 km × 2 km, built in stages
Prototype 300 × 300 m → tile C2 at 0.5 × 0.5 km → first playable 1 × 1 km → full Region 1 at 2 × 2 km. Crossing 2 km on foot at a jog takes about ten minutes. For one beginner, a dense small world is achievable; a large empty one is neither fun nor fast on a phone.

### D-04 (replaced) Release 1 is single-player; multiplayer follows as an update
Multiplayer is the riskiest part of the plan and the largest single estimate. The milestone numbers stay as in the brief, but we propose this order: M1–M9 → M11 → M12 (release) → M10.
- The code is prepared for multiplayer from the start (see architecture §15).
- **Alternative:** keep the brief's order, which delays release by about 200 hours before contingency.

### D-05 Minimum phone
Android 10 (API 29), 64-bit ARM, 4 GB RAM, OpenGL ES 3.2 or Vulkan. Target API follows Google Play's rule at release time; it is API 36 for new apps today.

### D-09 Budget: zero, with one unavoidable fee
Publishing on Google Play needs a developer account, reported as a one-time US$25. Development and direct APK sharing cost nothing. The most likely reason to spend money is a realistic animated tiger (RSK-04).

### D-10 Visual target: "grounded realism"
Realistic proportions, colours, light and animal movement, with modest polygon counts and texture sizes. Not console-quality. See `ENVIRONMENT_ART_DESIGN.md`.

### D-13 Title: KAALVAN (search still needed)
The original title was "Wilderness: The Hunter".
"The Hunter" is close to the existing hunting series *theHunter*. This is a commercial and possible trademark risk, and it hurts search visibility. The workspace name **Kaalvan** is distinctive and could be the title or subtitle. A proper trademark search is needed; this document is not legal advice.

### D-14 Content rating: aim for Teen / 12+
No gore, no trophy scenes, no reward for needless killing. Google Play generally allows hunting games but prohibits gratuitous or graphic realistic violence, including towards animals.

## Technical decisions (reasons in `TECHNICAL_ARCHITECTURE.md`)

| ID | Decision | Easy to change later? |
|---|---|---|
| D-06 | One UI system: uGUI with TextMeshPro | Hard after M3; Hindi spike first (D-12) |
| D-07 | (replaced by D-17) Multiplayer: Netcode for GameObjects, player-hosted, 2–4 players, via Unity Relay and Lobby | Yes, until M10 |
| D-08 | Unity project lives in `c:\KAALVAN\Game\`, separate from `Documentation\` | Hard after M1 |
| D-11 | Animal AI: hand-written state machine | Medium |
| D-12 | English first; Hindi text only after a rendering spike in M3 | Yes |

**About D-08:** the brief put `Assets/` and `Documentation/` side by side. Unity Hub creates a new project folder of its own, so a subfolder is simpler and keeps documents out of Unity's importer. Automated tests also move to `Game/Assets/_Project/Tests/`, because Unity only compiles tests inside `Assets`.

**About D-12:** Hindi (Devanagari) combines letters into joined shapes. TextMeshPro has historically not handled this correctly. If the spike fails, we compare UI Toolkit's newer text engine before building more screens.

## Assumptions

| ID | Assumption | If wrong |
|---|---|---|
| A-01 | The owner has 29–30 December for a first result (read from "we have today and tomorrow"). Hours per week afterwards are unknown; 15 stays as the planning figure | Calendar dates move in proportion |
| A-02 | The development PC can run Unity 6 (8 GB RAM is the documented minimum; 16 GB+ is comfortable) | Smaller scenes, or a hardware decision before M1 |
| A-03 | The owner has at least one physical Android phone meeting D-05 | We cannot verify performance; M1 cannot close |
| A-04 | The owner does Unity Editor clicks and phone tests by following written steps | The working method must change |
| A-05 | No voice acting; subtitles plus short vocal sounds | More audio work and cost |
| A-06 | The player can finish the entire campaign offline | Backend needed much earlier |

## Open questions for the owner

| ID | Question | Needed before |
|---|---|---|
| Q-01 | **Answered:** i5-8350U (4 cores), 16 GB RAM, Intel UHD 620, 256 GB SSD with 66 GB free. Usable but slow | n/a |
| Q-02 | **Answered:** Galaxy S24 Ultra, 12 GB RAM, Android 17. A top-level phone, so it cannot prove the 4 GB baseline (D-05). **Is a testing phone now** (owner, later on 2026-12-29; this lifts the earlier "never install" rule) | n/a |
| Q-03 | Hours per week after 30 December? | Roadmap dates |
| Q-08 | A low-RAM (4 GB) and a medium phone (6–8 GB) are needed, because the game must run on them (owner, 2026-12-29). Can they be borrowed? | Gate G1 |
| Q-04 | Main decisions answered; the remaining ones are defaults | SPEC-01 approval |
| Q-05 | Is Hindi needed at first release, or later? | M3 |
| Q-06 | **Answered:** make the tiger ourselves (D-22) | n/a |
| Q-07 | Is this a commercial product, a portfolio piece or a hobby? | M9 |

## External facts checked on 29 December 2026

Recheck these before relying on them; policies and prices change.

| Fact | Source | Confidence |
|---|---|---|
| Unity 6.7 LTS released 9 Dec 2026, two-year LTS | [Unity blog](https://unity.com/blog/unity-6.7-lts-is-now-available) | High |
| Unity 6.3 LTS supported until Dec 2027 | [Unity blog](https://unity.com/blog/unity-6-3-lts-is-now-available) | High |
| Unity Personal free under US$200K revenue and funding in 12 months | [Unity Personal](https://unity.com/products/unity-personal) | High |
| 8 GB RAM minimum recommended for the Editor (6.3 docs) | [Unity manual](https://docs.unity3d.com/6000.3/Documentation/Manual/system-requirements.html) | Medium: recheck for 6.7 |
| New Play apps must target API 36 | [Google Play help](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en) | High |
| 16 KB memory page support required; dates have moved, latest seen 1 Feb 2027 | [Google Play help](https://support.google.com/googleplay/android-developer/answer/16561298?hl=en) | Medium |
| New personal accounts: closed test with 12 testers for 14 continuous days | [Google Play help](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en) | High |
| US$25 one-time registration fee | Third-party article only | Medium |
| Hunting games generally allowed; graphic animal violence is not | [Google Play policy](https://support.google.com/googleplay/android-developer/answer/9878810) | High |
| Unity Relay and Lobby have a free tier; exact limits conflict between pages | [UGS pricing](https://unity.com/products/gaming-services/pricing) | Low: recheck at M10 |
