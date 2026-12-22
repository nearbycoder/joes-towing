#!/usr/bin/env python3
"""The radio. Words by us, music and singing by ACE-Step 1.5 XL (MIT) on a Mac.

    ACESTEP=/path/to/ACE-Step-1.5 python songs.py make [names]    # takes -> ../builds/songs/<name>-<take>.wav
    python songs.py master                                        # the takes chosen in songs.json -> ../game/Assets/Resources/Song/<name>.mp3

Nobody real is imitated: every song is described by its instruments and mood, never by an artist."""
import os, sys, json, subprocess
HERE = os.path.dirname(os.path.abspath(__file__)); RAW = os.path.join(HERE, '../builds/songs'); OUT = os.path.join(HERE, '../game/Assets/Resources/Song')
TWANG = 'warm friendly male country singer with a relaxed Oklahoma drawl, clear diction'
# name: (description, bpm, key, seconds, words or None)
SONGS = {
 'hook_theme': ('Instrumental upbeat bluegrass, cheerful fast banjo rolls, flatpicked acoustic guitar, bouncing upright bass, happy fiddle melody everybody can hum, handclaps, sunny morning driving a tow truck, comedic and warm, live acoustic recording, pure instrumental, no vocals', 148, 'G major', 96, None),
 'hook_backin': (f'Upbeat funny bluegrass song, {TWANG}, fast banjo, fiddle, upright bass, gang vocals shouting along in the chorus, foot stomps, live acoustic recording, comedic', 140, 'G major', 112, '''[Verse 1]
Got a call from dispatch at a quarter after three
There's a hatchback in the duck pond, and a duck in the front seat
Well I grabbed my hat and coffee and I fired up the rig
She started on the third try, and that duck was pretty big

[Chorus]
Beep, beep, beep, I'm backin' up
Backin' up my tow truck
If you're stuck in the mud and you're out of luck
Beep, beep, beep, I'm backin' up

[Verse 2]
There's a minivan on Main Street in a shoe store window pane
And the lady says she parked it there to get out of the rain
I said ma'am I've seen some parking in my nineteen years or so
But you're the first to try on shoes before you had to go

[Chorus]
Beep, beep, beep, I'm backin' up
Backin' up my tow truck
If you're stuck in the mud and you're out of luck
Beep, beep, beep, I'm backin' up

[Outro]
Beep, beep, beep'''),
 'hook_breakdown': ('Instrumental fast bluegrass breakdown, dueling banjo and fiddle trading solos, mandolin chop, driving upright bass, barn dance energy, live acoustic recording, pure instrumental, no vocals', 156, 'A major', 90, None),
 'red_neutral': (f'Slow heartbroken but secretly funny country ballad, {TWANG}, weeping pedal steel guitar, acoustic guitar, brushed drums, soft bass, dusty honky tonk at closing time', 74, 'D major', 118, '''[Verse 1]
She packed up her suitcase and she took the good TV
She took the dog, she took the grill, she took my jumper leads
She said I love that wrecker more than I love her
And I'd have said that wasn't so, but I couldn't hear for the motor

[Chorus]
She left me in neutral
On the side of this hill
I'm rollin' real slowly
And I'm rollin' still
I can pull a whole semi
Out of a creek bed or two
But she left me in neutral
And I can't tow this blue

[Verse 2]
Now I'm eatin' cold tater tots at a quarter to four
With a light bar for a night light and a wrench to lock the door

[Chorus]
She left me in neutral
On the side of this hill
I'm rollin' real slowly
And I'm rollin' still'''),
 'red_shiny': (f'Driving mid tempo red dirt country rock, {TWANG}, crunchy telecaster, steady train beat drums, bass, harmonica, open road, singalong chorus, confident and funny', 116, 'A major', 112, '''[Verse 1]
My daddy gave me one good rule, he wrote it on the dash
Take the corners easy, son, and always take the cash
And if the good Lord made a truck, then this is how it goes
The rubber side is for the road, the pretty side's for shows

[Chorus]
Keep the shiny side up
And the greasy side down
That's the only commandment
In a tow truck town
If you wind up in the ditch
With your wheels goin' round
I'll put the shiny side up
And the greasy side down

[Verse 2]
There's a preacher and a plumber and a man dressed like a bear
All upside down on forty-four, and all of 'em said a prayer
I hooked the cable to the axle and I gave it all she's got
And they landed on the shoulder like a biscuit in a pot

[Chorus]
Keep the shiny side up
And the greasy side down
That's the only commandment
In a tow truck town'''),
 'red_porch': ('Instrumental laid back red dirt country shuffle, warm telecaster lead, pedal steel answering, brushed snare, walking bass, late afternoon sun on a dirt road, pure instrumental, no vocals', 92, 'E major', 96, None),
 'wreck_dent': ('Loud fast funny garage rock, raspy energetic male rock singer, distorted guitars, pounding live drums, fuzzy bass, shouted chorus, sweaty basement show', 152, 'E minor', 100, '''[Verse 1]
You came in sideways doing sixty-five
You took my mirror and you didn't stop to cry
I wrote your number on the back of my hand
And then I sneezed and now it says your name is Stan

[Chorus]
You put a dent in my heart
And a dent in my door
You put a dent in my heart
And I want some more
Call the insurance
Call them again
You put a dent in my heart
And it won't buff out, my friend

[Verse 2]
My hood won't open and my blinker's stuck
I'm in love with a girl who hit my truck

[Chorus]
You put a dent in my heart
And a dent in my door
You put a dent in my heart
And I want some more'''),
 'wreck_floor': ('Instrumental heavy driving garage rock, big distorted riff, pounding drums with cowbell, growling bass, short wild guitar solo, monster truck rally energy, pure instrumental, no vocals', 138, 'E minor', 90, None),
 'smooth_hold': ('Instrumental smooth bossa nova elevator hold music, soft electric piano, nylon guitar, gentle shaker, flute melody, painfully relaxing, slightly cheesy, waiting on the phone forever, pure instrumental, no vocals', 112, 'C major', 96, None),
 'smooth_call': ('Silky smooth jazz lounge ballad, breathy velvet female jazz singer, soft saxophone, electric piano, brushed drums, hilariously sincere, late night radio', 84, 'F major', 108, '''[Verse 1]
Your call is important to us
So please don't hang up the phone
There are forty-six people before you
But baby, you're not alone

[Chorus]
Please hold
Please hold
Like I'm holding on to you
Please hold
Please hold
The next available agent
Loves you too

[Verse 2]
Press one if you're stranded
Press two if you're blue
Press nine for a tow truck
It'll be there around two

[Chorus]
Please hold
Please hold
Like I'm holding on to you'''),
 'jingle_ditch': (f'Fast funny bluegrass Christmas song, {TWANG}, banjo, fiddle, sleigh bells, upright bass, gang vocals in the chorus, joyful, live acoustic recording', 144, 'G major', 108, '''[Verse 1]
It was twelve o'clock on Christmas Eve, I'd just hung up my hat
When the phone rang from the highway, said you won't believe all that
There's a sleigh across the center line, there's presents in the trees
And a big man in a red suit, says he needs a tow truck, please

[Chorus]
Oh, Santa's in the ditch, boys
Santa's in the ditch
Eight tiny reindeer pullin'
And they can't pull worth a stitch
So hook him to the winch, boys
And don't you scratch that sleigh
'Cause if we don't get Santa out
There ain't no Christmas Day

[Verse 2]
Well he laughed just like a jelly bowl, he shook me by the hand
He said I've got a list here, son, of every honest man
And right there on the good side, underneath a coffee stain
It said Joe from Tulsa, and he spelled it right, and plain

[Chorus]
Oh, Santa's in the ditch, boys
Santa's in the ditch
Eight tiny reindeer pullin'
And they can't pull worth a stitch'''),
 'jingle_porch': ('Instrumental cozy Christmas bluegrass, gentle banjo and mandolin, sleigh bells, warm fiddle, upright bass, snow falling on a small town, original happy melody, pure instrumental, no vocals', 120, 'D major', 90, None),
 'tension': ('Instrumental suspenseful country heist music, tight muted banjo pulse, twangy baritone guitar, ticking hi hat, deep bass notes, sneaky and determined, building pressure, heavy truck recovery on the highway, pure instrumental, no vocals', 112, 'E minor', 64, None),
}
def make(names, takes=3):
    R = os.environ['ACESTEP']; sys.path.insert(0, R); os.environ['HF_HUB_DISABLE_IMPLICIT_TOKEN'] = '1'; os.environ['TOKENIZERS_PARALLELISM'] = 'false'
    from acestep.handler import AceStepHandler
    from acestep.llm_inference import LLMHandler
    from acestep.inference import GenerationParams, GenerationConfig, generate_music
    os.makedirs(RAW, exist_ok=True); lm = os.environ.get('ACE_LM', 'acestep-5Hz-lm-4B'); d = AceStepHandler(); print(*d.initialize_service(project_root=R, config_path='acestep-v15-xl-turbo', device='mps', use_mlx_dit=True)); m = LLMHandler(); print(*m.initialize(checkpoint_dir=f'{R}/checkpoints', lm_model_path=lm, backend='mlx', device='mps'))
    for k in range(takes):
        for n in names or SONGS:
            what, bpm, key, sec, words = SONGS[n]; f = f'{RAW}/{n}-{k}.wav'; seed = sum(map(ord, n)) * 7 + k * 1000 + 3
            if os.path.exists(f): continue
            p = GenerationParams(task_type='text2music', caption=what, lyrics=words or '[Instrumental]', instrumental=not words, vocal_language='en' if words else 'unknown', bpm=bpm, keyscale=key, timesignature='4', duration=float(sec), inference_steps=8, guidance_scale=1.0, shift=3.0, seed=seed, thinking=True, lm_temperature=.85, lm_cfg_scale=2.0, lm_top_p=.9, lm_negative_prompt='' if words else 'vocals, singing, voice, choir, humming, spoken word', use_cot_metas=False, use_cot_caption=False, use_cot_lyrics=False, use_cot_language=False, use_constrained_decoding=True)
            r = generate_music(d, m, p, GenerationConfig(batch_size=1, allow_lm_batch=False, use_random_seed=False, seeds=[seed], audio_format='wav'), save_dir=RAW)
            if r.success and r.audios: os.rename(r.audios[0]['path'], f); print('made', n, k, flush=True)
            else: print('failed', n, k, r.error, flush=True)
def master():
    os.makedirs(OUT, exist_ok=True)
    for n, k in json.load(open(f'{HERE}/songs.json')).items():
        f = f'{RAW}/{n}-{k}.wav'; fade = 'areverse,silenceremove=start_periods=1:start_threshold=-50dB,afade=t=in:d=2.5,areverse'
        subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', f, '-af', f'silenceremove=start_periods=1:start_threshold=-50dB,highpass=f=35,loudnorm=I=-16:TP=-1.5:LRA=9,{fade}', '-ar', '44100', '-c:a', 'libmp3lame', '-b:a', '112k', '-map_metadata', '-1', f'{OUT}/{n}.mp3'], check=True); print(n)
if __name__ == '__main__': make(sys.argv[2:]) if sys.argv[1:2] == ['make'] else master()
