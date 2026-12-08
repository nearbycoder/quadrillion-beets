using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Beets
{
    /// <summary>
    /// Combines static world scenery into spatial chunks at startup so thousands of repeated props
    /// render in a fraction of the draw calls without bloating the build on disk, and toggles surface
    /// vs cave scenery and point lights when moving between them.
    /// </summary>
    public class SceneryBatch : MonoBehaviour
    {
        public static SceneryBatch I;
        const float Cell = 64f;

        static readonly HashSet<string> StaticGroups = new HashSet<string>
        {
            "barn", "sign", "solid", "deco", "rail", "tree", "cliff", "far", "lamp", "lantern", "shelf", "figslot"
        };
        static readonly HashSet<string> NoShadowGroups = new HashSet<string> { "sign", "shelf", "figslot", "lamp" };
        static readonly string[] NoShadowNames = { "Mushroom", "Ivy", "BushB", "GlowShroom", "Crystal", "Stalagmite" };
        static readonly HashSet<string> SmallInteractive = new HashSet<string> { "coins", "figurine", "shop", "price", "rescue", "juice", "chest" };
        static readonly HashSet<string> MediumInteractive = new HashSet<string> { "target", "sell", "keyped", "fountain", "robot", "stone", "pylon", "gate" };
        static readonly HashSet<string> TinyNoShadowInteractive = new HashSet<string> { "coins", "figurine", "price", "juice" };

        struct BucketKey : IEquatable<BucketKey>
        {
            public int cx, cz, layer;
            public bool cave;
            public Material mat;
            public ShadowCastingMode shadows;
            public bool Equals(BucketKey o) => cx == o.cx && cz == o.cz && layer == o.layer && cave == o.cave &&
                                               ReferenceEquals(mat, o.mat) && shadows == o.shadows;
            public override bool Equals(object o) => o is BucketKey k && Equals(k);
            public override int GetHashCode()
            {
                unchecked
                {
                    int h = cx * 73856093 ^ cz * 19349663 ^ (layer * 31) ^ (cave ? 1 : 0) ^ ((int)shadows << 8);
                    return h ^ (mat ? mat.GetInstanceID() : 0);
                }
            }
        }

        struct Piece
        {
            public Mesh mesh;
            public int sub;
            public Matrix4x4 mtx;
            public Vector3 center;
        }

        class SubData
        {
            public Vector3[] pos, norm;
            public Vector2[] uv;
            public Color32[] col;
            public int[] tris;
        }

        GameObject surfaceRoot, caveRoot;
        readonly List<Renderer> surfaceRenderers = new List<Renderer>(), caveRenderers = new List<Renderer>();
        readonly List<Light> surfaceLights = new List<Light>(), caveLights = new List<Light>();
        readonly List<Mesh> createdMeshes = new List<Mesh>();
        Material combinedFoliage;
        int lastCave = -1;

        public static void Build()
        {
            var world = GameObject.Find("World");
            if (!world) return;
            var batch = world.GetComponent<SceneryBatch>() ?? world.AddComponent<SceneryBatch>();
            batch.Run(world.transform);
        }

        void OnDestroy()
        {
            for (int i = 0; i < createdMeshes.Count; i++)
                if (createdMeshes[i]) Destroy(createdMeshes[i]);
            createdMeshes.Clear();
            if (combinedFoliage) Destroy(combinedFoliage);
            if (I == this) I = null;
        }

        static bool SkipShadow(string group, Transform t)
        {
            if (NoShadowGroups.Contains(group)) return true;
            for (var p = t; p && p.parent && p.parent.name != "World"; p = p.parent)
            {
                string n = p.name;
                for (int i = 0; i < NoShadowNames.Length; i++)
                    if (n.StartsWith(NoShadowNames[i], StringComparison.Ordinal)) return true;
            }
            return false;
        }

        void Run(Transform world)
        {
            I = this;
            surfaceRoot = new GameObject("BatchedSurface");
            surfaceRoot.transform.SetParent(world, false);
            caveRoot = new GameObject("BatchedCave");
            caveRoot.transform.SetParent(world, false);

            var buckets = new Dictionary<BucketKey, List<Piece>>(256);
            var disabled = new List<MeshRenderer>(2048);

            for (int g = 0; g < world.childCount; g++)
            {
                var group = world.GetChild(g);
                string gName = group.name;
                if (SmallInteractive.Contains(gName) || MediumInteractive.Contains(gName))
                {
                    int targetLayer = SmallInteractive.Contains(gName) ? 8 : 9;
                    bool dropShadow = TinyNoShadowInteractive.Contains(gName);
                    foreach (var r in group.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (r.gameObject.layer == 0) r.gameObject.layer = targetLayer;
                        if (dropShadow || r.bounds.center.y < -15f) r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    continue;
                }
                if (!StaticGroups.Contains(gName)) continue;
                var renderers = group.GetComponentsInChildren<MeshRenderer>(false);
                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    if (!r.enabled || r.GetComponentInParent<Interactable>() != null || r.GetComponentInParent<Spinner>() != null)
                    {
                        // Shelf figurines live inside figslot; give them Layer 8 culling and skip shadows.
                        if (gName == "figslot" && r.GetComponentInParent<Interactable>() != null)
                        {
                            if (r.gameObject.layer == 0) r.gameObject.layer = 8;
                            r.shadowCastingMode = ShadowCastingMode.Off;
                        }
                        continue;
                    }
                    var mf = r.GetComponent<MeshFilter>();
                    if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
                    var mesh = mf.sharedMesh;
                    var mats = r.sharedMaterials;
                    if (mats == null || mats.Length == 0) continue;

                    Vector3 c = r.bounds.center;
                    bool cave = c.y < -15f;
                    var sh = cave || SkipShadow(gName, r.transform) ? ShadowCastingMode.Off : r.shadowCastingMode;
                    int layer = r.gameObject.layer;
                    if (gName == "solid" && layer == 0) layer = 9;
                    else if (gName == "tree" && layer == 0) layer = 10;
                    float cell = layer == 8 ? 48f : Cell;
                    int cx = Mathf.FloorToInt(c.x / cell), cz = Mathf.FloorToInt(c.z / cell);
                    Matrix4x4 mtx = r.transform.localToWorldMatrix;

                    int subs = Mathf.Min(mesh.subMeshCount, mats.Length);
                    bool addedAny = false;
                    for (int s = 0; s < subs; s++)
                    {
                        var mat = mats[s];
                        if (!mat) continue;
                        var key = new BucketKey { cx = cx, cz = cz, layer = layer, cave = cave, mat = mat, shadows = sh };
                        if (!buckets.TryGetValue(key, out var list)) buckets[key] = list = new List<Piece>(16);
                        list.Add(new Piece { mesh = mesh, sub = s, mtx = mtx, center = c });
                        addedAny = true;
                    }
                    if (addedAny) disabled.Add(r);
                }
            }

            var subCache = new Dictionary<(Mesh, int), SubData>(128);
            var vPos = new List<Vector3>(8192);
            var vNorm = new List<Vector3>(8192);
            var vUv = new List<Vector2>(8192);
            var vCol = new List<Color32>(8192);
            var vTri = new List<int>(16384);

            foreach (var kv in buckets)
            {
                var key = kv.Key;
                var pieces = kv.Value;
                bool isFoliage = key.mat.shader && key.mat.shader.name == "Beets/Foliage";
                Material useMat = key.mat;
                if (isFoliage)
                {
                    if (!combinedFoliage)
                    {
                        combinedFoliage = new Material(key.mat);
                        combinedFoliage.EnableKeyword("_COMBINED_SWAY");
                    }
                    useMat = combinedFoliage;
                }

                Vector3 origin = Vector3.zero;
                for (int i = 0; i < pieces.Count; i++) origin += pieces[i].center;
                origin /= pieces.Count;

                vPos.Clear();
                vNorm.Clear();
                vUv.Clear();
                vCol.Clear();
                vTri.Clear();

                for (int i = 0; i < pieces.Count; i++)
                {
                    var p = pieces[i];
                    var sd = Extract(subCache, p.mesh, p.sub);
                    if (sd.tris.Length == 0) continue;
                    int baseV = vPos.Count;
                    Matrix4x4 m = p.mtx;
                    Matrix4x4 nMtx = m.inverse.transpose;
                    bool flip = m.determinant < 0f;

                    for (int v = 0; v < sd.pos.Length; v++)
                    {
                        Vector3 lp = sd.pos[v];
                        vPos.Add(m.MultiplyPoint3x4(lp) - origin);
                        vNorm.Add(nMtx.MultiplyVector(sd.norm[v]).normalized);
                        vUv.Add(sd.uv[v]);
                        Color32 col = sd.col[v];
                        if (isFoliage) col.a = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(lp.y * .3f) * 255f), 0, 255);
                        vCol.Add(col);
                    }
                    if (flip)
                        for (int t = 0; t < sd.tris.Length; t += 3)
                        {
                            vTri.Add(baseV + sd.tris[t]);
                            vTri.Add(baseV + sd.tris[t + 2]);
                            vTri.Add(baseV + sd.tris[t + 1]);
                        }
                    else
                        for (int t = 0; t < sd.tris.Length; t++) vTri.Add(baseV + sd.tris[t]);
                }

                if (vTri.Count == 0) continue;
                var combined = new Mesh { name = $"Chunk_{key.mat.name}_{key.cx}_{key.cz}" };
                if (vPos.Count > 65000) combined.indexFormat = IndexFormat.UInt32;
                combined.SetVertices(vPos);
                combined.SetNormals(vNorm);
                combined.SetUVs(0, vUv);
                combined.SetColors(vCol);
                combined.SetTriangles(vTri, 0, true);
                combined.UploadMeshData(true);
                createdMeshes.Add(combined);

                var go = new GameObject(combined.name) { layer = key.layer };
                go.transform.SetParent(key.cave ? caveRoot.transform : surfaceRoot.transform, false);
                go.transform.position = origin;
                go.AddComponent<MeshFilter>().sharedMesh = combined;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = useMat;
                mr.shadowCastingMode = key.shadows;
                mr.receiveShadows = true;
            }

            for (int i = 0; i < disabled.Count; i++) disabled[i].enabled = false;

            // Collect cave-only vs surface-only terrain tiles, Sea, and point lights for instant layer culling.
            var terrain = world.Find("Terrain");
            if (terrain)
                foreach (var r in terrain.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (r.bounds.max.y < -14f)
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        caveRenderers.Add(r);
                    }
                    else if (r.bounds.min.y > -14f)
                        surfaceRenderers.Add(r);
                }
            var sea = world.Find("Sea");
            if (sea && sea.TryGetComponent(out Renderer sr)) surfaceRenderers.Add(sr);

            foreach (var l in world.GetComponentsInChildren<Light>(false))
            {
                if (l.type != LightType.Point) continue;
                if (l.transform.position.y < -15f)
                    caveLights.Add(l);
                else
                    surfaceLights.Add(l);
            }
            SetCave(false);
        }

        static SubData Extract(Dictionary<(Mesh, int), SubData> cache, Mesh mesh, int sub)
        {
            if (cache.TryGetValue((mesh, sub), out var hit)) return hit;
            var srcTris = mesh.GetTriangles(sub);
            var srcPos = mesh.vertices;
            var srcNorm = mesh.normals;
            var srcUv = mesh.uv;
            var srcCol = mesh.colors32;
            bool hasNorm = srcNorm != null && srcNorm.Length == srcPos.Length;
            bool hasUv = srcUv != null && srcUv.Length == srcPos.Length;
            bool hasCol = srcCol != null && srcCol.Length == srcPos.Length;

            // Compact to only the vertices referenced by this submesh so multi-material props don't duplicate vertices.
            var remap = new int[srcPos.Length];
            for (int i = 0; i < remap.Length; i++) remap[i] = -1;
            var idxList = new List<int>(srcTris.Length / 2);
            var outTris = new int[srcTris.Length];
            for (int i = 0; i < srcTris.Length; i++)
            {
                int oldIdx = srcTris[i];
                int mapped = remap[oldIdx];
                if (mapped < 0)
                {
                    mapped = idxList.Count;
                    remap[oldIdx] = mapped;
                    idxList.Add(oldIdx);
                }
                outTris[i] = mapped;
            }
            int nv = idxList.Count;
            var sd = new SubData
            {
                pos = new Vector3[nv],
                norm = new Vector3[nv],
                uv = new Vector2[nv],
                col = new Color32[nv],
                tris = outTris
            };
            var white = new Color32(255, 255, 255, 255);
            for (int i = 0; i < nv; i++)
            {
                int oi = idxList[i];
                sd.pos[i] = srcPos[oi];
                sd.norm[i] = hasNorm ? srcNorm[oi] : Vector3.up;
                sd.uv[i] = hasUv ? srcUv[oi] : Vector2.zero;
                sd.col[i] = hasCol ? srcCol[oi] : white;
            }
            cache[(mesh, sub)] = sd;
            return sd;
        }

        public static void SetCave(bool cave)
        {
            if (!I) return;
            int want = cave ? 1 : 0;
            if (I.lastCave == want) return;
            I.lastCave = want;
            if (I.surfaceRoot) I.surfaceRoot.SetActive(!cave);
            if (I.caveRoot) I.caveRoot.SetActive(cave);
            for (int i = 0; i < I.surfaceRenderers.Count; i++)
                if (I.surfaceRenderers[i]) I.surfaceRenderers[i].enabled = !cave;
            for (int i = 0; i < I.caveRenderers.Count; i++)
                if (I.caveRenderers[i]) I.caveRenderers[i].enabled = cave;
            for (int i = 0; i < I.surfaceLights.Count; i++)
                if (I.surfaceLights[i]) I.surfaceLights[i].enabled = !cave;
            for (int i = 0; i < I.caveLights.Count; i++)
                if (I.caveLights[i]) I.caveLights[i].enabled = cave;
        }
    }
}
