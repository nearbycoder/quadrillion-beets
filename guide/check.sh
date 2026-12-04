#!/bin/bash
# Lists anything that runs off a page, into its footer, or over something else. Also how much room is left at the bottom.
cd "$(dirname "$0")/.."
python3 - <<'PY'
s = open('build/guide/guide.html').read()
js = '''<script>onload=()=>document.fonts.ready.then(()=>{const o=[];
document.querySelectorAll('.page').forEach((p,i)=>{const P=p.getBoundingClientRect(),n=i+1;let low=0;
 const inn=p.querySelector(':scope>.in'); if(!inn) return;
 inn.querySelectorAll('*').forEach(e=>{const r=e.getBoundingClientRect(); if(!r.width||e.closest('svg,.map,.ph,.burst')) return;
  if(r.bottom-P.top>low) low=r.bottom-P.top; if(r.right-P.left>812||r.left-P.left<0) o.push(n+' runs off the side: '+e.className+' '+e.textContent.slice(0,30));});
 const tip=[...p.children].find(e=>e.querySelector&&e.querySelector('.prof')&&e!==inn); const lim=tip?tip.getBoundingClientRect().top-P.top:1020;
 if(low>lim) o.push(n+' TOO LONG by '+Math.round(low-lim)); else if(lim-low>70) o.push(n+' room left: '+Math.round(lim-low));
 p.querySelectorAll('.card,.box,.tip,td').forEach(e=>{if(e.scrollHeight>e.clientHeight+3&&!e.querySelector('.T')) o.push(n+' text cut off: '+e.textContent.trim().slice(0,40)+' '+(e.scrollHeight-e.clientHeight))});});
document.body.innerHTML='<pre>@@'+o.join('\\n')+'@@</pre>'})</script>'''
open('build/guide/check.html', 'w').write(s + js)
PY
"${CHROME:-/Applications/Google Chrome.app/Contents/MacOS/Google Chrome}" --headless --disable-gpu --allow-file-access-from-files --user-data-dir="$(mktemp -d)" --window-size=900,1100 --virtual-time-budget=20000 --dump-dom "file://$PWD/build/guide/check.html" 2>/dev/null | python3 -c "import sys,html; s=sys.stdin.read(); print(html.unescape(s.split('@@')[-2]) if '@@' in s else s[-500:])"
