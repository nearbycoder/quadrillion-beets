const $ = id => document.getElementById(id), still = matchMedia('(prefers-reduced-motion: reduce)').matches;

// The beets along the ground can be pulled up. They grow back.
const row = $('row'), rnd = (a, b) => a + Math.random() * (b - a);
let left = 86396;
try { left = +localStorage.beetsLeft || left; } catch {}
$('left').textContent = left.toLocaleString('en-US');
function pull(b) {
  if (b.classList.contains('out')) return;
  b.classList.remove('in');
  b.style.setProperty('--fly', rnd(-260, 260) + '%');
  b.style.setProperty('--spin', rnd(-500, 500) + 'deg');
  b.classList.add('out');
  left--;
  $('left').textContent = left.toLocaleString('en-US');
  const n = 86396 - left;
  $('say').textContent = n < 10 ? 'beets to go.' : n < 25 ? 'beets to go. The game has a vacuum.' : 'beets to go. The game has robots.';
  try { localStorage.beetsLeft = left; } catch {}
  setTimeout(() => { b.classList.remove('out'); b.classList.add('in'); }, rnd(3500, 7000));
}
function plant() {
  const gap = Math.min(150, Math.max(66, innerWidth * .094)), n = Math.ceil(innerWidth / gap) + 1;
  row.replaceChildren(...Array.from({ length: n }, (_, i) => {
    const b = document.createElement('div');
    b.className = 'beet';
    b.style.cssText = `left:${(i + rnd(-.1, .1)) * gap}px;--tilt:${rnd(-6, 6)}deg;scale:${rnd(.88, 1.08)}`;
    b.innerHTML = `<img src="img/beet${1 + i % 3}.webp" alt="">`;
    b.onclick = () => pull(b);
    return b;
  }));
}
plant();
let wide = innerWidth;
addEventListener('resize', () => { if (innerWidth !== wide) { wide = innerWidth; plant(); } });

// Clips load and play only while they are on screen.
const seen = new IntersectionObserver(l => l.forEach(({ target: v, isIntersecting: on }) => {
  if (on && !v.src) v.src = v.dataset.src;
  if (on && !still) v.play().catch(() => {}); else v.pause();
}), { rootMargin: '120px' });
document.querySelectorAll('.farm video').forEach(v => seen.observe(v));
if (still) document.querySelector('.sky').pause();

// The game, in the page.
$('start').onclick = () => {
  if (matchMedia('(pointer: coarse)').matches || /Xbox/.test(navigator.userAgent)) return location.assign('play/'); // phones, tablets and consoles need the whole screen
  const f = Object.assign(document.createElement('iframe'), { src: 'play/', title: 'Quadrillion Beets', allow: 'fullscreen; gamepad; autoplay' });
  $('screen').replaceChildren(f);
  const b = Object.assign(document.createElement('button'), { className: 'btn quiet full', textContent: 'Full screen' });
  b.onclick = () => { f.requestFullscreen?.(); f.focus(); };
  if (f.requestFullscreen) $('screen').after(b);
  $('screen').scrollIntoView({ block: 'center' });
  f.onload = () => f.focus();
};

// Point at the right download.
const u = navigator.userAgent, os = /Android/i.test(u) ? 'android' : /Windows/.test(u) ? 'windows' : /Macintosh/.test(u) && navigator.maxTouchPoints < 2 ? 'mac' : /Linux/.test(u) ? 'linux' : '';
const mine = document.querySelector(`[data-os="${os}"]`);
if (mine) {
  mine.classList.add('mine');
  if (os === 'android') {
    $('get').href = '#android-test';
    $('get').textContent = 'Playtest on Android';
  } else {
    $('get').href = mine.querySelector('a').href;
    $('get').textContent = mine.querySelector('a').textContent;
  }
}

// One-tap copy for DroidDeck's Add -> GitHub flow.
document.querySelectorAll('[data-copy]').forEach(btn => {
  const label = btn.textContent;
  btn.addEventListener('click', () => {
    const text = btn.dataset.copy;
    const done = () => {
      btn.textContent = 'Copied ' + text;
      btn.classList.add('copied');
      clearTimeout(btn._t);
      btn._t = setTimeout(() => { btn.textContent = label; btn.classList.remove('copied'); }, 2400);
    };
    if (navigator.clipboard?.writeText) navigator.clipboard.writeText(text).then(done, () => {
      const ta = Object.assign(document.createElement('textarea'), { value: text, style: 'position:fixed;opacity:0' });
      document.body.append(ta); ta.select(); try { document.execCommand('copy'); } catch {} ta.remove(); done();
    });
    else {
      const ta = Object.assign(document.createElement('textarea'), { value: text, style: 'position:fixed;opacity:0' });
      document.body.append(ta); ta.select(); try { document.execCommand('copy'); } catch {} ta.remove(); done();
    }
  });
});
