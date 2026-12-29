# Art source

Models here are made by scripts, so every change can be repeated. Tool: Blender 4.5.10 LTS, portable, in `%LOCALAPPDATA%\Programs\Blender`.

| Script | Makes |
|---|---|
| `tigress.py` | Grey tigress: body, 31 bones, walk. Add `stills` for pictures or `render` for video frames |

```
blender.exe -b --factory-startup -P tigress.py -- <output folder> stills
```

The script prints a report: triangle count, size, and how far each planted foot slips. The body is shaped from general knowledge of big cats, not from a measured reference.
