"""Records new takes of the game's sound effects with ElevenLabs, using the descriptions in sfx_prompts.json.
Run:  ELEVENLABS_API_KEY=... uv run --with numpy --with librosa --with soundfile python blender/sfx.py pop tug
Each new take is trimmed and matched in loudness to the one it replaces."""
import glob, json, os, sys, tempfile, urllib.request
import librosa, numpy as np, soundfile as sf

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(os.path.dirname(HERE), 'game', 'Assets', 'Resources', 'Audio')
PROMPTS = json.load(open(os.path.join(HERE, 'sfx_prompts.json')))
LOOPS = ('vacuum', 'amb_day', 'amb_cave')
SR = 44100


def record(text, seconds, loop):
    body = dict(text=text, duration_seconds=seconds, prompt_influence=.5, model_id='eleven_text_to_sound_v2', loop=loop)
    q = urllib.request.Request('https://api.elevenlabs.io/v1/sound-generation', json.dumps(body).encode(),
                               {'xi-api-key': os.environ['ELEVENLABS_API_KEY'], 'Content-Type': 'application/json'})
    with tempfile.NamedTemporaryFile(suffix='.mp3') as f, urllib.request.urlopen(q, timeout=300) as r:
        f.write(r.read()); f.flush()
        return librosa.load(f.name, sr=SR)[0]
def trim(y, longest):
    env = np.abs(y); y = y[max(0, int(np.argmax(env > env.max() * .06)) - 180):][:longest]
    env = np.abs(y); y = y[:len(y) - int(np.argmax(env[::-1] > env.max() * .006))]
    n = min(len(y) // 2, int(SR * .08)); y[-n:] *= np.linspace(1, 0, n) ** 1.5
    return y
def loud(y):   # the loudest 60 ms
    n = int(SR * .06); return np.sqrt(np.convolve(y ** 2, np.ones(n) / n, 'same').max()) + 1e-9


for name in sys.argv[1:]:
    text, seconds, _ = PROMPTS[name]
    for f in sorted(glob.glob(f'{OUT}/{name}.wav') + glob.glob(f'{OUT}/{name}_[0-9].wav')):
        old = librosa.load(f, sr=SR)[0]
        y = record(text, seconds, name in LOOPS)
        if name not in LOOPS: y = trim(y, int(len(old) * 1.2))
        y *= min(loud(old) / loud(y), .93 / np.abs(y).max())
        sf.write(f, y, SR, subtype='PCM_16'); print(os.path.basename(f))
