using UnityEngine;

namespace Beets
{
    /// <summary>Stops drawing small props long before the far plane.</summary>
    public class LayerCull : MonoBehaviour
    {
        public static LayerCull I;
        public float[] distances;
        Camera cam;
        static readonly float[] l8 = { 35f, 55f, 90f, 0f }, l9 = { 75f, 115f, 200f, 0f }, l10 = { 145f, 200f, 0f, 0f };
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
            q = Mathf.Clamp(q, 0, 3);
            var d = distances != null && distances.Length == 32 ? (float[])distances.Clone() : new float[32];
            d[8] = l8[q];
            d[9] = l9[q];
            d[10] = l10[q];
            cam.layerCullDistances = d;
        }
    }
}
