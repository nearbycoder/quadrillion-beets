"""Paints the sea onto the overhead map screenshots, using the island's real heights.

uv run --with numpy --with pillow --with scipy python guide/maps.py"""
import os, struct
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SHOTS, OUT = ROOT + '/build/guide/shots/', ROOT + '/build/guide/img/'
# name: the middle of the picture (x, z) and half of its height, in metres
MAPS = dict(garden=(-80, 0, 30), hub=(0, 0, 42), meadow=(-27, 76, 50), maze=(66, 50, 57), mazein=(66, 53, 27), terraces=(-50, -72, 52),
            bluffs=(52, -72, 68), cave=(0, -240, 46), gate=(240, 0, 64), secret=(-76, 72, 16), world=(92, -2, 147))

def heights():
    b = open(ROOT + '/game/Assets/Resources/World/world.bytes', 'rb').read()
    _, _, x0, z0, w, h = struct.unpack('<4siiiii', b[:24])
    return x0, z0, w, h, np.frombuffer(b, '<f4', w * h, 24).reshape(h, w)

def sample(H, X, Z):
    x0, z0, w, h, a = H
    u, v = X - x0, Z - z0
    i, j = np.clip(np.floor(u).astype(int), 0, w - 2), np.clip(np.floor(v).astype(int), 0, h - 2)   # past the edge, carry on as it was
    fu, fv = np.clip(u - i, 0, 1), np.clip(v - j, 0, 1)
    r = (a[j, i] * (1 - fu) + a[j, i + 1] * fu) * (1 - fv) + (a[j + 1, i] * (1 - fu) + a[j + 1, i + 1] * fu) * fv
    return r

def main():
    H = heights()
    for n, (cx, cz, half) in MAPS.items():
        im = Image.open(f'{SHOTS}map_{n}.png').convert('RGB')
        W, Hh = im.size
        a = np.asarray(im).astype(float) / 255
        if n != 'cave':
            py, px = np.mgrid[0:Hh, 0:W]
            s = half / (Hh / 2)
            X, Z = cx + (px - W / 2) * s, cz - (py - Hh / 2) * s
            d = -sample(H, X, Z) + .25                       # depth of the water
            d = gaussian_filter(d, max(1, .8 / s))
            t = np.clip(d / 6, 0, 1)[..., None] ** .6
            shallow, deep = np.array([.36, .84, .84]), np.array([.07, .42, .74])
            wave = (np.sin(X * .9 + np.sin(Z * .35) * 2.2) * np.sin(Z * .8 + np.sin(X * .3) * 2) > .72)[..., None] * .07 * (t > .5)
            sea = shallow * (1 - t) + deep * t + wave
            foam = np.exp(-((d - .35) / .16) ** 2)[..., None] * .85
            k = np.clip((d - .12) / .3, 0, 1)[..., None]
            k = k * (.62 + .38 * np.clip(d / 1.6, 0, 1))[..., None]
            tall = (a[..., 1] - np.maximum(a[..., 0], a[..., 2]) > .12)[..., None]         # a tree leaning over the water stays
            k = np.where(tall & (d[..., None] < 4), k * .0, k)
            a = a * (1 - k) + sea * k
            a = a * (1 - foam * (~tall)) + foam * (~tall)
        g = np.clip(a, 0, 1)
        g = np.clip((g - .5) * 1.06 + .52, 0, 1)
        Image.fromarray((g * 255).astype(np.uint8)).save(f'{OUT}map_{n}.jpg', quality=88, subsampling=0)

if __name__ == '__main__': main()
