"""The pieces every page of the strategy guide is made from: pictures, lettering, map pins and the game's own data."""
import json, math, os, re
import numpy as np
from fontTools.ttLib import TTFont
from fontTools.pens.svgPathPen import SVGPathPen
from PIL import Image, ImageEnhance, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
B = ROOT + '/build/guide/'
os.makedirs(B + 'img', exist_ok=True)

# ---- the game's data ------------------------------------------------------------------------------------
ITEMS = json.load(open(ROOT + '/game/Assets/Editor/placements.json'))['items']
META = json.load(open(ROOT + '/game/Assets/Resources/World/meta.json'))
FIELDS, ZONES = META['fields'], META['zones']
def kind(k): return [dict(i, **{p['k']: p['v'] for p in i['p']}) for i in ITEMS if i['k'] == k]
CS = open(ROOT + '/game/Assets/Scripts/Game/Upgrades.cs').read()

def upgrades():
    out, body = [], CS[CS.index('static Upgrades()'):CS.index('public static IEnumerable')]
    num = lambda s: [float(x.strip().rstrip('f')) for x in s.split(',')]
    for m in re.finditer(r'G\((.*?)\);|U\((".*?)\);', re.sub(r'//.*', '', body), re.S):
        if m[1]:
            a = re.findall(r'"([^"]*)"|,\s*(\d+)\s*$', m[1], re.S)
            s = [x[0] for x in a if x[0]]
            out.append(dict(id=s[0], tab=s[1], name=s[2], icon=s[3], ability=s[4] if len(s) > 4 else '', about=s[5] if len(s) > 5 else '',
                            souls=int(next((x[1] for x in a if x[1]), 0)), ups=[]))
        else:
            s, v = re.findall(r'"([^"]*)"', m[2]), re.findall(r'A\(([^)]*)\)', m[2])
            out[-1]['ups'].append(dict(id=s[0], name=s[1], icon=s[2], desc=s[3], unit=s[4], v=num(v[0]), cost=num(v[1])))
    return out
GROUPS = upgrades()
AWARDS = re.findall(r'new Ach\("(\w+)", "([^"]+)", "([^"]+)"\)', CS)
def n(x): return f'{x:,.0f}' if x == int(x) else f'{x:,.2f}'.rstrip('0') if x < 10 else f'{x:,.1f}'

# ---- pictures -------------------------------------------------------------------------------------------
def pic(name, w=700, crop=None, ratio=16 / 9, pop=1.08):
    """A screenshot, trimmed to (middle x, middle y, share of the width) and made a little punchier for print."""
    src = next(p for p in (f'{B}shots/{name}.png', f'{B}shots/{name}.jpg', f'{B}img/{name}.jpg', f'{ROOT}/guide/art/{name}.webp', f'{ROOT}/site/media/{name}.jpg') if os.path.exists(p))
    key = re.sub(r'\W+', '_', f'{name}_{w}_{crop}_{ratio:.2f}')
    out = f'{B}img/p_{key}.jpg'
    if not os.path.exists(out) or os.path.getmtime(out) < os.path.getmtime(src):
        im = Image.open(src).convert('RGB')
        W, H = im.size
        cx, cy, k = crop or (.5, .5, 1)
        cw = W * k
        ch = cw / ratio
        if ch > H: cw, ch = cw * H / ch, H
        x, y = min(max(cx * W - cw / 2, 0), W - cw), min(max(cy * H - ch / 2, 0), H - ch)
        im = im.crop((int(x), int(y), int(x + cw), int(y + ch)))
        if im.size[0] > w: im = im.resize((w, round(w / ratio)), Image.LANCZOS)
        im = ImageEnhance.Color(ImageEnhance.Brightness(im).enhance(1.03)).enhance(pop).filter(ImageFilter.UnsharpMask(1, 35, 3))
        im.save(out, quality=76, optimize=True, progressive=True)
    return 'img/' + os.path.basename(out)

def cut(name, h=620):
    """Painted art with a see-through background."""
    out = f'{B}img/c_{name}_{h}.png'
    if not os.path.exists(out):
        im = Image.open(f'{ROOT}/guide/art/{name}.webp').convert('RGBA')
        im = im.crop(im.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox())
        im.thumbnail((h * 2, h), Image.LANCZOS)
        im.save(out)
    return 'img/' + os.path.basename(out)

def icon(name): return f'../../game/Assets/Resources/Icons/{name}.png'

def paper(name, a, b):
    """The page behind everything: cream paper with the chapter's colour sweeping in as printed dots."""
    out = f'{B}img/paper_{name}.jpg'
    if not os.path.exists(out) or os.path.getmtime(out) < os.path.getmtime(__file__):
        W, H = 1224, 1584
        y, x = np.mgrid[0:H, 0:W].astype(np.float32)
        c = lambda s: np.array([int(s[i:i + 2], 16) for i in (1, 3, 5)], np.float32)
        img = np.ones((H, W, 3), np.float32) * c('#fff7e3')
        p = 15
        u, v = (x + y) / 2 ** .5, (x - y) / 2 ** .5
        d = np.hypot((u % p) - p / 2, (v % p) - p / 2)
        for col, t in ((a, np.clip(1 - (y - x * .10) / 420, 0, 1)), (b, np.clip(((x * .55 + y) - 1560) / 900, 0, 1))):
            r = t ** .8 * p * .74
            k = np.clip(r - d + .5, 0, 1)[..., None] * .9
            img = img * (1 - k) + c(col) * k
        Image.fromarray(img.astype(np.uint8)).save(out, quality=62, optimize=True)
    return 'img/' + os.path.basename(out)

# ---- lettering ------------------------------------------------------------------------------------------
_F = TTFont(ROOT + '/site/fonts/LilitaOne.woff2')
_G, _M, _U = _F.getGlyphSet(), _F.getBestCmap(), _F['head'].unitsPerEm
def _line(s):
    x, d = 0, []
    for ch in s:
        g = _G[_M.get(ord(ch), _M[ord('?')])]
        p = SVGPathPen(_G, lambda v: f'{v:.0f}')
        from fontTools.pens.transformPen import TransformPen
        g.draw(TransformPen(p, (1, 0, 0, -1, x, 0)))
        d.append(p.getCommands())
        x += g.width + _U * .012
    return ' '.join(d), x
_id = [0]
def T(text, size=56, top='#fff6c8', bot='#ffc21a', line='#3a0a22', edge='#ffffff', rot=0, tag='h2', cls='', mid=False):
    """Fat outlined lettering, as on the front of a game box."""
    _id[0] += 1
    i, k = _id[0], size / _U
    rows = [_line(s) for s in text.split('\n')]
    w, lh = max(r[1] for r in rows) * k, size * .92
    pad = size * .2
    ps = ''.join(f'<path transform="translate({(w - r[1] * k) / 2 if mid else 0:.1f} {size * .74 + j * lh:.1f}) scale({k:.5f})" d="{r[0]}"/>' for j, r in enumerate(rows))
    W, H = w + pad * 2, lh * len(rows) + pad * 1.4
    sw = lambda f: f'stroke-width="{f * _U:.0f}" stroke-linejoin="round"'
    e = f'<g fill="{edge}" stroke="{edge}" {sw(.30)}>{ps}</g>' if edge else ''
    return (f'<{tag} class="T {cls}" style="width:{W:.0f}px;height:{H:.0f}px;{f"transform:rotate({rot}deg);" if rot else ""}"><span>{text.replace(chr(10), " ")}</span>'
            f'<svg width="{W:.0f}" height="{H:.0f}" viewBox="{-pad:.1f} {-pad * .7:.1f} {W:.1f} {H:.1f}" aria-hidden="true"><defs><linearGradient id="g{i}" x1="0" y1="0" x2="0" y2="1">'
            f'<stop offset=".15" stop-color="{top}"/><stop offset=".85" stop-color="{bot}"/></linearGradient></defs>{e}'
            f'<g transform="translate(0 {size * .06:.1f})" fill="{line}" stroke="{line}" {sw(.20)}>{ps}</g><g fill="{line}" stroke="{line}" {sw(.19)}>{ps}</g><g fill="url(#g{i})">{ps}</g></svg></{tag}>')

def burst(text, size=120, fill='#ffde2e', ink='#b3123f', rot=-10, style='', points=16, fs=None):
    P = []
    for j in range(points * 2):
        r = 50 if j % 2 == 0 else 41
        P.append(f'{50 + r * math.sin(j * math.pi / points):.1f},{50 - r * math.cos(j * math.pi / points):.1f}')
    return (f'<div class="burst" style="width:{size}px;height:{size}px;transform:rotate({rot}deg);{style}"><svg viewBox="-2 -2 104 106"><polygon points="{" ".join(P)}" transform="translate(0 3)" fill="#3a0a22"/>'
            f'<polygon points="{" ".join(P)}" fill="{fill}" stroke="#3a0a22" stroke-width="2"/></svg><b style="color:{ink};font-size:{fs or size * .155:.0f}px">{text}</b></div>')

def hat():
    """The farmer's hat again, to lie over the logo as on a real magazine."""
    Image.open(f'{ROOT}/guide/art/front_hat.webp').save(B + 'img/hat.png')
    return 'hat.png'

def qr(url):
    import segno
    m = [list(r) for r in segno.make(url, error='m').matrix]
    return f'<svg viewBox="0 0 {len(m)} {len(m)}" width="100%" height="100%" shape-rendering="crispEdges"><path fill="#2c0a18" d="' + ''.join(f'M{x} {y}h1v1h-1z' for y, r in enumerate(m) for x, v in enumerate(r) if v) + '"/></svg>'

def barcode():
    """A magazine needs one. It reads 86396, the number of beets on the island."""
    L = ['0001101', '0011001', '0010011', '0111101', '0100011', '0110001', '0101111', '0111011', '0110111', '0001011']
    d = [0, 0, 0, 0, 0, 0, 0, 8, 6, 3, 9, 6]
    d = d[1:] + [(10 - (sum(d[1:][::2]) * 3 + sum(d[1:][1::2])) % 10) % 10]
    bits = '101' + ''.join(L[v] for v in d[:6]) + '01010' + ''.join(''.join('10'[int(c)] for c in L[v]) for v in d[6:]) + '101'
    r = ''.join(f'<rect x="{i}" width="1.02" height="{44 if i < 10 or i > 84 or 45 <= i < 50 else 38}"/>' for i, c in enumerate(bits) if c == '1')
    t = ''.join(str(v) for v in d)
    return (f'<div style="position:absolute;right:20px;bottom:14px;width:176px;height:74px;background:#fff;border-radius:5px;padding:7px 10px"><svg viewBox="0 0 95 48" width="156" height="62" preserveAspectRatio="none"><g fill="#111">{r}</g>'
            f'<g style="font:800 8px Nunito" fill="#111"><text x="12" y="47" textLength="30">{t[1:6]}</text><text x="53" y="47" textLength="30">{t[6:11]}</text></g></svg></div>')

# ---- maps -----------------------------------------------------------------------------------------------
from maps import MAPS
STYLE = dict(F=('#ffd21f', '#5b2b00'), C=('#8a4b12', '#fff3d0'), T=('#e11d2e', '#fff'), K=('#111', '#ffd21f'), R=('#1769d2', '#fff'), S=('#0f9d90', '#fff'), W=('#36b7f0', '#06324a'),
             P=('#ffab0a', '#4a1d00'), X=('#7a2bd0', '#fff'), G=('#5c3a1c', '#ffe08a'))
def pinmap(name, pins, fields=(), w=744, labels=(), extra=''):
    """A map with pins on it. Pins that would overlap are nudged apart and keep a line to where they belong."""
    cx, cz, half = MAPS[name]
    h = w * 9 / 16
    k = h / 2 / half
    pos = lambda x, z: (w / 2 + (x - cx) * k, h / 2 - (z - cz) * k)
    P = []
    for code, x, z in pins:
        px, py = pos(x, z)
        P.append([code, px, py, min(max(px, 14), w - 14), min(max(py, 13), h - 13)])
    fl = [(pos(f['x'], f['z']), f['num']) for f in fields]
    for _ in range(300):
        for a in range(len(P)):
            for b in range(a):
                dx, dy = P[a][3] - P[b][3], P[a][4] - P[b][4]
                d = math.hypot(dx, dy) or .1
                if d < 24:
                    m = (24 - d) / 4
                    P[a][3] += dx / d * m; P[a][4] += dy / d * m; P[b][3] -= dx / d * m; P[b][4] -= dy / d * m
            for (fx, fy), _n in fl:
                dx, dy = P[a][3] - fx, P[a][4] - fy
                d = math.hypot(dx, dy) or .1
                if d < 28: P[a][3] += dx / d * (28 - d) / 2; P[a][4] += dy / d * (28 - d) / 2
            P[a][3], P[a][4] = min(max(P[a][3], 14), w - 14), min(max(P[a][4], 13), h - 13)
    s = f'<svg class="over" viewBox="0 0 {w} {h:.0f}">'
    for code, x, y, px, py in P:
        if math.hypot(x - px, y - py) > 8:
            s += f'<path d="M{x:.1f} {y:.1f}L{px:.1f} {py:.1f}" stroke="#fff" stroke-width="4"/><path d="M{x:.1f} {y:.1f}L{px:.1f} {py:.1f}" stroke="#222" stroke-width="1.6"/><circle cx="{x:.1f}" cy="{y:.1f}" r="3" fill="#fff" stroke="#222" stroke-width="1.4"/>'
    s += extra + '</svg>'
    for (fx, fy), num in fl: s += f'<i class="fnum" style="left:{fx:.1f}px;top:{fy:.1f}px">{num}</i>'
    for code, x, y, px, py in P: s += f'<i class="pin {code[0]}" style="left:{px:.1f}px;top:{py:.1f}px">{code[1:] if code[0] == "X" else code if len(code) > 1 else dict(P="$", K="K", S="S").get(code, code)}</i>'
    for text, x, z, st in labels:
        lx, ly = pos(x, z)
        s += f'<i class="mlab" style="left:{lx:.1f}px;top:{ly:.1f}px;{st}">{text}</i>'
    return f'<div class="map" style="width:{w}px;height:{h:.0f}px"><img src="img/map_{name}.jpg" alt="">{s}</div>'

MAZE = 'M20 317h42 M20 275v-42 M20 233v-42 M20 191h42 M20 191v-42 M20 149v-42 M20 107v-42 M20 65h42 M62 317h42 M62 317v-42 M62 275v-42 M62 233h42 M62 191v-42 M62 149h42 M62 107h42 M62 65h42 M104 317h42 M104 275h42 M104 233h42 M104 233v-42 M104 149h42 M104 149v-42 M104 65h42 M146 317h42 M146 275h42 M146 233h42 M146 107h42 M146 65h42 M188 317h42 M188 317v-42 M188 233h42 M188 191h42 M188 149h42 M188 107h42 M188 65h42 M230 317h42 M230 275v-42 M230 191v-42 M230 107h42 M272 317v-42 M272 233v-42 M272 191v-42 M272 149v-42 M272 107v-42'
def maze():
    """Routes through the hay maze, found from its real walls."""
    wall = set()
    for x, y, t, v in re.findall(r'M(\d+) (\d+)([hv])(-?\d+)', MAZE):
        x, y = (int(x) - 20) // 42, (int(y) - 65) // 42
        wall.add(('h', x, y) if t == 'h' else ('v', x, y - 1))
    def go(a, b):
        q, seen = [a], {a: None}
        for c in q:
            if c == b: break
            i, j = c
            for di, dj, w in ((1, 0, ('v', i + 1, j)), (-1, 0, ('v', i, j)), (0, 1, ('h', i, j + 1)), (0, -1, ('h', i, j))):
                m = (i + di, j + dj)
                if 0 <= m[0] < 6 and 0 <= m[1] < 6 and m not in seen and w not in wall:
                    seen[m] = c
                    q.append(m)
        r, c = [], b
        while c: r.append(c); c = seen.get(c)
        return r[::-1]
    return wall, go
