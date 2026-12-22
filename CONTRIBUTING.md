# Working on Joe's Towing

New jokes, jobs, vehicles and fixes are welcome. Open a pull request.

## Where things live

| | |
|---|---|
| `game/Assets/Scripts/Story.cs` | The 24 story missions and their dialogue |
| `game/Assets/Scripts/Jobs.cs` | Every other kind of call, and where they happen |
| `game/Assets/Scripts/Job.cs` | The steps jobs are made of (go, talk, drag, load, deliver) and dispatch |
| `game/Assets/Scripts/TowTruck.cs` | The seven trucks: cables, wheel lift, sliding bed, crane |
| `game/Assets/Scripts/Vehicle.cs` | Driving physics and the vehicle list |
| `game/Assets/Scripts/Map.cs`, `World.cs` | Tulsa: roads, places, buildings |
| `game/Assets/Scripts/Autopilot.cs` | The robot that plays every job for testing |
| `blender/` | Python scripts that build every model. No hand-made files to lose |
| `audio/make_audio.py` | Every sound and song, generated |
| `docs/` | The website, plus the browser build in `docs/play` |

## Adding a story mission

Dialogue is plain text, one line per speaker: `darlene: You're late.` Copy a mission in `Story.cs`, change it, and try it with `./play.sh "JOBS=story FROM=5 TO=5"` after `./dev.sh`.

## Before you send it

Run the robot over the kinds of jobs you touched, with a few seeds: `./play.sh "JOBS=roll SEED=1" "JOBS=roll SEED=2"`. It is not a great driver and fails now and then, so look at the screenshot in `builds/shots` before you blame yourself.

## House rules

- Punch at bad parking, corporate nonsense and Tater. Never at people having their worst day.
- No real brands, companies, license plates or people.
