# Terrain Design

## Source
`Maps/heights_5km.json` holds 201 × 201 real heights, one every 25 m. Source: AWS Terrain Tiles, built from public data such as SRTM. Its attribution list must go into the game credits.

## From data to game ground

1. Import the heights at true scale. No stretching.
2. Enlarge to one point per metre near the player's areas, smoothing between points.
3. Add small detail the satellite cannot see: terraces, banks, watercourses, boulders.
4. Carve story shapes by hand in G3–G5 (table below). Record every change.

| Story shape | Size in the chapter | Data shows it? |
|---|---|---|
| Rock pinnacle | about 30 ft high | No, too small |
| Bank above the pool | 15 ft | No |
| Last rock | 12 to 14 ft high, narrow ledge | No |
| Watercourse | 500 to 600 yards, then 100 | Partly |
| Ring of hills with a narrow exit | About ¾ mile × ½ mile of forest | Yes, roughly |
| Hill opposite, about 2,000 ft | n/a | **No.** We keep the real height and use haze to make it feel higher |

## Limits
- 25 m data smooths cliffs, so real slopes are steeper than the maps show.
- Walkable up to 35°. From 35° to 45° the player slips; above that needs a marked climb.
- Map edge: natural barriers first (cliff, thicket), then Corbett says it is too far to go. No invisible walls in the open.
