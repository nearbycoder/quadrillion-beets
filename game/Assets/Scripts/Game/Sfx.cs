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
        AudioSource music, amb;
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
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = 0;
            amb = gameObject.AddComponent<AudioSource>();
            amb.loop = true;
            amb.volume = 0;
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
        public static void Music(string n)
        {
            if (I) I.want = n;
        }
        void Update()
        {
            AudioListener.volume = Master;
            foreach (var l in loops)
                if (asked[l.Key] < Time.frameCount - 2 && l.Value.isPlaying)
                {
                    l.Value.volume -= Time.unscaledDeltaTime * 2;
                    if (l.Value.volume <= 0) l.Value.Stop();
                }
            string cur = music.clip ? music.clip.name : null;
            if (want != null && cur != "music_" + want)
            {
                music.volume -= Time.unscaledDeltaTime * .5f;
                if (music.volume <= 0 && clips.TryGetValue("music_" + want, out var c))
                {
                    music.clip = c[0];
                    music.Play();
                    if (clips.TryGetValue("amb_" + want, out var a))
                    {
                        amb.clip = a[0];
                        amb.Play();
                    }
                }
            }
            else if (want != null)
            {
                music.volume = Mathf.MoveTowards(music.volume, MusicVol * .55f, Time.unscaledDeltaTime * .2f);
                amb.volume = Mathf.MoveTowards(amb.volume, .35f, Time.unscaledDeltaTime * .2f);
            }
        }
    }
}
