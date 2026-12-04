using System.Collections.Generic;
using UnityEngine;

namespace Beets
{
    /// <summary>Prefabs and materials the code spawns at runtime. Filled in by the scene builder.</summary>
    public class Refs : MonoBehaviour
    {
        public static Refs I;
        public List<GameObject> prefabs = new List<GameObject>();
        public List<Material> materials = new List<Material>();
        readonly Dictionary<string, GameObject> p = new Dictionary<string, GameObject>();
        readonly Dictionary<string, Material> m = new Dictionary<string, Material>();
        void Awake()
        {
            I = this;
            foreach (var x in prefabs) p[x.name] = x;
            foreach (var x in materials) m[x.name] = x;
        }
        public static GameObject Make(string n, Vector3 pos, Quaternion rot = default, Transform parent = null)
        {
            var g = Instantiate(I.p[n], pos, rot == default ? Quaternion.identity : rot, parent);
            g.name = n;
            return g;
        }
        public static Material Mat(string n) => I.m[n];
    }
}
