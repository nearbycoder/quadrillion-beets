using UnityEngine;

namespace Beets
{
    /// <summary>Windmill blades and other things that just turn.</summary>
    public class Spinner : MonoBehaviour
    {
        public string part = "Blades";
        public Vector3 speed = new Vector3(0, 0, 22);
        Transform t;
        void Awake() => t = Parts.Find(transform, part);
        void Update()
        {
            if (t) t.Rotate(speed * Time.deltaTime, Space.Self);
        }
    }
}
