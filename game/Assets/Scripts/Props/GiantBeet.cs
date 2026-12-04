using UnityEngine;

namespace Beets
{
    /// <summary>The root of all evil. It takes a lot of pulling, and something is stuck underneath.</summary>
    public class GiantBeet : Interactable
    {
        float hp = 1, wob, out_;
        Vector3 p0;
        Quaternion r0;
        void Awake()
        {
            p0 = transform.position;
            r0 = transform.rotation;
        }
        public override float Range => 6;
        public override string Prompt => Flag || out_ > 0 ? null : "[E] Heave!";
        public override void Refresh()
        {
            gameObject.SetActive(!Flag);
            hp = 1;
            out_ = 0;
            transform.SetPositionAndRotation(p0, r0);
        }
        public override void Use()
        {
            if (out_ > 0) return;
            hp -= Mathf.Clamp(G.Stat("hpower") * G.Bonus("power") / 1800, .02f, .14f);
            wob = 1;
            Sfx.Play("tug", 1, p0, .5f);
            Fx.Dirt(G.Player.transform.position + G.Player.transform.forward * 1.5f, 14);
            G.Player.Shake(.2f);
            if (hp > 0) return;
            out_ = .001f;
            Sfx.Play("boom", 1, p0);
            Fx.Boom(p0, 5, new Color(.8f, .3f, .5f));
        }
        void Update()
        {
            if (G == null || G.Paused || Flag && out_ <= 0) return;
            wob = Mathf.MoveTowards(wob, 0, Time.deltaTime * 2.5f);
            if (out_ <= 0)
            {
                transform.SetPositionAndRotation(
                    p0 + Vector3.up * (1 - hp) * 1.6f,
                    r0 * Quaternion.Euler(Mathf.Sin(Time.time * 30) * wob * 4, 0, Mathf.Cos(Time.time * 26) * wob * 4));
                return;
            }
            out_ += Time.deltaTime;
            transform.position = p0 + Vector3.up * (1.6f + out_ * 9 - out_ * out_ * 3);
            transform.Rotate(0, 0, Time.deltaTime * 120);
            if (out_ < 1.8f) return;
            Flag = true;
            G.Achieve("giant");
            G.Earn(500);
            Fx.Coins(transform.position, 60);
            G.GiveTool("Boomerang");
            gameObject.SetActive(false);
        }
    }
}
