using UnityEngine;

namespace Beets
{
    /// <summary>Blends sun, fog and ambience between the surface and the cave.</summary>
    public class Env : MonoBehaviour
    {
        public static Env I;
        public Light sun;
        public Texture2D noise;
        public float sunPower = 1.5f;
        float k = -1f, appliedK = -2f;
        string music = "", next = "";
        float nextT;
        static readonly Color fogDay = new Color(.67f, .86f, .96f), fogCave = new Color(.17f, .12f, .29f),
                              skyDay = new Color(.56f, .68f, .86f), skyCave = new Color(.66f, .58f, .95f),
                              eqDay = new Color(.60f, .62f, .62f), eqCave = new Color(.46f, .40f, .66f),
                              gndDay = new Color(.42f, .38f, .30f), gndCave = new Color(.34f, .24f, .34f);
        void Awake() => I = this;
        void OnEnable()
        {
            Shader.SetGlobalTexture("_BeetNoise", noise);
            Shader.SetGlobalVector("_BeetWind", new Vector4(.8f, .6f, 1, 0));
        }
        public void ApplyShadows()
        {
            if (!sun) return;
            sun.shadows = k > .9f ? LightShadows.None : Settings.QualityLevel == 0 ? LightShadows.Hard : LightShadows.Soft;
        }
        /// <summary>A little daylight finds its way down through the roof of the cave.</summary>
        void Start()
        {
            var c = WorldData.Load().Meta.cave;
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.4f, r = 7 + i * 3.6f;
                var b = Cine.Light(new Vector3(c.x + Mathf.Cos(a) * r, -17, c.z + 4 + Mathf.Sin(a) * r), 1.1f + i % 3 * .5f, 25,
                                   new Color(.72f, .9f, 1), .22f);
                b.transform.rotation = Quaternion.Euler(180 + Mathf.Sin(a) * 9, 0, 8 + Mathf.Cos(a) * 6);
            }
        }
        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam) return;
            bool cave = cam.transform.position.y < -15;
            if (k < 0) k = cave ? 1 : 0;
            k = Mathf.MoveTowards(k, cave ? 1 : 0, Time.deltaTime * 3);
            if (cave != k > .5f) k = cave ? 1 : 0;
            SceneryBatch.SetCave(cave);
            if (k != appliedK)
            {
                appliedK = k;
                Shader.SetGlobalFloat("_BeetCave", k);
                sun.intensity = sunPower * (1 - k);
                ApplyShadows();
                RenderSettings.fogColor = Color.Lerp(fogDay, fogCave, k);
                RenderSettings.fogDensity = Mathf.Lerp(.0034f, .0125f, k);
                RenderSettings.ambientSkyColor = Color.Lerp(skyDay, skyCave, k);
                RenderSettings.ambientEquatorColor = Color.Lerp(eqDay, eqCave, k);
                RenderSettings.ambientGroundColor = Color.Lerp(gndDay, gndCave, k);
            }
            Music(cave);
        }
        /// <summary>Every part of the farm has its own music. A short visit across a border does not change it.</summary>
        void Music(bool cave)
        {
            var g = Game.I;
            if (!g) return;
            string want = cave ? "cave" : g.InMenu ? "farm" : g.Zone == 1 || g.Zone == 2 ? "meadow" : g.Zone == 3 || g.Zone == 4 ? "coast" : g.Zone >= 6 ? "gate" : "farm";
            if (want != next)
            {
                next = want;
                nextT = Time.unscaledTime + (cave || music == "cave" || g.InMenu ? 0 : 2.5f);
            }
            if (next == music || Time.unscaledTime < nextT) return;
            music = next;
            Sfx.Music(music);
        }
    }
}
