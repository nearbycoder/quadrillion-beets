"""python guide/sheet.py first last: pages side by side in build/guide/sheet.jpg, to check them by eye."""
import sys, subprocess, glob, os
from PIL import Image
a, b = int(sys.argv[1]), int(sys.argv[2])
w = int(sys.argv[3]) if len(sys.argv) > 3 else 660
for f in glob.glob('build/guide/out/*'): os.remove(f)
subprocess.run(['pdftoppm', '-r', str(round(w / 8.5)), '-f', str(a), '-l', str(b), '-jpeg', 'build/guide/raw.pdf', 'build/guide/out/p'])
P = [Image.open(f) for f in sorted(glob.glob('build/guide/out/*'))]
W = Image.new('RGB', (sum(p.width + 6 for p in P), max(p.height for p in P)), '#333')
x = 0
for p in P: W.paste(p, (x, 0)); x += p.width + 6
W.save('build/guide/sheet.jpg', quality=88)
