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
            public int lastCount;
            public float lastR;
            public MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        }
        Data[] data;
        uint[] iota;
        const int C = 8;
        int gw, gh;
        float[] cx, cy, cz;
        bool hasCaveGrass;
        WorldData W;
        public static float Quality = 1;
        Vector3 lastCamPos, lastCamFwd;
        float lastCamFov = -1, lastQuality = -1;

        public void Init(WorldData w)
        {
            W = w;
            gw = w.W / C + 1;
            gh = w.H / C + 1;
            int cells = gw * gh;
            cx = new float[cells];
            cy = new float[cells];
            cz = new float[cells];
            for (int i = 0; i < cells; i++)
            {
                float x = w.X0 + (i % gw + .5f) * C, z = w.Z0 + (i / gw + .5f) * C;
                cx[i] = x;
                cz[i] = z;
                cy[i] = w.Height(x, z);
            }
            data = new Data[layers.Length];
            StartCoroutine(BuildLayers(w));
        }

        IEnumerator BuildLayers(WorldData w)
        {
            bool incremental = Settings.Phone;
            if (incremental) yield return null;
            const double budget = .004; // leave the main thread available for the first frames and for touch input
            double deadline = Time.realtimeSinceStartupAsDouble + budget;
            int cells = gw * gh;
            for (int l = 0; l < layers.Length; l++)
            {
                var L = layers[l];
                var rng = new System.Random(50 + l);
                var list = new List<Gpu>();
                var d = new Data { start = new int[cells], count = new int[cells] };
                int n = (int)(L.perM2 * C * C * (PlantTex.Needed ? .6f : 1) + .5f);
                for (int c = 0; c < cells; c++)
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
                        if (h <= -15f) hasCaveGrass = true;
                        list.Add(new Gpu { p = new Vector3(x, h - .02f, z), s = Mathf.Lerp(L.min, L.max, r2),
                                           q = Quaternion.Euler(0, r2 * 720, 0) });
                    }
                    d.count[c] = list.Count - d.start[c];
                }
                int N = Mathf.Max(1, list.Count);
                if (PlantTex.Needed)
                {
                    int rows = (N - 1) / PlantTex.Row + 1;
                    d.tex = PlantTex.Make(rows);
                    while (list.Count < rows * PlantTex.Row) list.Add(default);
                    d.tex.SetPixelData(list.ToArray(), 0);
                    d.tex.Apply(false, true);
                    data[l] = d;
                    continue;
                }
                d.buf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, N, 32);
                d.buf.SetData(list);
                d.vis = new GraphicsBuffer(GraphicsBuffer.Target.Structured, N, 4);
                d.ids = new uint[N];
                d.mpb.SetBuffer("_Plants", d.buf);
                d.mpb.SetBuffer("_Visible", d.vis);
                d.mpb.SetInteger("_Offset", 0);
                if (iota == null || iota.Length < N)
                {
                    iota = new uint[N];
                    for (int i = 0; i < N; i++) iota[i] = (uint)i;
                }
                data[l] = d;
                lastQuality = -1; // show it even while the camera is still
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
            Transform ct = cam.transform;
            Vector3 cp = ct.position;
            if (!hasCaveGrass && cp.y < -15f) return;
            Vector3 cf = ct.forward;
            float fov = cam.fieldOfView;
            float qual = Quality;
            bool needCull = PlantTex.Needed || (cp - lastCamPos).sqrMagnitude > .04f ||
                            Vector3.Dot(cf, lastCamFwd) < .9995f || fov != lastCamFov || qual != lastQuality;
            if (needCull)
            {
                lastCamPos = cp;
                lastCamFwd = cf;
                lastCamFov = fov;
                lastQuality = qual;
                GeometryUtility.CalculateFrustumPlanes(cam, planes);
            }
            Vector3 n0 = planes[0].normal, n1 = planes[1].normal, n2 = planes[2].normal, n3 = planes[3].normal;
            float p0d = planes[0].distance, p1d = planes[1].distance, p2d = planes[2].distance, p3d = planes[3].distance;
            float cpx = cp.x, cpy = cp.y, cpz = cp.z;
            float nearK = Mathf.Min(1f, qual + .15f), farK = Mathf.Min(1f, .52f * qual);
            var bounds = new Bounds(cp, Vector3.one * 300);

            for (int l = 0; l < layers.Length; l++)
            {
                var L = layers[l];
                var d = data[l];
                if (d == null) continue;
                float R = L.dist * (qual <= 1f ? Mathf.Lerp(.48f, .92f, qual) : .92f + (qual - 1f) * .5f);
                if (!needCull)
                {
                    if (d.lastCount <= 0) continue;
                    Graphics.RenderMeshPrimitives(
                        new RenderParams(L.mat) { matProps = d.mpb, worldBounds = bounds, receiveShadows = true, camera = cam,
                                                  shadowCastingMode = L.shadows ? UnityEngine.Rendering.ShadowCastingMode.On
                                                                                : UnityEngine.Rendering.ShadowCastingMode.Off },
                        L.mesh, 0, d.lastCount);
                    continue;
                }
                int n = 0, run = 0, from = 0, len = 0;
                int x0 = Mathf.Max(0, (int)((cpx - R - W.X0) / C)), x1 = Mathf.Min(gw - 1, (int)((cpx + R - W.X0) / C)),
                    z0 = Mathf.Max(0, (int)((cpz - R - W.Z0) / C)), z1 = Mathf.Min(gh - 1, (int)((cpz + R - W.Z0) / C));
                float maxDistSq = (R + 6f) * (R + 6f);
                float halfSq = (R * .5f) * (R * .5f);
                var counts = d.count;
                var starts = d.start;
                for (int z = z0; z <= z1; z++)
                {
                    int row = z * gw;
                    for (int x = x0; x <= x1; x++)
                    {
                        int c = row + x, k = counts[c];
                        if (k == 0) continue;
                        float mx = cx[c], my = cy[c] + .4f, mz = cz[c];
                        float dx = mx - cpx, dy = my - cpy, dz = mz - cpz;
                        float distSq = dx * dx + dy * dy + dz * dz;
                        if (distSq > maxDistSq) continue;
                        if (n0.x * mx + n0.y * my + n0.z * mz + p0d < -7.5f ||
                            n1.x * mx + n1.y * my + n1.z * mz + p1d < -7.5f ||
                            n2.x * mx + n2.y * my + n2.z * mz + p2d < -7.5f ||
                            n3.x * mx + n3.y * my + n3.z * mz + p3d < -7.5f)
                            continue;
                        if (d.tex)
                        {
                            if (len > 0 && from + len != starts[c])
                            {
                                Run(L, d, run++, from, len, R, bounds, cam);
                                len = 0;
                            }
                            if (len == 0) from = starts[c];
                            len += k;
                            continue;
                        }
                        k = (int)(k * (distSq > halfSq ? farK : nearK));
                        if (k <= 0) continue;
                        System.Array.Copy(iota, starts[c], d.ids, n, k);
                        n += k;
                    }
                }
                if (len > 0) Run(L, d, run, from, len, R, bounds, cam);
                d.lastCount = n;
                if (n == 0) continue;
                d.vis.SetData(d.ids, 0, 0, n);
                if (d.lastR != R)
                {
                    d.lastR = R;
                    d.mpb.SetFloat("_FadeFar", R);
                }
                Graphics.RenderMeshPrimitives(
                    new RenderParams(L.mat) { matProps = d.mpb, worldBounds = bounds, receiveShadows = true, camera = cam,
                                              shadowCastingMode = L.shadows ? UnityEngine.Rendering.ShadowCastingMode.On
                                                                            : UnityEngine.Rendering.ShadowCastingMode.Off },
                    L.mesh, 0, n);
            }
        }
        void Run(Layer L, Data d, int i, int from, int n, float R, Bounds bounds, Camera cam)
        {
            while (d.runs.Count <= i) d.runs.Add(new MaterialPropertyBlock());
            var m = d.runs[i];
            m.SetTexture("_PlantTex", d.tex);
            m.SetInteger("_Offset", from);
            m.SetFloat("_FadeFar", R);
            Graphics.RenderMeshPrimitives(
                new RenderParams(L.mat) { matProps = m, worldBounds = bounds, receiveShadows = true, camera = cam,
                                          shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off },
                L.mesh, 0, n);
        }
    }
}
