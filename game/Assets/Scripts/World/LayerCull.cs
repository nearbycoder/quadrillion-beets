using UnityEngine;

namespace Beets
{
    /// <summary>Stops drawing small props long before the far plane.</summary>
    public class LayerCull : MonoBehaviour
    {
        public static LayerCull I;
        public float[] distances;
        Camera cam;
        static readonly float[] l8 = { 30f, 44f, 60f }, l9 = { 65f, 92f, 125f }, l10 = { 130f, 170f, 215f };
        void Awake()
        {
            I = this;
            cam = GetComponent<Camera>();
            Apply(Settings.QualityLevel);
        }
        void Start() => Apply(Settings.QualityLevel);
        public void Apply(int q)
        {
            if (!cam) cam = GetComponent<Camera>();
            if (!cam) return;
            q = Mathf.Clamp(q, 0, 2);
            var d = distances != null && distances.Length == 32 ? (float[])distances.Clone() : new float[32];
            d[8] = l8[q];
            d[9] = l9[q];
            d[10] = l10[q];
            cam.layerCullDistances = d;
        }
    }
}
