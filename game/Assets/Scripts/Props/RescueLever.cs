using UnityEngine;

namespace Beets
{
    public class RescueLever : Interactable
    {
        Transform h;
        float t = 1;
        void Awake() => h = Part("Handle");
        public override string Prompt => "[E] Send lost beets back to their fields";
        public override void Use()
        {
            int n = G.Beets.Rescue();
            t = 0;
            Sfx.Play("lever");
            Hud.I.Toast(n > 0 ? $"{n} lost beets returned" : "No beets are lost");
        }
        void Update()
        {
            t = Mathf.MoveTowards(t, 1, Time.deltaTime * 1.6f);
            if (h) h.localRotation = Quaternion.Euler(Mathf.Sin(t * Mathf.PI) * 70, 0, 0);
        }
    }
}
