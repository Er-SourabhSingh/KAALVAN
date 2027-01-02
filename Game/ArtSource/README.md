# Art source

Models here are made by scripts, so every change can be repeated. Tool: Blender 4.5.10 LTS, portable, in `%LOCALAPPDATA%\Programs\Blender`.

| Script | Makes |
|---|---|
| `tigress.py` | Grey tigress: body, 31 bones, walk. Add `stills` for pictures, `render` for video frames, or `paint` for the coloured tigress (writes `tigress.blend`) |
| `tigress_face.py`, `tigress_coat.py` | Face parts; stripes, normals and hair pictures. Used by `tigress.py` |
| `tigress_preview.py` | Pictures and video of the coloured tigress |
| `tigress_export.py` | Writes the tigress into the Unity project |
| `corbett.py` | Corbett: body, cloth simulation, clothes. Needs the MPFB add-on and the MakeHuman system assets (CC0), see AST-014 and AST-015 |
| `corbett_bake.py` | One light mesh, a Low version and the picture atlas. Try size 64 first; 2048 takes about 5 minutes |
| `corbett_moves.py` | Idle, walk, jog, run, crouch. `check` for pictures, `video`, `export` for Unity |
| `kakar.py` | Barking deer: body, 30 bones, colours, graze, look, alert, bark, walk, run, and a Low version. `stills`, `video`, `export` for Unity |
| `cow.py`, `beasts.py` | Cow; goat, buffalo, dog, ghooral (give the name). They use the skeleton and movements of `kakar.py` in other sizes. `stills`, `export` |
| `hen.py` | Hen and cock, built four times too large because Blender works badly with very small bodies. `stills`, `export` |
| `village.py` | Houses, doors, spring, straw, wheat and small things of Pali |
| `icons.py` | Pictures on the buttons |
| `tigress_moves.py` | Run, stand, threat, leap, lie, dead for the painted tigress. `check`, `export` |
| `guns.py` | Double rifle, shotgun, cartridge. `export`. Add `martini` to make only the Martini-Henry |
| `people.py` | The six village people; afterwards `corbett_bake.py` (1024) and `corbett_moves.py` with their `.blend` files |
| `props.py` | Drum |
| `sounds.mjs` | All sounds, from CC0 recordings and calculation. Run with Node; needs ffmpeg |
| `animal_sounds.mjs` | Voices of the village animals, cut from CC0 recordings. Run with Node; needs ffmpeg |
| `nature.py` | `cards` first, then `oak`, `pine`, `grass`, `rocks`. Rocks and fern come from Poly Haven (CC0) and must be downloaded first |
| `gorge_data.mjs` | Packs the real heights and the main stream for the game. Run with Node |

```
blender.exe -b --factory-startup -P tigress.py -- <output folder> stills
```

The script prints a report: triangle count, size, and how far each planted foot slips. The body is shaped from general knowledge of big cats, not from a measured reference.
