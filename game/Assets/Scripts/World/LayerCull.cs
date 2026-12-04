using UnityEngine;

namespace Beets
{
    /// <summary>Stops drawing small props long before the far plane.</summary>
    public class LayerCull : MonoBehaviour
    {
        public float[] distances;
        void Start()
        {
            var c = GetComponent<Camera>();
            c.layerCullDistances = distances;
        }
    }
}
