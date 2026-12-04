using UnityEngine;

namespace Beets
{
    public class Chest : Interactable
    {
        public float coins;
        Transform lid;
        float open;
        void Awake() => lid = Part("Lid");
        public override string Prompt => Flag ? null : "[E] Open";
        public override void Refresh()
        {
            open = Flag ? 1 : 0;
            Pose();
        }
        public override void Use()
        {
            if (Flag) return;
            Flag = true;
            G.Earn(coins);
            G.Achieve("chest");
            Sfx.Play("chest");
            Fx.Coins(transform.position + Vector3.up * .5f, 22);
        }
        void Pose()
        {
            if (lid) lid.localRotation = Quaternion.Euler(-108 * open, 0, 0);
        }
        void Update()
        {
            if (G != null && Flag && open < 1)
            {
                open = Mathf.MoveTowards(open, 1, Time.deltaTime * 3);
                Pose();
            }
        }
    }
}
