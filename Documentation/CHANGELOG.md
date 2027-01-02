# Changelog

Changes to the game and its documents. Versions: `0.<milestone>.<fix>` before release, `1.0.0` at release.

## [Unreleased]

### Visible signs (SPEC-30)
- 2027-01-02: In What the Ravine Says, The Wrong Tracks and Blue Beads the signs lie on the ground: tracks of a tigress, a leopard and a large tiger, a broken branch, a stained stone, a drag mark, cloth, beads, hair on a thorn bush and pressed nettles.
- 2027-01-02: LOOK brings the view close to the sign for a moment.
- 2027-01-02: At the end of What the Ravine Says the player puts six signs in the right order. A wrong choice gives a hint.

### Meat and Trust in full (SPEC-29)
- 2027-01-02: Mission 4 is played in a real valley. Corbett climbs down to a pine, lies down, and shoots at three ghooral about 200 yards away across the valley.
- 2027-01-02: New rifle, the old Martini-Henry: one cartridge at a time, and black powder smoke that hides the target after each shot.
- 2027-01-02: Corbett can lie on his belly at the pine. The sights are much steadier there. Pushing the stick makes him stand up.
- 2027-01-02: When the eight cartridges are used up, the mission goes on from the pine. A mission can now have parts in different places.

### The whole story (SPEC-28)
- 2026-12-31: All fourteen missions can be played, one after the other, from A Promise to The Voice. Twelve of them are a simple first form: walk, look, talk, wait, shoot. Signs are told in words and have no models yet.
- 2026-12-31: A finished mission leads straight to the next. The game is saved after every step.
- 2026-12-31: A first moonlight for The Road by Moonlight.

### Living in Pali (SPEC-27)
- 2026-12-31: In free roaming Corbett gets hungry and thirsty. He takes meat from a shot deer or ghooral, roasts it on the fire, eats from his bag, buys bread, drinks at the spring, and can share meat with the village. Weak from hunger he cannot run and his hands shake; at the end he faints and the village feeds him.
- 2026-12-31: Everybody outside has a word for the player, and neighbours talk to each other. The words stand above the speaker. They answer to shots, dead animals and shared meat. No voices yet.
- 2026-12-31: The map shows headman, store, fire, spring, runner and the places where wild animals feed.

### Animals, shots and free roaming (SPEC-25, SPEC-26)
- 2026-12-31: Pali has goats, a buffalo, a dog, hens and a cock beside its two cows, with voices. They come out when the people dare to and are shut in when fear is high. New wild animal: ghooral.
- 2026-12-31: A bullet has a result on every living thing. Head, neck and heart kill; other hits wound, and the second hit kills. People die too. A mission then ends and goes on from the last saved step. Before, the gun was taken down.
- 2026-12-31: "Free roaming" in the menu: the headman gives work (guard a field, find a goat, carry the post) and pays in annas; a storeman sells cartridges and an old shotgun. Barking deer and ghooral live round the village. No killed animal brings money.
- 2026-12-31: The walk in the gorge stays in the menu under its own name.
- 2026-12-31: Fixed: the eating cow pushed her muzzle 20 cm into the ground.

### Menu, map and abilities (SPEC-24)
- 2026-12-31: The game opens in a menu: Continue, New game with the list of missions, free walk, settings, how to play. It saves by itself at every step and goes on from there.
- 2026-12-31: A small round map with direction and goal, and a large map with slopes, water, paths, houses and names.
- 2026-12-31: Trees, closed doors, people and animals are solid. The player is stopped at the end of the land and told why.
- 2026-12-31: Corbett can climb oaks and pines, look round and aim from the tree, jump, and go into a house when the people open.
- 2026-12-31: Buttons show pictures. The app is called KAALVAN and has its own icon.
- 2026-12-31: Fixed: a jump could be lost when the picture rate was low.

### Village
- 2026-12-31: Two cows tied in the yards; they eat, look up and chew. Two new people, Kishan and Parvati. The women's clothes are whole at the waist.
- 2026-12-31: First village on the real land: eight stone houses with slate roofs, two yards, five terraced wheat fields, spring, paths. Doors and people follow a fear value from 0 to 100.
- 2026-12-31: New mission "Closed Doors": light a fire, wait for the doors, hear the headman and a woman, guard five fields, answer an alarm call, come back in the evening. First entry in the menu.

### Stage 2
- 2026-12-31: People in the last hunt: 22 beaters with drums on the far slope, the Tahsildar who hands over his shotgun, five men who come down at the end. A gun is taken down instead of fired when one of the near people is in its line.
- 2026-12-31: Six village people made (four men, two women) with nine movements each. The women are not in a scene yet.
- 2026-12-30: The last hunt can be played from start to end: the beat, three cartridges, the tigress on the far slope, her approach, a retry after a charge, the Tahsildar's shotgun, the rock, the ending. New menu with the hunt and a free walk.
- 2026-12-30: Rifle and shotgun with real sights; the heart moves them. Head, neck and heart area are deadly, everything else wounds.
- 2026-12-30: Stream, valley floor, and a first set of sounds (forest, steps, breath, guns, tigress, beat).
- 2026-12-30: Fixed before release: the tigress's heart was 40 cm too high, so a good shot would have missed; the gun hid her.

### Stage 1
- 2026-12-30: Barking deer (kakar) in the gorge: own model, six movements, own bark. It sees, hears and smells with the wind; it feeds, freezes, barks, runs, turns round and barks again. It fears Corbett and, twice as much, the tigress. A crouching Corbett shows less.
- 2026-12-30: Corbett replaces the placeholder: MakeHuman body, own clothes and hat, idle, walk, jog, run and crouch. Feet and hips follow the slope. New CROUCH button (C on a keyboard). Low quality uses a lighter body.
- 2026-12-29: Stages 0 to 2 approved. SPEC-20 written. Grey tigress with walk, made by script. Heartbeat rules with tests. Not connected to the game yet.
- 2026-12-29: Tigress face, stripes and fur. New scene `Gorge.unity`: real heights, own oak and pine, grass, fern, rocks, afternoon light, haze, three quality levels, tigress walking on an animal trail, heartbeat sound that follows her distance.

### Changed direction
- 2026-12-30: Owner asked for villages with people, played as the story tells it. SPEC-21 drafted, not approved; no game code changed.
- 2026-12-29: Owner decided: no multiplayer, own tiger model, bait, supply post and machan as fiction.
- 2026-12-29: The game is now "The Champawat Man-Eater", set in 1907. New research, story, world (5 × 5 km, nine maps), wildlife, equipment, audio, UI, technical, risk and test documents. The 1974 documents moved to `Archive_1974/`. No game code changed for this.

### Added
- 2026-12-29: Planning documents, specification-driven process, and specs for M1–M12.
- 2026-12-29: SPEC-00, a two-day prototype.
- 2026-12-29: Prototype code: player, touch controls, forest, deer, footprints, mission, automatic setup and build script.

### Fixed
- 2026-12-29: Joystick is now visible before it is touched; colliders are no longer removed from the build. Retest pending.

### Changed
- 2026-12-29: Prototype testing moved to the Android emulator; the build script ignores real phones.
- 2026-12-29: Title is now KAALVAN. Owner's decisions D-01 to D-04, D-09 and D-13 recorded. First prototype reduced to 300 m.

A first playable prototype (0.0.1) exists. It runs in the Editor and, slowly, in the emulator.
