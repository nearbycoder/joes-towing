"""Joe's face at 1024 px for the app icon. ./blender/run.sh icon.py  then  python3 blender/icon_compose.py"""
import os, sys, bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from people import joe, NECK
reset(); m = joe(); m.join()
bpy.context.scene.render.film_transparent = True
studio(os.path.join(HERE, '..', 'assets', 'joe-face.png'), (0, .04, NECK+.17), 2.35, 24, 4, (1024, 1024), 85, ground=False, sun=4.5, front=True)
