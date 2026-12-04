"""Builds the strategy guide. See guide/README.md."""
import os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

SHORT = dict(garden='Garden', hub='Farmyard', meadow='Meadow', maze='Maze', terraces='Terraces', bluffs='Bluffs', hollow='Hollow', gate='Gate', secret='Secret Patch')
SITE = 'nearbycoder.github.io/quadrillion-beets'
COL = dict(intro=('#c8174f', '#7c0b31', '#ffe4ec', '#ff5d8f', '#ffc93c'), garden=('#12907f', '#07564b', '#dcf7f1', '#4fd6bf', '#ffd84a'), hub=('#d2321f', '#7d170b', '#ffe6df', '#ff7a58', '#ffc93c'),
           meadow=('#5b9a12', '#335c05', '#ecf8d4', '#a8dc3c', '#ffd84a'), maze=('#d98800', '#7d4b00', '#fff0cc', '#ffc62e', '#ff8a3c'), terraces=('#c9541c', '#7a2c08', '#ffe8da', '#ff9a52', '#8fd14a'),
           bluffs=('#1479c9', '#084677', '#ddf0ff', '#55bdfc', '#8fe0a0'), hollow=('#6a35b8', '#3a1670', '#eee3ff', '#a678f0', '#37cfe0'), gate=('#a81242', '#5c0622', '#ffe2ea', '#ff7c9c', '#ffcf4a'),
           secret=('#8d6a0c', '#513b02', '#fff4cf', '#ffd54a', '#9bd36a'), full=('#b01284', '#640648', '#ffe1f5', '#ff79cd', '#ffd84a'))
pages, refs, OLD = [], {}, {}
def page(html, ch='intro', tab='', ref=None, title=None, bg=True, style='', chrome=True):
    i = len(pages) + 1
    if ref: refs[ref] = i
    c = COL[ch]
    side = 'left' if i % 2 == 0 else 'right'
    fur = (f'<div class="tab">{tab.upper()}</div><div class="foot">QUADRILLION BEETS STRATEGY GUIDE</div><div class="no">{i}</div>' if chrome else '')
    pages.append(dict(title=title, html=f'<section class="page {side}" id="p{i}" style="--c:{c[0]};--d:{c[1]};--l:{c[2]};{f"background-image:url({paper(ch, c[3], c[4])});" if bg else ""}{style}">{html}{fur}</section>'))
def P(ref, word='page '): return f'<a class="pgref" href="#p{OLD.get(ref, 1)}">{word}{OLD.get(ref, "??")}</a>'
def prof(pose, title, text, size=120, right=False, style=''):
    return f'<div class="prof {"r" if right else ""}" style="{style}"><img src="{cut("prof_" + pose)}" style="height:{size}px" alt="Professor Root"><div class="tip"><h3>{title}</h3>{text}</div></div>'
def k(*s): return ' '.join(f'<span class="k">{x}</span>' for x in s)
def pk(*s): return ' '.join(f'<span class="k p">{x}</span>' for x in s)
def ph(name, w, h=None, cls='', crop=None, px=None, inner='', style=''):
    h = h or w * 9 / 16
    return f'<div class="ph {cls}" style="width:{w}px;height:{h:.0f}px;{style}"><img src="{pic(name, px or int(w * 2), crop, w / h)}" alt="">{inner}</div>'
def code(c): return c[1:] if c[0] == 'X' else '$' if c == 'P' else c
def pin(c): return f'<i class="pin {c[0]}">{code(c)}</i>'
def pins(c): return f'<i class="pin s {c[0]}">{code(c)}</i>'

# ---- everything there is to find, in the order the island is explored --------------------------------------
fig, chest, target, coins, robot, fount, sell = (kind(x) for x in ('figurine', 'chest', 'target', 'coins', 'robot', 'fountain', 'sell'))
FIG = [('Farmer Beet', 'hub', 'By the rail fence behind the barn, on its north side.'), ('Chef Beet', 'meadow', 'Under a tree on the north shore, east of field 5.'),
       ('Beet Cactus', 'maze', 'The north-west corner of the maze. Use the north-east entrance.'), ('Pirate Beet', 'maze', 'In a bare patch on the south-east side of field 2.'),
       ('Viking Beet', 'terraces', 'Walk west from the lift to the cliff top. Under a tree.'), ('Ninja Beet', 'terraces', 'East end of field 1, behind the stone wall by the cliff.'),
       ('Wizard Beet', 'bluffs', 'South end of the far mesa, beside a bush.'), ('Astronaut Beet', 'hollow', 'South-east of the cave, by the tallest purple crystal.'),
       ('King Beet', 'gate', 'In the beets just south of the well you arrive by.'), ('Golden Beet', 'secret', 'Against the rocks on the far side of the Secret Patch.')]
CH = [('hub', 'Inside the barn, between the figurine shelf and the lever.'), ('hub', 'Behind a bush on the north fence, east of the meadow gate.'), ('hub', 'Under the pink trees at the south hedge.'),
      ('garden', 'Behind the mossy boulder at the west cliff.'), ('meadow', 'In the trees south-west of field 1.'), ('meadow', 'North shore, behind a bush, east of the Chef Beet.'),
      ('meadow', 'Long grass by the beach, west of field 5.'), ('maze', 'Under a pink tree, north of field 2.'), ('maze', 'The grass between the rock wall and the maze.'),
      ('maze', 'Just inside the north-east entrance of the maze.'), ('terraces', 'Open grass at the top, south of field 4.'), ('terraces', 'On the beach below the east end of the terraces.'),
      ('bluffs', 'On the beach at the north edge, under the rock wall.'), ('bluffs', 'In the beets on the far mesa, near the radio.'), ('hollow', 'East edge of field 2, deep in the beets.'),
      ('hollow', 'West edge of field 1, against the wall.'), ('gate', 'In field 1, west of the north pylon.'), ('gate', 'In field 2, east of the south pylon.')]
TG = [('hub', 'Inside the barn, high on the east wall. Look up!'), ('hub', 'Under a balloon beside the silo.'), ('garden', 'A balloon by the west cliff.'), ('meadow', 'A post on the north shore, behind field 5.'),
      ('meadow', 'A balloon over the trees in the south-west corner.'), ('meadow', 'A balloon by the rock wall on the east side.'), ('maze', 'A post in the woods east of the maze.'), ('maze', 'A balloon right over the middle of the maze.'),
      ('terraces', 'A balloon above the rock wall to the north.'), ('terraces', 'A balloon off the south cliff, over the beach.'), ('bluffs', 'A balloon above the rock wall to the west.'), ('bluffs', 'A post in the woods, far south-east.'),
      ('bluffs', 'A post on the far mesa, beside the radio.'), ('hollow', 'A balloon by the east wall.'), ('hollow', 'A balloon in the south-west, behind the spikes.'), ('gate', 'A balloon over the sea, north of the island.'),
      ('gate', 'A balloon in the trees, south of the Great Gate.'), ('maze', 'A balloon just off the north beach, beyond field 3.'), ('gate', 'A balloon over the sea, west of the arrival well.')]
CO = ['hub', 'garden', 'garden', 'meadow', 'meadow', 'maze', 'maze', 'terraces', 'terraces', 'bluffs', 'bluffs', 'hollow', 'gate']
ROB = ['meadow'] * 3 + ['maze'] * 3 + ['terraces'] * 2 + ['bluffs'] * 3 + ['hollow'] * 2 + ['gate'] * 3
FO = ['hub', 'meadow', 'maze', 'terraces', 'bluffs', 'hollow', 'gate']
ZONE = dict(garden=0, meadow=1, maze=2, terraces=3, bluffs=4, hollow=5, gate=6, secret=7)
NAME = dict(garden='Sunken Garden', hub='The Farmyard', meadow='Barnside Meadow', maze='The Hay Maze', terraces='Terrace Steps', bluffs='Sea Bluffs', hollow='Root Hollow', gate='The Great Gate', secret='Secret Patch')
REWARD = dict(speed='Movement +6%', harvest='Harvest speed +6%', income='Income +3%', power='Pull power +6%', propeller='A propeller', bigincome='Income +15%')
KEY = {0: 'Garden key', 3: 'Maze key', 9: 'Terrace key', 12: 'Bluffs key'}
def flds(ch): return [f for f in FIELDS if f['zone'] == ZONE.get(ch, -1)]
def reward(f): return KEY.get(f['id']) or REWARD[f['reward']]
for a, b in ((FIG, fig), (CH, chest), (TG, target), (CO, coins), (ROB, robot), (FO, fount)): assert len(a) == len(b)
BEETS = sum(f['count'] for f in FIELDS)
BUFF = dict(speed=('Swift water', 'Run 40% faster'), income=('Golden water', 'Beets sell for 20% more'), harvest=('Wild water', 'Harvest 40% faster'))

def area_pins(ch, more=()):
    out = [(f'F{i + 1}', fig[i]['x'], fig[i]['z']) for i, f in enumerate(FIG) if f[1] == ch]
    out += [(f'C{i + 1}', chest[i]['x'], chest[i]['z']) for i, f in enumerate(CH) if f[0] == ch]
    out += [(f'T{i + 1}', target[i]['x'], target[i]['z']) for i, f in enumerate(TG) if f[0] == ch]
    out += [('P', coins[i]['x'], coins[i]['z']) for i, f in enumerate(CO) if f == ch]
    out += [('R', robot[i]['x'], robot[i]['z']) for i, f in enumerate(ROB) if f == ch]
    out += [('W', fount[i]['x'], fount[i]['z']) for i, f in enumerate(FO) if f == ch]
    out += [('S', s['x'], s['z']) for s in sell if int(s['zone']) == ZONE.get(ch, -1)]
    return out + list(more)
LEG = [('F', 'Figurine'), ('C', 'Chest'), ('T', 'Target'), ('P', 'Coins'), ('K', 'Key or prize'), ('R', 'Broken robot'), ('S', 'Beet chute'), ('W', 'Fountain')]
def legend(ps, extra=()):
    have = {p[0][0] for p in ps}
    return '<div class="legend">' + ''.join(f'<span>{pins(c)}{t}</span>' for c, t in LEG if c in have) + ''.join(f'<span>{pins(c)}{t}</span>' for c, t in extra) + '</div>'

def small(code, img, title, text, worth='', crop=None):
    return f'<div class="card">{pin(code)}{f"<span class=w>{worth}</span>" if worth else ""}<img src="{pic(img, 490, crop)}" alt=""><div class="t"><h3>{title}</h3>{text}</div></div>'
def figure(i, w):
    nm, ch, text = FIG[i]
    return (f'<div class="card" style="flex-direction:row;height:{w}px;border-width:3px">{pin(f"F{i + 1}")}<div class="pr" style="flex:none;width:{w * 1.7:.0f}px"><img style="height:100%;border:0" src="{pic(f"figw{i}", 680, (.5, .5, .74), 1.7)}" alt=""><span class="ring"></span><span class="here">HERE!</span></div>'
            f'<img style="width:{w * 1.06:.0f}px;height:100%;aspect-ratio:auto;border:0;border-left:3px solid #2c0a18;flex:none" src="{pic(f"fig{i}", 420, (.5, .52, .4), 1.06)}" alt=""><div class="t" style="flex:1;border-left:3px solid #2c0a18;padding:12px 14px;font-size:13px;line-height:1.35"><span class="kick" style="font-size:11px;padding:4px 8px;margin-bottom:7px">FIGURINE {i + 1} OF 10</span><h3 style="font-size:23px;margin-bottom:4px">{nm}</h3>{text}</div></div>')
def finds(ch, what='CT'):
    o = []
    if 'C' in what: o += [small(f'C{i + 1}', f'chest{i}', 'Treasure chest', c[1], f'{n(float(chest[i]["coins"]))} coins', (.5, .5, .78)) for i, c in enumerate(CH) if c[0] == ch]
    if 'T' in what: o += [small(f'T{i + 1}', f'target{i}', 'Target', c[1], '', (.5, .45, .8)) for i, c in enumerate(TG) if c[0] == ch]
    return o

def opener(ch, art, kicker, title, intro, steps, tip, facts, ref=None, size=66, top=470, ink=('#fff6c8', '#ffc21a'), pose='point', strip=()):
    f = ''.join(f'<div><b>{a}</b>{b}</div>' for a, b in facts)
    h = (len(steps) + 1) // 2
    ol = ''.join('<ol class="steps">' + ''.join(f'<li data-n="{o + i + 1}">{x}</li>' for i, x in enumerate(part)) + '</ol>' for o, part in ((0, steps[:h]), (h, steps[h:])))
    pics = ''.join(ph(a, 234, 128, crop=c, cls=t) for (a, c), t in zip(strip, ('tl', 'tr', 'tl')))
    page(f'''<div style="position:absolute;inset:0 0 auto 0;height:{top}px;border-bottom:5px solid #2c0a18;background:url({pic(art, 1400, (.5, .5, 1), 816 / top)}) center/cover"></div>
<div style="position:absolute;left:38px;top:{top - 40 - size * (title.count(chr(10)) + 1) * .95 - 26:.0f}px"><span class="kick">{kicker}</span>{T(title, size, *ink, rot=-2, tag="h1")}</div>
<div class="in" style="top:{top + 16}px"><div class="facts">{f}</div><p style="font-size:14.2px;line-height:1.36;margin:10px 0 11px">{intro}</p>
<div class="row" style="gap:22px">{ol}</div><div class="row" style="margin-top:4px;gap:13px">{pics}</div></div>
<div style="position:absolute;left:44px;right:52px;bottom:46px">{prof(pose, tip[0], tip[1], 112)}</div>''', ch, title.replace('\n', ' '), ref or ch, title.replace('\n', ' ').title())

def ftable(ch):
    F = flds(ch)
    return ('<table><tr><th>Field</th><th class="r">Beets</th><th>Prize for clearing it</th></tr>' + ''.join(
        f'<tr><td><b>{f["num"]}</b></td><td class="r">{f["count"]:,}</td><td>{reward(f)}{"  <b>(opens the way on!)</b>" if f["reward"] == "key" else ""}</td></tr>' for f in F) + '</table>')
def rtable(ch):
    R = [r for r, c in zip(robot, ROB) if c == ch]
    S = sorted(float(s['cost']) for s in sell if int(s['zone']) == ZONE[ch])
    job = dict(Plucker='Pulls up beets', Collector='Packs loose beets into crates', Hauler='Carries crates to a chute')
    rows = ''.join(f'<tr><td>{r["type"]}</td><td>{job[r["type"]]}</td><td class="r">{n(float(r["cost"]))}</td></tr>' for r in R)
    paid = [n(x) for x in S if x]
    if paid: rows += f'<tr><td>{"Chutes" if len(paid) > 1 else "Chute"}</td><td>{len(S) - len(paid)} free, {len(paid)} to buy</td><td class="r">{" / ".join(paid) if len(set(paid)) > 1 else paid[0] + (" each" if len(paid) > 1 else "")}</td></tr>'
    return f'<table><tr><th>For sale</th><th>What it does</th><th class="r">Coins</th></tr>{rows}</table>'
def mappage(ch, title, more=(), labels=(), extra=(), tail='', mapname=None, route=''):
    ps = area_pins(ch, more)
    page(f'<div class="in">{T(title, 40, rot=-1)}<div style="margin:6px -4px 0">{pinmap(mapname or ch, ps, flds(ch), 736, labels, route)}</div>{legend(ps, extra)}'
         f'<div class="row"><div class="f1">{ftable(ch)}</div><div class="f1">{rtable(ch)}</div></div>{tail}</div>', ch, NAME[ch], ch + '_map')

exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'pages.py')).read())

def build():
    global OLD
    for _ in range(2):                                    # twice, so that every page knows the number of every other page
        OLD = dict(refs)
        pages.clear(); refs.clear()
        write()
    html = '<!doctype html><html lang="en"><meta charset="utf-8"><title>Quadrillion Beets: The Complete Strategy Guide</title><link rel="stylesheet" href="../../guide/style.css"><body>' + ''.join(p['html'] for p in pages) + '</body></html>'
    open(B + 'guide.html', 'w').write(html)
    json.dump([(p['title'], i) for i, p in enumerate(pages) if p['title']], open(B + 'outline.json', 'w'))
    print(len(pages), 'pages')
if __name__ == '__main__': build()
