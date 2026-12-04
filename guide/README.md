# Strategy guide

This folder makes [`site/strategy-guide.pdf`](../site/strategy-guide.pdf). Prices, counts and map pins come straight from the game's own files, so they stay right when the game changes.

You need [uv](https://docs.astral.sh/uv/), Google Chrome and a Mac build of the game.

1. Take the screenshots. The game opens, takes 148 pictures and closes.

   ```sh
   mkdir -p build/guide/shots
   "build/Quadrillion Beets.app/Contents/MacOS/Quadrillion Beets" -batchmode -shots "$PWD/guide/shots.txt" -out "$PWD/build/guide/shots"
   ```

2. Build the PDF.

   ```sh
   guide/make.sh
   ```

3. Check that nothing runs off a page.

   ```sh
   guide/check.sh
   ```

If the island changes, delete `build/guide/img` before building so the maps are painted again.

| File | What |
| --- | --- |
| `pages.py` | The words and layout of every page |
| `build.py` | Page parts, and the directions to every collectible |
| `kit.py` | Game data, maps, lettering and pictures |
| `style.css` | The look |
| `art/` | Paintings |
| `shots.txt` | Where to stand for each screenshot |
