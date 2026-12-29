# SPEC-10: Cooperative Multiplayer

| Status | Milestone | Depends on | Approved by / date |
|---|---|---|---|
| Draft | M10 | Gate G5 passed; D-04, D-07 | n/a |

## 1. Goal
2–4 friends explore and complete missions together.

## 2. Scope
**In:** sign-in, private code, co-op exploration, shared missions, reconnection.
**Not in:** public matchmaking, PvP, chat, dedicated servers, cross-platform.

Work begins with a **40-hour prototype**: two phones, one tile, one tiger. If it is not stable, stop and review.

## 3. Requirements

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| R-10.01 | Single-player still works offline and without sign-in | Must | Full regression passes in flight mode |
| R-10.02 | Guest sign-in | Must | No email or password; account survives an app restart |
| R-10.03 | Private session with a code | Must | Second phone joins within 20 s on mobile data |
| R-10.04 | Player movement is smooth | Must | At 150 ms delay and 2% loss: no jumps > 1 m |
| R-10.05 | Animals are the same for everyone | Must | State and position differ by < 1 m or 0.5 s |
| R-10.06 | Items cannot be duplicated | Must | Two players tap one item together 50 times: exactly one receives it each time |
| R-10.07 | Mission progress is shared | Must | Each objective is counted once for all |
| R-10.08 | Host checks requests | Must | Impossible speed, distance or items are refused |
| R-10.09 | Rejoining | Must | After 60 s without a network, the guest returns with correct state |
| R-10.10 | Host leaves | Must | Everyone gets a message within 15 s; guest progress is saved |
| R-10.11 | Different versions cannot join | Must | Clear message to update |
| R-10.12 | Performance | Must | Host with 4 players stays within the 33 ms limit |
| R-10.13 | Free limits | Must | Expected use is calculated, below the free tier, with an alert |
| R-10.14 | Privacy | Must | Only an anonymous ID and chosen name are sent; an account can be deleted |

## 4. Design notes
Architecture §15. Pausing, sleeping and dialogue need new rules in co-op: sleep only if all agree; dialogue choices belong to the host.

## 5. Edge cases
Host receives a call · two players in different tiles · join during a fight · code expired · switching from Wi-Fi to mobile data.

## 6. Open questions
Free-tier limits · the name filter · Google Play account-deletion rules at that time · is there real demand?

## 7. Change history

| Date | Change | Approved |
|---|---|---|
| 2026-12-29 | First draft | No |
