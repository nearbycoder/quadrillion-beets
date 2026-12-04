"""Draws the menu artwork (panels, buttons, ribbons) as stretchable images.
Run:  uv run --with pillow --with numpy --with resvg-py python blender/ui.py"""
import io, os
import numpy as np
from PIL import Image
import resvg_py

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '../game/Assets/UI/Art/')
os.makedirs(OUT, exist_ok=True)


def svg(w, h, body, defs=''):
    s = f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}"><defs>{defs}</defs>{body}</svg>'
    return Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=s)))).convert('RGBA')


def lin(i, *stops, x2=0, y2=1):
    return f'<linearGradient id="{i}" x1="0" y1="0" x2="{x2}" y2="{y2}">' + ''.join(
        f'<stop offset="{o}" stop-color="{c}" stop-opacity="{a}"/>' for o, c, a in stops) + '</linearGradient>'


BLUR = '<filter id="b" x="-40%" y="-40%" width="180%" height="180%"><feGaussianBlur stdDeviation="{}"/></filter>'

# a big sheet of cream paper in a plum and gold frame, with a soft shadow. Margins: 60 all round
svg(400, 400, '<rect x="62" y="76" width="276" height="276" rx="62" fill="#1c0410" opacity=".62" filter="url(#b)"/>'
    '<rect x="56" y="56" width="288" height="288" rx="66" fill="url(#rim)"/>'
    '<rect x="66" y="66" width="268" height="268" rx="57" fill="#e7a43a"/>'
    '<rect x="71" y="71" width="258" height="258" rx="52" fill="#6b1f3d"/>'
    '<rect x="75" y="75" width="250" height="250" rx="48" fill="url(#p)"/>'
    '<rect x="78" y="78" width="244" height="244" rx="45" fill="none" stroke="#fff" stroke-opacity=".7" stroke-width="3"/>',
    BLUR.format(17) + lin('rim', (0, '#7c2446', 1), (1, '#4a1029', 1)) + lin('p', (0, '#fff9ea', 1), (1, '#fbecd0', 1))).save(OUT + 'panel.png')

# a raised card, white so the stylesheet can tint it
svg(128, 128, '<rect x="4" y="8" width="120" height="118" rx="30" fill="#b9aea6"/><rect x="4" y="3" width="120" height="115" rx="30" fill="url(#c)"/>'
    '<rect x="7" y="6" width="114" height="109" rx="27" fill="none" stroke="#fff" stroke-opacity=".75" stroke-width="3"/>',
    lin('c', (0, '#ffffff', 1), (1, '#f3efec', 1))).save(OUT + 'card.png')
# a glossy button, also tinted
svg(192, 144, '<rect x="6" y="10" width="180" height="130" rx="46" fill="#8d8d8d"/><rect x="6" y="4" width="180" height="124" rx="46" fill="url(#c)"/>'
    '<rect x="10" y="8" width="172" height="116" rx="42" fill="none" stroke="#fff" stroke-opacity=".55" stroke-width="4"/>'
    '<path d="M52 16H140C160 16 172 28 172 46V52C150 60 42 60 20 52V46C20 28 32 16 52 16z" fill="#fff" opacity=".38"/>',
    lin('c', (0, '#f4f4f4', 1), (1, '#d2d2d2', 1))).save(OUT + 'button.png')
# the glowing ring that follows the controller
svg(160, 160, '<rect x="22" y="22" width="116" height="116" rx="38" fill="none" stroke="#ffb71c" stroke-width="18" opacity=".75" filter="url(#b)"/>'
    '<rect x="22" y="22" width="116" height="116" rx="38" fill="none" stroke="#fff3c4" stroke-width="9"/>'
    '<rect x="22" y="22" width="116" height="116" rx="38" fill="none" stroke="#ffbd2b" stroke-width="5"/>', BLUR.format(7)).save(OUT + 'ring.png')
# a ribbon with folded tails for page titles. Middle 120 px stretch
svg(480, 150, '<path d="M4 40H120V134H4L34 87z" fill="#7a0f3d"/><path d="M476 40H360V134H476L446 87z" fill="#7a0f3d"/>'
    '<path d="M72 112V134L120 112zM408 112V134L360 112z" fill="#4c0625"/>'
    '<rect x="72" y="10" width="336" height="104" rx="12" fill="url(#r)"/><path d="M84 20H396M84 103H396" stroke="#ffcf6b" stroke-width="4" stroke-linecap="round" stroke-dasharray="1 0"/>',
    lin('r', (0, '#d93574', 1), (1, '#ab1552', 1))).save(OUT + 'ribbon.png')
# a soft round plate behind icons, tinted
svg(128, 128, '<circle cx="64" cy="66" r="60" fill="#9c9c9c"/><circle cx="64" cy="62" r="60" fill="url(#d)"/><circle cx="64" cy="62" r="56" fill="none" stroke="#fff" stroke-opacity=".5" stroke-width="4"/>',
    '<radialGradient id="d" cx=".5" cy=".3" r=".8"><stop offset="0" stop-color="#fff"/><stop offset="1" stop-color="#cfcfcf"/></radialGradient>').save(OUT + 'disc.png')
# a folder tab, flat at the bottom, tinted
svg(160, 112, '<path d="M4 112V44C4 20 20 4 44 4H116C140 4 156 20 156 44V112z" fill="url(#t)"/><path d="M7 112V44C7 22 22 7 44 7H116C138 7 153 22 153 44V112" fill="none" stroke="#fff" stroke-opacity=".5" stroke-width="3"/>',
    lin('t', (0, '#ffffff', 1), (1, '#f2f2f2', 1))).save(OUT + 'tab.png')
# dark gradients that keep text readable over the farm
x = np.linspace(1, 0, 512); a = (np.clip(x, 0, 1) ** 1.5 * 232).astype(np.uint8)
im = np.zeros((8, 512, 4), np.uint8); im[..., :3] = (36, 6, 22); im[..., 3] = a; Image.fromarray(im).save(OUT + 'fadeL.png')
y = np.linspace(0, 1, 256); a = (y ** 1.6 * 215).astype(np.uint8)
im = np.zeros((256, 8, 4), np.uint8); im[..., :3] = (36, 6, 22); im[..., 3] = a[:, None]; Image.fromarray(im).save(OUT + 'fadeB.png')
# drifting beets behind the menus
beet = Image.open(os.path.join(HERE, '../game/Assets/Resources/Icons/beet.png')).convert('RGBA').resize((74, 74), Image.LANCZOS)
wh = Image.new('RGBA', beet.size, (255, 255, 255, 0)); wh.putalpha(beet.getchannel('A'))
t = Image.new('RGBA', (256, 256), (255, 255, 255, 0))
t.alpha_composite(wh.rotate(18, Image.BICUBIC), (27, 27)); t.alpha_composite(wh.rotate(-22, Image.BICUBIC), (155, 155)); t.save(OUT + 'pattern.png')
print('ui art', len(os.listdir(OUT)))
