using System.Linq;
using UnityEngine;

namespace Beets
{
    public class GreatGate : Interactable
    {
        Transform l, r;
        public GameObject wall;
        float open;
        void Awake()
        {
            l = Part("DoorL");
            r = Part("DoorR");
        }
        bool Open => G.Flags.Count(f => f.StartsWith("pylon")) >= 3;
        public override float Range => 5;
        public override string Prompt => Open ? null : $"Three soul pylons keep this gate shut.  Lit: {G.Flags.Count(f => f.StartsWith("pylon"))} / 3";
        public override void Use() {}
        public override void Refresh()
        {
            open = Open ? 1 : 0;
            Pose();
        }
        void Pose()
        {
            if (l) l.localRotation = Quaternion.Euler(0, -100 * open, 0);
            if (r) r.localRotation = Quaternion.Euler(0, 100 * open, 0);
            if (wall) wall.SetActive(!Open);
        }
        /// <summary>All three pylons are lit: show the player what that did.</summary>
        public System.Collections.IEnumerator Opening()
        {
            Vector3 f = transform.forward, c = transform.position + Vector3.up * 3;
            var P = G.Player;
            yield return Cine.Cut(() =>
                                  {
                                      P.ShotW = 1;
                                      P.ShotPos = c + f * 17 + Vector3.up * 1.5f;
                                      P.ShotRot = Quaternion.LookRotation(c - P.ShotPos);
                                  });
            Cine.Side(Cine.Look(c + f * 9 - Vector3.up * .6f, c, 4.6f));
            yield return Cine.Wait(.6f);
            // A blaze of light behind the doors: a broad haze, then a bright heart.
            var ground = transform.position - Vector3.up * 1.5f;
            Color haze = new Color(.45f, .8f, 1), warm = new Color(1, .86f, .62f);
            var glow = new[] { Cine.Light(ground - f * 16, 13, 46, haze, .42f), Cine.Light(ground - f * 10, 6.5f, 40, haze, .42f), Cine.Light(ground - f * 7, 4.4f, 34, warm, .5f) };
            Sfx.Play("stone");
            P.Shake(.4f);
            yield return Cine.Wait(.5f);
            Sfx.Play("gate", 1, null, .5f);
            yield return Cine.Over(3, k =>
                                      {
                                          open = Cine.Ease(k);
                                          Pose();
                                          if (Random.value < .3f) Fx.Dust(transform.position + transform.right * Random.Range(-3f, 3f), 1, .9f);
                                          if (Random.value < open) Fx.Sparkle(transform.position + transform.right * Random.Range(-2.5f, 2.5f) + Vector3.up * Random.Range(.5f, 5) - f * 2, warm, 2, 2.4f);
                                          P.Shake(.07f);
                                      });
            Hud.I.Big("The Great Gate is open", "Something is waiting inside");
            yield return Cine.Wait(1.1f);
            foreach (var g in glow) g.Kill();
            yield return Cine.Wait(.6f);
            yield return Cine.Cut(() => P.ShotW = 0);
        }
    }
}
