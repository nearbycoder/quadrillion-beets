using System.Collections.Generic;
using UnityEngine;

namespace Beets
{
    public enum BeetState : byte
    {
        Planted,
        Flying,
        Loose,
        Gone
    }

    /// <summary>
    /// Every beet in the game. Plain arrays, a linked-list spatial grid, hand-rolled physics for
    /// the loose ones and procedural instancing for drawing, so ~90k beets stay cheap.
    /// </summary>
    public class BeetWorld : MonoBehaviour
    {
        public static BeetWorld I;
        public Mesh lod0, lod1, lod2, lod3;
        public Material material;

        public int N { get; private set; }
        public Vector3[] Pos;
        public Quaternion[] Rot;
        public float[] Scale;
        public BeetState[] State;
        public byte[] Field;
        float[] grip;
        Vector3[] vel, spin;
        Transform[] homing;
        bool[] slept;
        int[] zoneOf;
        public int[] Planted, Sold; // per field
        readonly List<int> active = new List<int>(4096);

        const int C = 4; // grid cell metres
        int gw, gh;
        int[] head, next, prev, cellOf;
        int[] usedCells, cellSlot;
        int usedCount;
        float[] cellX, cellY, cellZ;
        WorldData W;

        struct Gpu
        {
            public Vector3 p;
            public float s;
            public Quaternion q;
        }
        Gpu[] gpu;
        GraphicsBuffer gbuf, vis;
        uint[] visIds;
        bool[] dirty;
        bool anyDirty, cullDirty = true;
        const int BL = 256;
        const int L = 4;
        MaterialPropertyBlock[] mpb;
        readonly int[] lodCount = new int[L];
        uint[][] lodIds;
        public int Hot = -1;
        public int Drawn { get; private set; }
        Vector3 lastCamPos, lastCamFwd;
        float lastCamFov = -1, lastQuality = -1, lastTall = -1;
        Texture2D lastPage;
        static readonly float[] zoneResist = { 75, 90, 130, 170, 230, 260, 320, 100 };

        public void Init(WorldData w)
        {
            I = this;
            W = w;
            N = w.BeetCount;
            mpb = new MaterialPropertyBlock[L];
            for (int l = 0; l < L; l++) mpb[l] = new MaterialPropertyBlock();
            Pos = new Vector3[N];
            Rot = new Quaternion[N];
            Scale = new float[N];
            State = new BeetState[N];
            Field = w.BeetField;
            grip = new float[N];
            vel = new Vector3[N];
            spin = new Vector3[N];
            homing = new Transform[N];
            slept = new bool[N];
            next = new int[N];
            prev = new int[N];
            cellOf = new int[N];
            Planted = new int[w.Meta.fields.Length];
            Sold = new int[Planted.Length];
            zoneOf = System.Array.ConvertAll(w.Meta.fields, f => f.zone);
            gw = w.W / C + 2;
            gh = w.H / C + 2;
            int cells = gw * gh;
            head = new int[cells];
            usedCells = new int[cells];
            cellSlot = new int[cells];
            cellX = new float[cells];
            cellY = new float[cells];
            cellZ = new float[cells];
            for (int i = 0; i < cells; i++)
            {
                head[i] = -1;
                cellSlot[i] = -1;
                float cx = w.X0 + (i % gw + .5f) * C, cz = w.Z0 + (i / gw + .5f) * C;
                cellX[i] = cx;
                cellZ[i] = cz;
                cellY[i] = w.Height(cx, cz);
            }
            gpu = new Gpu[N];
            dirty = new bool[N / BL + 1];
            visIds = new uint[N];
            lodIds = new uint[L][];
            for (int l = 0; l < L; l++) lodIds[l] = new uint[N];
            if (!PlantTex.Needed)
            {
                gbuf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, N, 32);
                vis = new GraphicsBuffer(GraphicsBuffer.Target.Structured, N, 4);
            }
            ReplantAll();
        }

        void OnDestroy()
        {
            gbuf?.Dispose();
            vis?.Dispose();
        }

        public void ReplantAll()
        {
            active.Clear();
            for (int i = 0; i < head.Length; i++)
            {
                head[i] = -1;
                cellSlot[i] = -1;
            }
            usedCount = 0;
            cullDirty = true;
            System.Array.Clear(Planted, 0, Planted.Length);
            System.Array.Clear(Sold, 0, Sold.Length);
            for (int i = 0; i < N; i++)
            {
                cellOf[i] = -1;
                Plant(i);
            }
        }

        void Plant(int i)
        {
            float x = W.BeetX[i], z = W.BeetZ[i];
            uint h = (uint)i * 2654435761u;
            float r1 = (h & 1023) / 1023f, r2 = ((h >> 10) & 1023) / 1023f;
            Pos[i] = new Vector3(x, W.Height(x, z), z);
            Rot[i] = Quaternion.Euler(r1 * 9 - 4, r2 * 360, r2 * 9 - 4);
            Scale[i] = .98f + r1 * .34f;
            State[i] = BeetState.Planted;
            grip[i] = Resist(i);
            homing[i] = null;
            Planted[Field[i]]++;
            Link(i);
            Push(i);
        }

        /// <summary>Later zones grow stubborn beets.</summary>
        float Resist(int i)
        {
            uint h = (uint)i * 40503u;
            return zoneResist[zoneOf[Field[i]]] * (.75f + (h >> 4 & 255) / 255f * .5f);
        }

        // ---- grid ---------------------------------------------------------------
        int CellAt(Vector3 p) => Mathf.Clamp((int)((p.z - W.Z0) / C), 0, gh - 1) * gw
                                 + Mathf.Clamp((int)((p.x - W.X0) / C), 0, gw - 1);
        void Link(int i)
        {
            int c = CellAt(Pos[i]);
            if (cellOf[i] == c) return;
            Unlink(i);
            cellOf[i] = c;
            int oldHead = head[c];
            next[i] = oldHead;
            prev[i] = -1;
            if (oldHead >= 0)
                prev[oldHead] = i;
            else
            {
                cellSlot[c] = usedCount;
                usedCells[usedCount++] = c;
            }
            head[c] = i;
            cullDirty = true;
        }
        void Unlink(int i)
        {
            int c = cellOf[i];
            if (c < 0) return;
            if (prev[i] >= 0)
                next[prev[i]] = next[i];
            else
            {
                head[c] = next[i];
                if (head[c] < 0)
                {
                    int slot = cellSlot[c];
                    if (slot >= 0)
                    {
                        int last = usedCells[--usedCount];
                        usedCells[slot] = last;
                        cellSlot[last] = slot;
                        cellSlot[c] = -1;
                    }
                }
            }
            if (next[i] >= 0) prev[next[i]] = prev[i];
            cellOf[i] = -1;
            cullDirty = true;
        }
        void Push(int i)
        {
            gpu[i] = new Gpu { p = Pos[i], s = State[i] == BeetState.Gone ? 0 : Scale[i], q = Rot[i] };
            dirty[i / BL] = true;
            anyDirty = true;
        }

        public bool Shown(int i) => gpu[i].s > 0;
        /// <summary>Draw one beet at part of its size, without changing the beet.</summary>
        public void Resize(int i, float k)
        {
            gpu[i].s = State[i] == BeetState.Gone ? 0 : Scale[i] * k;
            dirty[i / BL] = true;
            anyDirty = true;
        }

        // ---- queries ------------------------------------------------------------
        public const int AnyLoose = 1 << (int)BeetState.Flying | 1 << (int)BeetState.Loose,
                         OnlyPlanted = 1 << (int)BeetState.Planted;
        public void Query(Vector3 p, float r, int mask, List<int> outp, int max = int.MaxValue)
        {
            outp.Clear();
            int x0 = Mathf.Clamp((int)((p.x - r - W.X0) / C), 0, gw - 1),
                x1 = Mathf.Clamp((int)((p.x + r - W.X0) / C), 0, gw - 1);
            int z0 = Mathf.Clamp((int)((p.z - r - W.Z0) / C), 0, gh - 1),
                z1 = Mathf.Clamp((int)((p.z + r - W.Z0) / C), 0, gh - 1);
            float rr = r * r;
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = head[z * gw + x]; i >= 0; i = next[i])
                        if ((mask >> (int)State[i] & 1) != 0 && (Pos[i] - p).sqrMagnitude < rr)
                        {
                            outp.Add(i);
                            if (outp.Count >= max) return;
                        }
        }
        public int ZoneOf(int i) => zoneOf[Field[i]];
        public int Nearest(Vector3 p, float r, int mask, int zone = -1)
        {
            int best = -1;
            float bd = r * r;
            int x0 = Mathf.Clamp((int)((p.x - r - W.X0) / C), 0, gw - 1),
                x1 = Mathf.Clamp((int)((p.x + r - W.X0) / C), 0, gw - 1);
            int z0 = Mathf.Clamp((int)((p.z - r - W.Z0) / C), 0, gh - 1),
                z1 = Mathf.Clamp((int)((p.z + r - W.Z0) / C), 0, gh - 1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = head[z * gw + x]; i >= 0; i = next[i])
                        if ((mask >> (int)State[i] & 1) != 0 && !IsHoming(i) && (zone < 0 || zoneOf[Field[i]] == zone))
                        {
                            float d = (Pos[i] - p).sqrMagnitude;
                            if (d < bd)
                            {
                                bd = d;
                                best = i;
                            }
                        }
            return best;
        }
        /// <summary>Widening ring search, used by robots looking for work.</summary>
        public int FindFar(Vector3 p, float maxR, int mask, int zone = -1)
        {
            for (float r = 3; r < maxR * 1.8f; r *= 1.8f)
            {
                int i = Nearest(p, Mathf.Min(r, maxR), mask, zone);
                if (i >= 0) return i;
            }
            return -1;
        }

        // ---- actions ------------------------------------------------------------
        public float Grip01(int i) => Mathf.Clamp01(1 - grip[i] / Resist(i));
        /// <summary>Tug a planted beet. Returns true once it pops out.</summary>
        public bool Pull(int i, float power, Vector3 toss)
        {
            if (State[i] != BeetState.Planted) return false;
            grip[i] -= power;
            if (grip[i] > 0)
            {
                float k = 1 - grip[i] / Resist(i);
                Pos[i].y = W.Height(Pos[i]) + k * .17f;
                Rot[i] = Quaternion.Euler(Random.Range(-11f, 11f) * (.4f + k), Rot[i].eulerAngles.y,
                                          Random.Range(-11f, 11f) * (.4f + k));
                Push(i);
                return false;
            }
            Loosen(i, toss);
            return true;
        }
        public void Loosen(int i, Vector3 v)
        {
            if (State[i] == BeetState.Planted)
            {
                Planted[Field[i]]--;
                Pos[i].y += .22f;
                Game.I.OnUprooted(i);
            }
            if (State[i] == BeetState.Gone) return;
            if (State[i] != BeetState.Flying)
            {
                State[i] = BeetState.Flying;
                active.Add(i);
            }
            vel[i] = v;
            spin[i] = new Vector3(Random.Range(-1f, 1f), Random.Range(-.4f, .4f), Random.Range(-1f, 1f)) * 420;
        }
        public void Shove(int i, Vector3 v)
        {
            if (State[i] == BeetState.Loose)
            {
                State[i] = BeetState.Flying;
                active.Add(i);
                spin[i] = Random.insideUnitSphere * 160;
                vel[i] = v;
            }
            else if (State[i] == BeetState.Flying)
                vel[i] = v;
        }
        /// <summary>Fly a beet into someone's bag. Already counted as taken.</summary>
        public void Home(int i, Transform t)
        {
            if (State[i] == BeetState.Gone) return;
            if (State[i] != BeetState.Flying) Loosen(i, Vector3.up * 2);
            homing[i] = t;
            vel[i] = Vector3.up * Random.Range(1.5f, 3f) + Random.insideUnitSphere;
        }
        public bool IsHoming(int i) => !ReferenceEquals(homing[i], null);
        public void Remove(int i)
        {
            if (State[i] == BeetState.Gone) return;
            if (State[i] == BeetState.Planted) Planted[Field[i]]--;
            State[i] = BeetState.Gone;
            homing[i] = null;
            Unlink(i);
            Push(i);
        }

        readonly List<int> tmp = new List<int>(1024);
        public int Explode(Vector3 c, float r, float power = 99999, float kick = 1)
        {
            Query(c, r, OnlyPlanted | AnyLoose, tmp);
            int n = 0;
            foreach (int i in tmp)
            {
                if (IsHoming(i)) continue;
                Vector3 d = Pos[i] - c;
                float k = 1 - d.magnitude / r;
                d.y = 0;
                var v = d.normalized * (1 + 3.2f * k) * kick + Vector3.up * (2.5f + 5.5f * k) * Random.Range(.6f, 1.1f) * kick;
                if (State[i] == BeetState.Planted)
                {
                    if (Pull(i, power, v)) n++;
                }
                else
                    Shove(i, v);
            }
            return n;
        }

        /// <summary>The barn lever: any beet that ended somewhere silly goes back to its row, loose.</summary>
        public int Rescue()
        {
            int n = 0;
            for (int i = 0; i < N; i++)
                if (State[i] == BeetState.Loose &&
                    (W.Blocked(Pos[i].x, Pos[i].z) ||
                     (new Vector2(Pos[i].x - W.BeetX[i], Pos[i].z - W.BeetZ[i])).sqrMagnitude > 900))
                {
                    Pos[i] = new Vector3(W.BeetX[i], W.Height(W.BeetX[i], W.BeetZ[i]) + 1, W.BeetZ[i]);
                    Link(i);
                    Shove(i, Vector3.zero);
                    n++;
                }
            return n;
        }

        // ---- simulation -----------------------------------------------------------
        void Update()
        {
            if (Game.I == null || Game.I.Paused) return;
            float dt = Mathf.Min(Time.deltaTime, .04f);
            for (int a = active.Count - 1; a >= 0; a--)
            {
                int i = active[a];
                if (State[i] != BeetState.Flying)
                {
                    active[a] = active[active.Count - 1];
                    active.RemoveAt(active.Count - 1);
                    continue;
                }
                Vector3 p = Pos[i], v = vel[i];
                var t = homing[i];
                if (!t && !ReferenceEquals(t, null))
                {
                    Remove(i);
                    continue;
                } // whoever was collecting it is gone, but it has been counted
                if (t)
                {
                    Vector3 to = t.position - p;
                    float d = to.magnitude, speed = 9 + 5 / (d + .3f);
                    if (d < .35f || d < speed * dt)
                    {
                        Remove(i);
                        continue;
                    } // also covers low frame rates, where it would orbit
                    v = Vector3.Lerp(v, to / d * speed, 1 - Mathf.Exp(-dt * (Scale[i] > .3f ? 11 : 60)));
                    p += v * dt;
                    Scale[i] = Mathf.Max(.25f, Scale[i] - dt * 1.1f);
                    Rot[i] = Quaternion.Euler(spin[i] * dt) * Rot[i];
                    vel[i] = v;
                    Pos[i] = p;
                    Push(i);
                    continue;
                }
                v.y -= 15 * dt;
                Vector3 q = p + v * dt;
                if (W.Blocked(q.x, q.z) && !W.Blocked(p.x, p.z))
                {
                    if (!W.Blocked(q.x, p.z))
                        v.z *= -.4f;
                    else if (!W.Blocked(p.x, q.z))
                        v.x *= -.4f;
                    else
                    {
                        v.x *= -.4f;
                        v.z *= -.4f;
                    }
                    q.x = p.x;
                    q.z = p.z;
                }
                float g = W.Height(q.x, q.z) + .1f;
                if (q.y < g)
                {
                    q.y = g;
                    if (v.y < -2.2f)
                    {
                        v.y *= -.34f;
                        v.x *= .62f;
                        v.z *= .62f;
                        spin[i] *= .5f;
                    }
                    else
                    {
                        Vector3 n = W.Normal(q.x, q.z);
                        v.y = 0;
                        v.x = v.x * (1 - 5 * dt) + n.x * 5 * dt;
                        v.z = v.z * (1 - 5 * dt) + n.z * 5 * dt;
                        spin[i] *= 1 - 9 * dt;
                        var flat = Quaternion.FromToRotation(Rot[i] * Vector3.up,
                                                             Vector3.ProjectOnPlane(Rot[i] * Vector3.up, n).normalized) *
                                   Rot[i];
                        Rot[i] = Quaternion.Slerp(Rot[i], flat, dt * 14);
                        if (v.x * v.x + v.z * v.z < .09f && Quaternion.Angle(Rot[i], flat) < 4)
                        {
                            State[i] = BeetState.Loose;
                            active[a] = active[active.Count - 1];
                            active.RemoveAt(active.Count - 1);
                        }
                    }
                }
                Rot[i] = Quaternion.Euler(spin[i] * dt) * Rot[i];
                Pos[i] = q;
                vel[i] = v;
                Link(i);
                Push(i);
            }
        }

        // ---- drawing ----------------------------------------------------------------
        static readonly Plane[] planes = new Plane[6];
        public static float Quality = 1;
        /// <summary>How far above its cell a beet might be flying. Only trailer shots throw them higher than the usual few metres.</summary>
        public static float Tall;
        Texture2D[] pages;
        Gpu[] shown;
        public void Draw(Camera cam)
        {
            bool gpuUpdated = false;
            if (anyDirty)
            {
                anyDirty = false;
                if (gbuf != null)
                {
                    for (int b = 0; b < dirty.Length; b++)
                        if (dirty[b])
                        {
                            int s = b * BL;
                            gbuf.SetData(gpu, s, s, Mathf.Min(BL, N - s));
                            dirty[b] = false;
                        }
                }
                else
                {
                    System.Array.Clear(dirty, 0, dirty.Length);
                    gpuUpdated = true;
                }
            }
            Transform ct = cam.transform;
            Vector3 cp = ct.position, cf = ct.forward;
            float fov = cam.fieldOfView;
            float q = Quality;
            bool needCull = cullDirty || gpuUpdated || (cp - lastCamPos).sqrMagnitude > .01f ||
                            Vector3.Dot(cf, lastCamFwd) < .9998f || fov != lastCamFov || q != lastQuality || Tall != lastTall;
            if (needCull)
            {
                cullDirty = false;
                lastCamPos = cp;
                lastCamFwd = cf;
                lastCamFov = fov;
                lastQuality = q;
                lastTall = Tall;
                GeometryUtility.CalculateFrustumPlanes(cam, planes);
                Vector3 n0 = planes[0].normal, n1 = planes[1].normal, n2 = planes[2].normal, n3 = planes[3].normal;
                float p0d = planes[0].distance, p1d = planes[1].distance, p2d = planes[2].distance, p3d = planes[3].distance;
                System.Array.Clear(lodCount, 0, L);
                bool cave = cp.y < -15f;
                float d0 = 4.5f * q, d1 = 15f * q, d2 = 40f * q, far = 210f * q;
                float d0Sq = d0 * d0, d0NearSq = (d0 + 4f) * (d0 + 4f), d1Sq = d1 * d1, d2Sq = d2 * d2, farSq = far * far;
                float cpx = cp.x, cpy = cp.y, cpz = cp.z, tall = Tall;
                var posArr = Pos;
                var nextArr = next;
                var headArr = head;
                var l0 = lodIds[0];
                var l1 = lodIds[1];
                int uc = usedCount;
                for (int u = 0; u < uc; u++)
                {
                    int c = usedCells[u];
                    int i = headArr[c];
                    if (i < 0) continue;
                    float cy = cellY[c];
                    if ((cy < -15f) != cave) continue;
                    float mx = cellX[c], my = cy + .6f, mz = cellZ[c];
                    float dx = mx - cpx, dy = my - cpy, dz = mz - cpz;
                    float distSq = dx * dx + dy * dy + dz * dz;
                    if (distSq > farSq) continue;
                    float rad = (distSq < 324f ? 9f : 4.2f) + tall;
                    if (n0.x * mx + n0.y * my + n0.z * mz + p0d < -rad ||
                        n1.x * mx + n1.y * my + n1.z * mz + p1d < -rad ||
                        n2.x * mx + n2.y * my + n2.z * mz + p2d < -rad ||
                        n3.x * mx + n3.y * my + n3.z * mz + p3d < -rad)
                        continue;
                    if (distSq < d0NearSq)
                    {
                        int n0c = lodCount[0], n1c = lodCount[1];
                        for (; i >= 0; i = nextArr[i])
                        {
                            Vector3 bp = posArr[i];
                            float bx = bp.x - cpx, by = bp.y - cpy, bz = bp.z - cpz;
                            if (bx * bx + by * by + bz * bz < d0Sq)
                                l0[n0c++] = (uint)i;
                            else
                                l1[n1c++] = (uint)i;
                        }
                        lodCount[0] = n0c;
                        lodCount[1] = n1c;
                        continue;
                    }
                    int l = distSq < d1Sq ? 1 : distSq < d2Sq ? 2 : 3;
                    var arr = lodIds[l];
                    int n = lodCount[l];
                    for (; i >= 0; i = nextArr[i]) arr[n++] = (uint)i;
                    lodCount[l] = n;
                }
                int total = 0;
                for (int l = 0; l < L; l++)
                {
                    int cnt = lodCount[l];
                    if (cnt > 0)
                    {
                        System.Array.Copy(lodIds[l], 0, visIds, total, cnt);
                        total += cnt;
                    }
                }
                Drawn = total;
                if (total > 0)
                {
                    if (gbuf != null)
                        vis.SetData(visIds, 0, 0, total);
                    else
                        lastPage = Upload(total);
                }
            }
            if (Drawn == 0) return;
            Shader.SetGlobalVector("_BeetHotPos", Hot >= 0 ? new Vector4(Pos[Hot].x, Pos[Hot].y, Pos[Hot].z, 1) : Vector4.zero);
            bool castShadows = q >= .75f;
            bool castLod2 = q >= .95f;
            bool fullLod0Shadow = q > 1.1f;
            int off = 0;
            for (int l = 0; l < L; l++)
            {
                int n = lodCount[l];
                if (n == 0) continue;
                if (lastPage)
                    mpb[l].SetTexture("_PlantTex", lastPage);
                else
                {
                    mpb[l].SetBuffer("_Plants", gbuf);
                    mpb[l].SetBuffer("_Visible", vis);
                }
                mpb[l].SetInteger("_Offset", off);
                bool castHere = castShadows && ((l == 0 && fullLod0Shadow) || l == 1 || (l == 2 && castLod2));
                var rp = new RenderParams(material) { matProps = mpb[l], worldBounds = new Bounds(cp, Vector3.one * 900),
                                                      shadowCastingMode = castHere
                                                                              ? UnityEngine.Rendering.ShadowCastingMode.On
                                                                              : UnityEngine.Rendering.ShadowCastingMode.Off,
                                                      receiveShadows = true, camera = cam };
                Graphics.RenderMeshPrimitives(rp, l == 0 ? lod0 : l == 1 ? lod1 : l == 2 ? lod2 : lod3, 0, n);
                if (castShadows && l == 0 && !fullLod0Shadow) // borrow lod1 shadow on Medium/High
                {
                    rp.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                    Graphics.RenderMeshPrimitives(rp, lod1, 0, n);
                }
                off += n;
            }
        }
        /// <summary>The web path: this frame's visible beets go into a float texture instead of a buffer.</summary>
        Texture2D Upload(int n)
        {
            pages ??= new Texture2D[8];
            int k = 0;
            while ((16 << k) * PlantTex.Row < n) k++;
            int size = (16 << k) * PlantTex.Row;
            if (shown == null || shown.Length < size) shown = new Gpu[size];
            for (int i = 0; i < n; i++) shown[i] = gpu[visIds[i]];
            if (!pages[k]) pages[k] = PlantTex.Make(16 << k);
            pages[k].SetPixelData(shown, 0);
            pages[k].Apply(false);
            return pages[k];
        }

        // ---- save -------------------------------------------------------------------------
        public byte[] PackRaw()
        {
            var b = new byte[N / 4 + 1];
            for (int i = 0; i < N; i++)
                b[i >> 2] |= (byte)((State[i] == BeetState.Gone || IsHoming(i) ? 2
                                     : State[i] == BeetState.Planted           ? 0
                                                                               : 1)
                                    << ((i & 3) * 2));
            return b;
        }
        public static string CompressRaw(byte[] b)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                using (var z = new System.IO.Compression.DeflateStream(ms, System.IO.Compression.CompressionLevel.Fastest))
                    z.Write(b, 0, b.Length);
                return System.Convert.ToBase64String(ms.ToArray());
            }
        }
        public string Pack() => CompressRaw(PackRaw());
        public byte[] DecodeStates(string s)
        {
            var b = new byte[N / 4 + 1];
            using (var z = new System.IO.Compression.DeflateStream(new System.IO.MemoryStream(System.Convert.FromBase64String(s)),
                                                                   System.IO.Compression.CompressionMode.Decompress))
            {
                int o = 0, n;
                while ((n = z.Read(b, o, b.Length - o)) > 0) o += n;
                if (o < (N + 3) / 4) throw new System.IO.InvalidDataException("Incomplete beet data.");
            }
            return b;
        }
        public void Unpack(byte[] b)
        {
            for (int i = 0; i < N; i++)
            {
                int st = b[i >> 2] >> ((i & 3) * 2) & 3;
                if (st == 0) continue;
                Planted[Field[i]]--;
                if (st == 2)
                {
                    State[i] = BeetState.Gone;
                    Unlink(i);
                }
                else
                {
                    State[i] = BeetState.Loose;
                    Pos[i].y += .1f;
                    Rot[i] = Quaternion.Euler(88, Random.Range(0, 360), 0);
                }
                Push(i);
            }
        }
    }

    /// <summary>WebGL and some consoles have no structured buffers. Plants are stored there as two texels each, 512 to a row.</summary>
    public static class PlantTex
    {
        public const int Row = 512;
        public static readonly bool Needed = Check();
        static bool Check()
        {
            bool old = SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 || SystemInfo.graphicsShaderLevel < 45;
            if (old) Shader.EnableKeyword("_PLANT_TEX");
            return old;
        }
        public static Texture2D Make(int rows) => new Texture2D(Row * 2, rows, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point };
    }
}
