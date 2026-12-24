<p align="center"><img src="assets/icon.png" width="140" alt="Joe's Towing icon"></p>
<h1 align="center">Joe's Towing</h1>
<p align="center">You break it. You park it wrong. We got it.<br>A free, open source tow truck game set in Tulsa, Oklahoma.</p>
<p align="center"><a href="https://nearbycoder.github.io/joes-towing/"><b>Website and trailer</b></a> · <a href="https://nearbycoder.github.io/joes-towing/play/"><b>Play in your browser</b></a> · <a href="https://github.com/nearbycoder/joes-towing/releases/latest"><b>Downloads</b></a></p>

![Joe's Towing: Joe in front of his truck, painted like a loading screen](docs/media/title.webp)

You are Joe. You own a 1984 pickup with a boom welded to it. Darlene in dispatch has the phone, and the phone is always ringing. Winch cars out of ditches, rivers and drive-through signs, roll semis back onto their wheels, haul cars three at a time, herd cattle, and build the worst tow truck in Tulsa into a fleet with a 75-ton rotator. There's a rival. They have an app.

Everybody talks: about a thousand voiced lines. The radio plays original songs about towing. New drivers get a hands-on training day in the yard with Uncle Dub, and there's a handbook under **How To Play** in the pause menu for everything he forgot.

| ![A heavy wrecker at sunset](docs/media/dusk.webp) | ![Joe looking up at a tornado](docs/media/twister.webp) | ![A tanker rollover on the highway](docs/media/roll.webp) |
|---|---|---|

This was made as a Christmas present for a real tow truck driver named Joe.

## Get it

| | |
|---|---|
| Mac | [JoesTowing-Mac.zip](https://github.com/nearbycoder/joes-towing/releases/latest/download/JoesTowing-Mac.zip) (Apple silicon and Intel). The first time, allow it in System Settings → Privacy & Security → Open Anyway. |
| Windows | [JoesTowing-Windows.zip](https://github.com/nearbycoder/joes-towing/releases/latest/download/JoesTowing-Windows.zip). If SmartScreen appears: More info → Run anyway. |
| Linux | [JoesTowing-Linux.tar.gz](https://github.com/nearbycoder/joes-towing/releases/latest/download/JoesTowing-Linux.tar.gz), then run `JoesTowing.x86_64`. |
| Android | [JoesTowing-Android.apk](https://github.com/nearbycoder/joes-towing/releases/latest/download/JoesTowing-Android.apk), Android 8 or newer. |
| iPhone, iPad | [Open the browser version](https://nearbycoder.github.io/joes-towing/play/) in Safari, then Share → Add to Home Screen. There is also an [unsigned IPA](https://github.com/nearbycoder/joes-towing/releases/latest/download/JoesTowing-iOS-unsigned.ipa) for people who sign their own apps. |

## Controls

| Keys | |
|---|---|
| WASD, Shift, Space | Walk or drive, run, jump or handbrake |
| E / F | Use, hook up / get in and out |
| R / V | Raise / lower the wheel lift or bed |
| G / B | Winch in / let cable out |
| Q | Switch cables |
| Arrows, [ ] | Aim and extend the crane |
| Tab, M | Phone, map |
| H, L, J | Horn, headlights, beacons |

Plug in a controller and the game switches to it, icons and all: RT and LT drive, LB and RB run the winch, up and down on the D-pad run the lift, A does whatever the screen says, Y gets you in and out. The pause menu has a picture of the whole thing. On a phone or tablet you get buttons on the screen, unless there is a controller.

## If it runs slowly

Settings has a graphics slider with five steps, from Potato to Ultra. High and Ultra have reflections, contact shadows, temporal anti-aliasing and motion blur, which you can turn off by itself. It says what each step does and shows your frame rate while you move it. **Keep it smooth** is on by default and turns things down by itself until the game runs well. In the browser, a computer with hardware acceleration turned off draws everything on the processor, and the start page will tell you if that's you.

## Build it

You need Unity **6000.3.29f1** (with the modules for whatever you want to build) and, only if you change models, Blender 5.

```sh
./dev.sh -test ui              # quick Mac build, runs without a window, screenshots in builds/shots
./play.sh "JOBS=tow,roll" "JOBS=story FROM=0 TO=5"   # a robot plays the jobs and prints PASS or FAIL
./build-all.sh Mac Web         # release builds, in parallel, into builds/
./play.sh "TEST=school"        # the robot takes the training
./play.sh "TEST=swing CAR=boat" # swing a boat into the crane and measure the damage
./blender/run.sh people.py joe # rebuild a model
python3 assets/fetch_pbr.py && python3 blender/make_pbr.py   # fetch the scans and skies again and bake them
(cd blender && ./run.sh posters.py joe) && python3 assets/posters.py joe   # repaint a loading screen
python3 audio/lines.py && python audio/voice.py   # record any new dialogue (Apple silicon)
                               # songs.py and sounds.py in the same folder make the radio and the noises
```

Or open the `game` folder in Unity and press Play. Everything in the world is code: see [CONTRIBUTING.md](CONTRIBUTING.md) for where things live.

## License

Code, models and sounds are [MIT](LICENSE). The voices are invented, not copies of anybody, and were made with [Qwen3-TTS](https://github.com/QwenLM/Qwen3-TTS) (Apache 2.0). The songs have our own lyrics and were made with [ACE-Step 1.5](https://github.com/ace-step/ACE-Step-1.5) (MIT), and many sound effects with [MOSS-SoundEffect](https://huggingface.co/OpenMOSS-Team/MOSS-SoundEffect-v2.0) (Apache 2.0). The song in the music video on the website, "Hook Up & Haul", was made with [ACE Music](https://acemusic.ai/), and the film with [Ashen Engine](https://github.com/nkieswetter/ashen-engine). The skies and the scanned surfaces (asphalt, brick, bark, corrugated iron and so on) are from [Poly Haven](https://polyhaven.com) (CC0). The fonts are under the [SIL Open Font License](game/Assets/Fonts/OFL.txt). Not affiliated with any real towing company, school bus, or hot dog. Businesses in the game are parodies.

If you see a tow truck working on the shoulder, slow down and move over.
