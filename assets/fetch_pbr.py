#!/usr/bin/env python3
"""Fetches the scanned materials and skies this game is lit with. All of them are CC0 from polyhaven.com. Goes to builds/pbr, which is not in the repository."""
import json, os, urllib.request
from concurrent.futures import ThreadPoolExecutor
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'builds', 'pbr'); os.makedirs(D, exist_ok=True)
TEX = dict(brick='brick_wall_006', concrete='brushed_concrete', asphalt='clean_asphalt', grass='leafy_grass', siding='white_planks_clean', shingle='roof_slates_02', iron='corrugated_iron', block='concrete_block_wall', rust='rusty_metal_04', dirt='gravelly_sand', fabric='denim_fabric_04', bark='bark_brown_02')
SKY = dict(dawn='belfast_sunset_puresky', morning='kloppenheim_06_puresky', noon='kloofendal_48d_partly_cloudy_puresky', late='table_mountain_2_puresky', sunset='wasteland_clouds_puresky', dusk='qwantani_dusk_2_puresky', night='qwantani_moon_noon_puresky', gray='overcast_soil_puresky')
def get(u): return urllib.request.urlopen(urllib.request.Request(u, headers={'User-Agent': 'asset-fetch/1.0'}), timeout=90).read()
def save(u, f):
    f = os.path.join(D, f)
    if not os.path.exists(f): d = get(u); open(f+'.part', 'wb').write(d); os.rename(f+'.part', f)
    return f'{os.path.basename(f)} {os.path.getsize(f)//1024} KB'
def tex(kv):
    k, n = kv; j = json.loads(get('https://api.polyhaven.com/files/'+n)); r = []
    for m, o in (('Diffuse', 'c'), ('nor_gl', 'n'), ('Rough', 'r'), ('AO', 'a')): r.append(save(j[m]['2k' if m != 'AO' else '1k']['jpg']['url'], f'{k}_{o}.jpg') if m in j else f'{k}: no {m}, only {list(j)}')
    return r
def sky(kv): k, n = kv; j = json.loads(get('https://api.polyhaven.com/files/'+n)); return [save(j['hdri']['4k']['hdr']['url'], f'sky_{k}.hdr')]
if __name__ == '__main__':
    with ThreadPoolExecutor(8) as p:
        for r in list(p.map(tex, TEX.items()))+list(p.map(sky, SKY.items())): print(*r, sep='  ')
