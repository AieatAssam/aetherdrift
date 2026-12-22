"""Builds the game's hard-surface models. Run headless:
   Blender -b --factory-startup -P Art/make_models.py -- [lite] [draft] [name ...]
'lite' writes <name>_Lite.bin for phones and distant views. 'draft' uses few occlusion rays.
Writes Art/Models/<name>.bin (read by ArtTools.Model). Unity axes: Y up, +Z forward, engines fire -Z.
The modelling kit is kit.py; each model has its own file.
"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
ALL = ['lantern', 'marguerite', 'vesper', 'derelict', 'whisper', 'post', 'rocks']

if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for name in [a for a in args if a not in ('lite', 'draft')] or ALL: getattr(__import__(name), name)()
