# /// script
# requires-python = ">=3.10"
# dependencies = ["dmgbuild==1.6.7", "Pillow>=11,<13"]
# ///
"""Build the Finder installer window from the same artwork as the game menus."""

import argparse
import plistlib
import tempfile
from pathlib import Path

import dmgbuild
from PIL import Image, ImageChops, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "game/Assets/UI/Art"
WINDOW = (680, 430)
GAME_ICON = (184, 271)
FOLDER_ICON = (496, 271)
SCALE = 2
LANCZOS = Image.Resampling.LANCZOS


def sprite(path):
    with Image.open(path) as image:
        return image.convert("RGBA")


def scaled(pair):
    return tuple(value * SCALE for value in pair)


def tinted(image, color):
    rgb = ImageChops.multiply(image.convert("RGB"), Image.new("RGB", image.size, color))
    rgb.putalpha(image.getchannel("A"))
    return rgb


def menu_panel(size):
    # Match the nine-slice borders and half-scale corners in the Unity stylesheet.
    panel = sprite(UI / "panel.png")
    margin = 150
    source = (0, margin, panel.width - margin, panel.width)
    width, height = scaled(size)
    xs = (0, margin, width - margin, width)
    ys = (0, margin, height - margin, height)
    result = Image.new("RGBA", (width, height))
    for row in range(3):
        for col in range(3):
            tile = panel.crop((source[col], source[row], source[col + 1], source[row + 1]))
            result.paste(tile.resize((xs[col + 1] - xs[col], ys[row + 1] - ys[row]), LANCZOS),
                         (xs[col], ys[row]))
    return result


def background(directory):
    canvas = ImageOps.fit(sprite(ROOT / "site/media/hero.jpg"), scaled(WINDOW), method=LANCZOS)
    logo = sprite(ROOT / "art/logo.png")
    logo.thumbnail(scaled((300, 140)), LANCZOS)
    canvas.alpha_composite(logo, ((canvas.width - logo.width) // 2, 16 * SCALE))
    canvas.alpha_composite(menu_panel((662, 270)), scaled((9, 151)))

    ribbon = sprite(UI / "ribbon.png").resize(scaled((504, 61)), LANCZOS)
    canvas.alpha_composite(ribbon, scaled((88, 151)))
    draw = ImageDraw.Draw(canvas)
    font = ImageFont.truetype(str(ROOT / "game/Assets/Fonts/Fredoka-SemiBold.ttf"), 21 * SCALE)
    draw.text(scaled((340, 175)), "Drag the game into Applications", font=font, anchor="mm",
              fill="#fff7df", stroke_width=1, stroke_fill="#7c1c45")

    tile = tinted(sprite(UI / "card.png"), "#ffecd0").resize(scaled((168, 148)), LANCZOS)
    for x, y in (GAME_ICON, FOLDER_ICON):
        canvas.alpha_composite(tile, scaled((x - 84, y - 60)))
    arrow = sprite(ROOT / "game/Assets/Resources/Icons/arrow.png").transpose(Image.Transpose.ROTATE_270)
    arrow = arrow.crop(arrow.getbbox()).resize(scaled((43, 40)), LANCZOS)
    canvas.alpha_composite(tinted(arrow, "#8b244a"), scaled((337, GAME_ICON[1] - 18)))
    canvas.alpha_composite(tinted(arrow, "#d82d6d"), scaled((337, GAME_ICON[1] - 21)))
    for x, radius in ((300, 3), (312, 4), (326, 5)):
        y = GAME_ICON[1]
        draw.ellipse((*scaled((x - radius, y - radius)), *scaled((x + radius, y + radius))), fill="#c33164")

    image = canvas.convert("RGB")
    base = directory / "farm.png"
    image.resize(WINDOW, LANCZOS).save(base, dpi=(72, 72))
    image.save(directory / "farm@2x.png", dpi=(144, 144))
    return base


def build(app, output):
    with (app / "Contents/Info.plist").open("rb") as file:
        icon = plistlib.load(file)["CFBundleIconFile"]
    with tempfile.TemporaryDirectory() as temporary:
        settings = {
            "format": "UDZO",
            "filesystem": "HFS+",
            "files": [str(app)],
            "symlinks": {"Applications": "/Applications"},
            "icon": str(app / "Contents/Resources" / icon),
            "icon_locations": {app.name: GAME_ICON, "Applications": FOLDER_ICON},
            "window_rect": ((180, 120), WINDOW),
            "background": str(background(Path(temporary))),
            "default_view": "icon-view",
            "icon_size": 96,
            "text_size": 14,
            "show_toolbar": False,
            "show_sidebar": False,
        }
        dmgbuild.build_dmg(str(output), "Quadrillion Beets", settings=settings)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("app", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    build(args.app.resolve(), args.output.resolve())
