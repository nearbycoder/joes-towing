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
| `game/Assets/Scripts/Training.cs` | The first day: Uncle Dub's lessons, key cards, how-to cards, the reversing lines |
| `game/Assets/Scripts/Gfx.cs` | The graphics levels and the thing that picks one |
| `game/Assets/Scripts/Lite.cs`, `Shaders/TowLite.hlsl` | How POTATO and LOW are drawn: light worked out per corner, almost nothing per pixel |
| `game/Assets/Scripts/Lod.cs`, `Lib.Far` in `Core.cs` | Simpler versions of every model for far away, made while loading |
| `game/Assets/Scripts/Env.cs`, `Shaders/TowAir.hlsl`, `TowEnv.shader` | The sky: eight photographed ones blended by the hour, and the light and reflections they give everything |
| `game/Assets/Scripts/TowScreen.cs`, `Shaders/TowScreen.shader` | Work done on the finished picture: reflections in wet streets, contact shadows, light beams |
| `game/Assets/Shaders/TowFull.hlsl`, `TowLite.hlsl` | How everything is painted: the full version, and the one for slow computers |
| `game/Assets/Scripts/Glow.cs` | Lamp halos, wet street reflections, tyre marks, grass |
| `audio/make_audio.py`, `sounds.py`, `songs.py` | The noises (synthesized, then recorded over with MOSS-SoundEffect) and the radio (ACE-Step) |
| `audio/cast.py`, `lines.py`, `voice.py` | Who sounds like what, finding every spoken line in the code, and recording it |
| `docs/` | The website, plus the browser build in `docs/play` |

## Adding a story mission

Dialogue is plain text, one line per speaker: `darlene: You're late.` Copy a mission in `Story.cs`, change it, and try it with `./play.sh "JOBS=story FROM=5 TO=5"` after `./dev.sh`.

New lines need a recording. `python3 audio/lines.py` finds them and `python audio/voice.py` records only the missing ones on an Apple silicon Mac (setup is at the top of that file). A line with no recording still works: the character mumbles it, which is also how Tater talks. Put `|` in a line to record the pieces separately, handy when a name in the middle changes. `*Stage directions*` are shown and not spoken.

## Before you send it

Run the robot over the kinds of jobs you touched, with a few seeds: `./play.sh "JOBS=roll SEED=1" "JOBS=roll SEED=2"`. It is not a great driver and fails now and then, so look at the screenshot in `builds/shots` before you blame yourself. `TEST=school` takes the training, `TEST=winch` flips and drags cars from every angle, and `TEST=bench Q=2` measures drawing speed. In a browser, add `?bench=0` to the address for the same thing.

## House rules

- Punch at bad parking, corporate nonsense and Tater. Never at people having their worst day.
- No real brands, companies, license plates or people.
