using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Beets
{
    /// <summary>Grass, wheat and flowers scattered from the world's density mask, drawn near the camera.</summary>
    public class GrassField : MonoBehaviour
    {
        [System.Serializable]
        public class Layer
        {
            public Mesh mesh;
            public Material mat;
            public float perM2 = 5, dist = 50, min = .8f, max = 1.3f, patch;
            public bool shadows;
        }
        public Layer[] layers;
        struct Gpu
        {
            public Vector3 p;
            public float s;
            public Quaternion q;
        }
        class Data
        {
            public GraphicsBuffer buf, vis;
            public Texture2D tex;
            public readonly List<MaterialPropertyBlock> runs = new List<MaterialPropertyBlock>();
            public int[] start, count;
            public uint[] ids;
            public MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        }
        Data[] data;
        const int C = 8;
        int gw, gh;
        float[] cy;
        WorldData W;
        public static float Quality = 1;

        public void Init(WorldData w)
        {
            W = w;
            gw = w.W / C + 1;
            gh = w.H / C + 1;
            cy = new float[gw * gh];
            for (int i = 0; i < cy.Length; i++) cy[i] = w.Height(w.X0 + (i % gw + .5f) * C, w.Z0 + (i / gw + .5f) * C);
            data = new Data[layers.Length];
            StartCoroutine(BuildLayers(w));
        }

        IEnumerator BuildLayers(WorldData w)
        {
            bool incremental = Settings.Phone;
            if (incremental) yield return null;
            const double budget = .004; // leave the main thread available for the first frames and for touch input
            double deadline = Time.realtimeSinceStartupAsDouble + budget;
            for (int l = 0; l < layers.Length; l++)
            {
                var L = layers[l];
                var rng = new System.Random(50 + l);
                var list = new List<Gpu>();
                var d = new Data { start = new int[gw * gh], count = new int[gw * gh] };
                int n = (int)(L.perM2 * C * C * (PlantTex.Needed ? .6f : 1) + .5f);
                for (int c = 0; c < gw * gh; c++)
                {
                    if (incremental && (c & 7) == 0 && Time.realtimeSinceStartupAsDouble >= deadline)
                    {
                        yield return null;
                        deadline = Time.realtimeSinceStartupAsDouble + budget;
                    }
                    d.start[c] = list.Count;
                    for (int k = 0; k < n; k++)
                    {
                        float x = w.X0 + (c % gw + (float)rng.NextDouble()) * C,
                              z = w.Z0 + (c / gw + (float)rng.NextDouble()) * C, r = (float)rng.NextDouble(),
                              r2 = (float)rng.NextDouble();
                        int cell = w.Cell(x, z);
                        if (cell < 0) continue;
                        float g = w.Grass[cell] / 255f;
                        if (g < .35f || r > g) continue;
                        if (L.patch > 0 && Mathf.PerlinNoise(x * .09f + l * 37, z * .09f + l * 11) < L.patch) continue;
                        float h = w.Height(x, z);
                        if (h < .9f && h > -15) continue;
                        list.Add(new Gpu { p = new Vector3(x, h - .02f, z), s = Mathf.Lerp(L.min, L.max, r2),
                                           q = Quaternion.Euler(0, r2 * 720, 0) });
                    }
                    d.count[c] = list.Count - d.start[c];
                }
                data[l] = d;
                int N = Mathf.Max(1, list.Count);
                if (PlantTex.Needed)
                {
                    int rows = (N - 1) / PlantTex.Row + 1;
                    d.tex = PlantTex.Make(rows);
                    while (list.Count < rows * PlantTex.Row) list.Add(default);
                    d.tex.SetPixelData(list.ToArray(), 0);
                    d.tex.Apply(false, true);
                    continue;
                }
                d.buf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, N, 32);
                d.buf.SetData(list);
                d.vis = new GraphicsBuffer(GraphicsBuffer.Target.Structured, N, 4);
                d.ids = new uint[N];
            }
        }
        void OnDestroy()
        {
            if (data != null)
                foreach (var d in data)
                {
                    if (d == null) continue;
                    d.buf?.Dispose();
                    d.vis?.Dispose();
                    if (d.tex) Destroy(d.tex);
                }
        }

        static readonly Plane[] planes = new Plane[6];
        public void Draw(Camera cam)
        {
            if (data == null || Quality <= 0) return;
            Vector3 cp = cam.transform.position;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            for (int l = 0; l < layers.Length; l++)
            {
                var L = layers[l];
                var d = data[l];
                if (d == null) continue;
                float R = L.dist * Mathf.Lerp(.5f, 1f, Quality);
                int n = 0, run = 0, from = 0, len = 0;
                int x0 = Mathf.Max(0, (int)((cp.x - R - W.X0) / C)), x1 = Mathf.Min(gw - 1, (int)((cp.x + R - W.X0) / C)),
                    z0 = Mathf.Max(0, (int)((cp.z - R - W.Z0) / C)), z1 = Mathf.Min(gh - 1, (int)((cp.z + R - W.Z0) / C));
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        int c = z * gw + x, k = d.count[c];
                        if (k == 0) continue;
                        var m = new Vector3(W.X0 + (x + .5f) * C, cy[c] + .4f, W.Z0 + (z + .5f) * C);
                        float dist = Vector3.Distance(m, cp);
                        if (dist > R + 6) continue;
                        bool ok = true;
                        for (int q = 0; q < 4; q++)
                            if (planes[q].GetDistanceToPoint(m) < -7.5f)
                            {
                                ok = false;
                                break;
                            }
                        if (!ok) continue;
                        if (d.tex)
                        {
                            // whole cells, joined into runs, since each run costs a draw call
                            if (len > 0 && from + len != d.start[c])
                            {
                                Run(L, d, run++, from, len, R, cp, cam);
                                len = 0;
                            }
                            if (len == 0) from = d.start[c];
                            len += k;
                            continue;
                        }
                        if (dist > R * .5f)
                            k = (int)(k * .62f * Quality);
                        else
                            k = (int)(k * Mathf.Min(1, Quality + .2f));
                        for (int i = 0; i < k; i++) d.ids[n++] = (uint)(d.start[c] + i);
                    }
                if (len > 0) Run(L, d, run, from, len, R, cp, cam);
                if (n == 0) continue;
                d.vis.SetData(d.ids, 0, 0, n);
                d.mpb.SetBuffer("_Plants", d.buf);
                d.mpb.SetBuffer("_Visible", d.vis);
                d.mpb.SetInteger("_Offset", 0);
                d.mpb.SetFloat("_FadeFar", R);
                Graphics.RenderMeshPrimitives(
                    new RenderParams(L.mat) { matProps = d.mpb, worldBounds = new Bounds(cp, Vector3.one * 300),
                                              receiveShadows = true, camera = cam,
                                              shadowCastingMode = L.shadows ? UnityEngine.Rendering.ShadowCastingMode.On
                                                                            : UnityEngine.Rendering.ShadowCastingMode.Off },
                    L.mesh, 0, n);
            }
        }
        void Run(Layer L, Data d, int i, int from, int n, float R, Vector3 cp, Camera cam)
        {
            while (d.runs.Count <= i) d.runs.Add(new MaterialPropertyBlock());
            var m = d.runs[i];
            m.SetTexture("_PlantTex", d.tex);
            m.SetInteger("_Offset", from);
            m.SetFloat("_FadeFar", R);
            Graphics.RenderMeshPrimitives(
                new RenderParams(L.mat) { matProps = m, worldBounds = new Bounds(cp, Vector3.one * 300), receiveShadows = true, camera = cam,
                                          shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off },
                L.mesh, 0, n);
        }
    }
}
