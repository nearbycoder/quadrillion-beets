using System.Collections.Generic;
using UnityEngine;

namespace Beets
{
    public class Sfx : MonoBehaviour
    {
        static Sfx I;
        /// <summary>Clips by name. Takes such as pop_1 and pop_2 are one sound, and each play picks a different take.</summary>
        readonly Dictionary<string, List<AudioClip>> clips = new Dictionary<string, List<AudioClip>>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        AudioSource amb;
        /// <summary>One source for each track, so they can cross-fade and carry on from where they left off.</summary>
        readonly Dictionary<string, AudioSource> score = new Dictionary<string, AudioSource>();
        readonly Dictionary<string, int> asked = new Dictionary<string, int>();
        readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>();
        string want;
        int at;
        public static float Master = .8f, MusicVol = .5f;
        void Awake()
        {
            I = this;
            foreach (var c in Resources.LoadAll<AudioClip>("Audio"))
            {
                string n = c.name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').TrimEnd('_');
                if (!clips.TryGetValue(n, out var l)) clips[n] = l = new List<AudioClip>();
                l.Add(c);
            }
            for (int i = 0; i < 28; i++)
            {
                var s = new GameObject("sfx").AddComponent<AudioSource>();
                s.transform.parent = transform;
                s.playOnAwake = false;
                s.dopplerLevel = 0;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.maxDistance = 45;
                s.minDistance = 3;
                pool.Add(s);
            }
            foreach (var c in Resources.LoadAll<AudioClip>("Score")) Track(c.name, c);
            if (score.Count == 0) // a copy of the project without the recorded soundtrack
            {
                Track("farm", clips["music_day"][0]);
                Track("cave", clips["music_cave"][0]);
            }
            amb = gameObject.AddComponent<AudioSource>();
            amb.loop = true;
            amb.volume = 0;
        }
        void Track(string n, AudioClip c)
        {
            var s = score[n] = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.clip = c;
            s.loop = true;
            s.volume = 0;
        }
        public static void Play(string n, float vol = 1, Vector3? p = null, float pitch = 0)
        {
            if (!I || !I.clips.TryGetValue(n, out var c)) return;
            float t = Time.unscaledTime;
            if (I.last.TryGetValue(n, out float l) && t - l < .03f) return;
            I.last[n] = t;
            var s = I.pool[I.at = (I.at + 1) % I.pool.Count];
            s.clip = c[Random.Range(0, c.Count)];
            s.volume = vol;
            s.pitch = pitch > 0 ? pitch : Random.Range(.93f, 1.07f);
            s.spatialBlend = p.HasValue ? .85f : 0;
            if (p.HasValue) s.transform.position = p.Value;
            s.Play();
        }
        /// <summary>Keep a loop alive this frame at the given volume; it fades out when no longer asked for.</summary>
        public static void Loop(string n, float vol, float pitch = 1)
        {
            if (!I || !I.clips.TryGetValue(n, out var c)) return;
            if (!I.loops.TryGetValue(n, out var s))
            {
                s = I.gameObject.AddComponent<AudioSource>();
                s.clip = c[0];
                s.loop = true;
                s.volume = 0;
                I.loops[n] = s;
            }
            I.asked[n] = Time.frameCount;
            if (vol > 0 && !s.isPlaying) s.Play();
            s.volume = Mathf.MoveTowards(s.volume, vol, Time.unscaledDeltaTime * 4);
            s.pitch = Mathf.Lerp(s.pitch, pitch, Time.unscaledDeltaTime * 6);
            if (s.volume <= 0 && s.isPlaying) s.Stop();
        }
        /// <summary>Cross-fade to a track: farm, meadow, coast, cave or gate.</summary>
        public static void Music(string n)
        {
            if (I) I.want = I.score.ContainsKey(n) ? n : "farm";
        }
        /// <summary>Browsers unpack a whole track into memory, so there only the one that is playing stays loaded.</summary>
        static bool Ready(AudioClip c)
        {
            if (!Game.Web || c.loadState == AudioDataLoadState.Loaded) return true;
            if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
            return false;
        }
        /// <summary>What is audible now, for tests.</summary>
        public static string Playing => string.Join(" ", System.Linq.Enumerable.Select(
            System.Linq.Enumerable.Where(I.score, t => t.Value.isPlaying), t => $"{t.Key}:{t.Value.volume:0.00}@{t.Value.time:0.0}"));
        void Update()
        {
            AudioListener.volume = Master;
            foreach (var l in loops)
                if (asked[l.Key] < Time.frameCount - 2 && l.Value.isPlaying)
                {
                    l.Value.volume -= Time.unscaledDeltaTime * 2;
                    if (l.Value.volume <= 0) l.Value.Stop();
                }
            if (want == null) return;
            float dt = Time.unscaledDeltaTime, full = MusicVol * (Cine.Playing ? .4f : .55f);
            foreach (var t in score)
            {
                var m = t.Value;
                bool on = t.Key == want;
                if (on && !m.isPlaying && Ready(m.clip)) m.Play();
                m.volume = Mathf.MoveTowards(m.volume, on ? full : 0, dt * Mathf.Max(MusicVol, .1f) * .2f);
                if (on || m.volume > 0 || !m.isPlaying) continue;
                if (!Game.Web) m.Pause();
                else
                {
                    m.Stop();
                    m.clip.UnloadAudioData();
                }
            }
            var a = clips[want == "cave" ? "amb_cave" : "amb_day"][0];
            if (amb.clip != a)
            {
                amb.volume -= dt * .5f;
                if (amb.volume > 0) return;
                amb.clip = a;
                amb.Play();
            }
            amb.volume = Mathf.MoveTowards(amb.volume, .35f, dt * .2f);
        }
    }
}
