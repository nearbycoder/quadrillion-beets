"""Loose propeller pickup and the figurine shelf."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from beetlib import *
import beets


def build():
    m = Model('Propeller', 'Props', aodist=.2)
    m.cyl(.05, .34, '4a4f58', 'Metal', (0, -.12, 0), bevel=.01); m.ball(.09, 'f0b93a', 'Metal', (0, .1, 0), sub=2)
    for k in (-1, 1): m.box((.56, .03, .17), 'e07b28', 'Paint', (.32 * k, .06, 0), (16 * k, 0, 0), bevel=.012)
    m = Model('Shelf', 'Props', aodist=.3)
    m.plank((3.95, .08, .5), '9a6a3e', (0, 0, 0), bevel=.015)
    for x in (-1.9, -.65, .65, 1.9): m.beam((x, -.04, .22), (x, -.34, -.22), .035, '6f4a2a', square=True); m.plank((.09, .4, .05), '6f4a2a', (x, -.2, -.22))
    m = Model('FigSlot', 'Props', aodist=.2)
    m.cyl(.16, .05, '6f4a2a', 'Wood', (0, .025, 0), seg=20, bevel=.008); m.torus(.15, .012, 'f0b93a', 'Metal', (0, .05, 0), seg=24, rs=6)


if __name__ == '__main__':
    reset(); build()
    finish_all(os.path.join(ROOT, 'blender', 'extras.blend'), sys.argv[-1] if sys.argv[-1].endswith('.png') else None)
