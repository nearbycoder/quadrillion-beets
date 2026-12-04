using System.Collections.Generic;
using UnityEngine;

namespace Beets
{
    /// <summary>A* over the 1 m navigation mask, with a straight-line shortcut and path smoothing.</summary>
    public static class Nav
    {
        static float[] g;
        static int[] from, stamp;
        static int run;
        static readonly List<(float f, int c)> heap = new List<(float, int)>();
        public static int SearchesLeft; // refilled each frame so robots take turns

        public static bool Line(Vector3 a, Vector3 b)
        {
            var w = WorldData.I;
            Vector3 d = b - a;
            d.y = 0;
            float L = d.magnitude;
            if (L < .01f) return true;
            d /= L;
            for (float t = 0; t < L; t += .45f)
                if (w.Blocked(a.x + d.x * t, a.z + d.z * t)) return false;
            return true;
        }

        /// <summary>Returns null when there is no route; an empty budget also returns null, with busy set.</summary>
        public static List<Vector3> Path(Vector3 a, Vector3 b, out bool busy, int limit = 26000)
        {
            busy = false;
            var w = WorldData.I;
            if (Line(a, b)) return new List<Vector3> { b };
            if (SearchesLeft <= 0)
            {
                busy = true;
                return null;
            }
            SearchesLeft--;
            int n = w.W * w.H;
            if (g == null)
            {
                g = new float[n];
                from = new int[n];
                stamp = new int[n];
            }
            run++;
            int s = Free(w.Cell(a.x, a.z)), e = Free(w.Cell(b.x, b.z));
            if (s < 0 || e < 0) return null;
            heap.Clear();
            g[s] = 0;
            from[s] = -1;
            stamp[s] = run;
            Push(H(s, e), s);
            int W = w.W, done = 0;
            while (heap.Count > 0 && done++ < limit)
            {
                var (f, c) = Pop();
                if (c == e) return Smooth(a, b, e);
                if (f > g[c] + H(c, e) + .01f) continue;
                for (int k = 0; k < 8; k++)
                {
                    int dx = k < 4 ? (k == 0   ? 1
                                      : k == 1 ? -1
                                               : 0)
                                   : (k & 1) * 2 - 1,
                        dz = k < 4 ? (k == 2   ? 1
                                      : k == 3 ? -1
                                               : 0)
                                   : ((k >> 1) & 1) * 2 - 1;
                    int x = c % W + dx, z = c / W + dz;
                    if (x < 0 || z < 0 || x >= W || z >= w.H) continue;
                    int q = z * W + x;
                    if (w.Block[q] != 0) continue;
                    if (k >= 4 && (w.Block[c + dx] != 0 || w.Block[c + dz * W] != 0)) continue;
                    float ng = g[c] + (k < 4 ? 1 : 1.4142f) + Mathf.Abs(w.Heights[q] - w.Heights[c]) * .8f;
                    if (stamp[q] == run && g[q] <= ng) continue;
                    stamp[q] = run;
                    g[q] = ng;
                    from[q] = c;
                    Push(ng + H(q, e), q);
                }
            }
            return null;
        }
        static int Free(int c)
        {
            var w = WorldData.I;
            if (c < 0 || w.Block[c] == 0) return c;
            int best = -1, near = 99;
            for (int z = -6; z <= 6; z++)
                for (int x = -6; x <= 6; x++)
                {
                    int q = c + z * w.W + x, d = x * x + z * z;
                    if (d < near && q >= 0 && q < w.Block.Length && w.Block[q] == 0)
                    {
                        near = d;
                        best = q;
                    }
                }
            return best;
        }
        static float H(int a, int b)
        {
            int W = WorldData.I.W;
            float x = Mathf.Abs(a % W - b % W), z = Mathf.Abs(a / W - b / W);
            return Mathf.Max(x, z) + .4142f * Mathf.Min(x, z);
        }
        static List<Vector3> Smooth(Vector3 a, Vector3 b, int e)
        {
            var w = WorldData.I;
            var raw = new List<Vector3> { b };
            for (int c = e; c >= 0; c = from[c]) raw.Add(new Vector3(c % w.W + w.X0, 0, c / w.W + w.Z0));
            raw.Reverse();
            var o = new List<Vector3>();
            Vector3 at = a;
            int i = 0;
            while (i < raw.Count)
            {
                int j = Mathf.Min(i + 14, raw.Count - 1);
                while (j > i && !Line(at, raw[j])) j--;
                at = raw[j];
                o.Add(at);
                i = j + 1;
            }
            return o;
        }
        static void Push(float f, int c)
        {
            heap.Add((f, c));
            int i = heap.Count - 1;
            while (i > 0)
            {
                int p = (i - 1) / 2;
                if (heap[p].f <= heap[i].f) break;
                (heap[p], heap[i]) = (heap[i], heap[p]);
                i = p;
            }
        }
        static (float f, int c) Pop()
        {
            var r = heap[0];
            int n = heap.Count - 1;
            heap[0] = heap[n];
            heap.RemoveAt(n);
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, m = i;
                if (l < n && heap[l].f < heap[m].f) m = l;
                if (l + 1 < n && heap[l + 1].f < heap[m].f) m = l + 1;
                if (m == i) break;
                (heap[m], heap[i]) = (heap[i], heap[m]);
                i = m;
            }
            return r;
        }
    }
}
