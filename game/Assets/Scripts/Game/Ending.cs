using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace Beets
{
    /// <summary>What the juice does to you.</summary>
    public class Ending : MonoBehaviour
    {
        public static void Play() => new GameObject("Ending").AddComponent<Ending>();
        IEnumerator Start()
        {
            var G = Game.I;
            var P = G.Player;
            var cam = P.cam.transform;
            P.DropAll();
            P.Frozen = true;
            Hud.I.ShowHud(false);
            G.Finished = true;
            G.Achieve("end");
            Vector3 back = P.transform.position;
            float yaw = P.Yaw;
            for (float t = 0; t < 3; t += Time.deltaTime)
            {
                P.Shake(t * .25f);
                if (Random.value < .5f) Fx.Sparkle(cam.position + cam.forward * 2, new Color(1, .3f, .6f), 2, 1);
                yield return null;
            }
            Hud.I.FadeTo(1);
            yield return new WaitForSeconds(1.2f);

            // Wake up in the meadow, rooted to the spot and considerably shorter.
            Vector3 at = G.W.OnGround(-11, 46);
            P.transform.position = at + Vector3.up * 40;
            P.enabled = false;
            G.Paused = false;
            var stage = new GameObject("Stage").transform;
            var bots = new[] { "RobotPlucker", "RobotCollector", "RobotHauler" }
                           .Select((n, i) =>
                                   {
                                       Vector3 p = at + new Vector3((i - 1) * 1.5f, 0, 9.5f + Mathf.Abs(i - 1) * .4f);
                                       p.y = G.W.Height(p.x, p.z);
                                       var b = Refs.Make(n, p, Quaternion.Euler(0, 180, 0), stage).transform;
                                       var pr = Parts.Find(b, "Propeller");
                                       if (pr) pr.gameObject.SetActive(false);
                                       return b;
                                   })
                           .ToArray();
            var faces = bots.Select(b => b.GetComponentsInChildren<Renderer>()
                                             .SelectMany(r => r.materials)
                                             .FirstOrDefault(m => m.name.StartsWith("Screen")))
                            .ToArray();
            void Mood(float m)
            {
                foreach (var f in faces)
                    if (f) f.SetFloat("_Mood", m);
            }
            Mood(1);
            var hue = Refs.Make("GiantBeet", at + new Vector3(-.8f, -.02f, 1.3f), Quaternion.Euler(4, 30, -5), stage);
            hue.transform.localScale *= .12f;
            hue = Refs.Make("GiantBeet", at + new Vector3(.9f, -.02f, 1.6f), Quaternion.Euler(-3, 110, 6), stage);
            hue.transform.localScale *= .12f;
            for (int i = 0; i < 26; i++)
            {
                Vector3 q = at + new Vector3((i % 13 - 6) * .75f + Random.Range(-.12f, .12f), 0,
                                             i < 13 ? -1.2f : 6.2f + Random.Range(0, 1.5f));
                q.y = G.W.Height(q.x, q.z);
                Refs.Make("GiantBeet", q, Quaternion.Euler(0, i * 77, 0), stage).transform.localScale *= .12f;
            }
            GrassField.Quality = 0;
            cam.SetParent(stage);
            cam.position = at + Vector3.up * .42f;
            cam.rotation = Quaternion.Euler(-9, 0, 0);
            P.cam.fieldOfView = 62;
            Hud.I.FadeTo(0);
            var ui = Hud.I.Root.El(null, "say");
            var card = ui.Text("", "card h");
            card.Show(false);
            IEnumerator Say(string s, float sec)
            {
                card.text = s;
                card.Show(true);
                Sfx.Play("robot_happy", .7f);
                yield return Hold(sec);
                card.Show(false);
                yield return Hold(.35f);
            }
            IEnumerator Hold(float sec)
            {
                for (float t = 0; t < sec; t += Time.deltaTime)
                {
                    cam.rotation = Quaternion.Euler(-9 + Mathf.Sin(Time.time) * .8f, Mathf.Sin(Time.time * .7f) * 1.6f,
                                                    Mathf.Sin(Time.time * .5f));
                    for (int i = 0; i < 3; i++)
                    {
                        var p = bots[i].position;
                        p.y = G.W.Height(p.x, p.z) + Mathf.Abs(Mathf.Sin(Time.time * 3 + i)) * .07f;
                        bots[i].position = p;
                    }
                    yield return null;
                }
            }
            yield return Hold(1.6f);
            for (float t = 0; t < 1; t += Time.deltaTime / 3.4f)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 p = at + new Vector3((i - 1) * 1.1f, 0,
                                                 Mathf.Lerp(9.5f, 3.5f, Mathf.SmoothStep(0, 1, t)) + Mathf.Abs(i - 1) * .3f);
                    p.y = G.W.Height(p.x, p.z);
                    bots[i].position = p;
                }
                yield return null;
            }
            Mood(4);
            yield return Say("SCANNING . . .", 1.8f);
            yield return Say("BEET DETECTED.", 2);
            Mood(2);
            yield return Say("THIS ONE IS WEARING BOOTS.", 2.4f);
            yield return Say("PULL IT GENTLY.", 2.2f);
            for (float t = 0; t < 1; t += Time.deltaTime / 1.1f)
            {
                cam.position = at + Vector3.up * (.42f + t * t * 1.5f);
                P.cam.fieldOfView = 62 + t * 10;
                yield return null;
            }
            Sfx.Play("pop");
            Hud.I.FadeTo(1);
            yield return new WaitForSeconds(.7f);

            ui.RemoveFromHierarchy();
            var c = Hud.I.Root.El("fill", "credits");
            c.pickingMode = PickingMode.Position;
            c.El("logo").style.backgroundImage = Ui.Tex("logo");
            var lg = c[0];
            lg.style.width = 760;
            lg.style.height = 380;
            c.Text($"You sold {G.TotalSold:N0} beets in {(int)G.PlayTime / 3600}h {(int)G.PlayTime / 60 % 60}m", "h")
                .style.fontSize = 34;
            c.Text("One of them was you.").style.marginBottom = 30;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Hud.I.FadeTo(0);
            Menus.I.Extra = c;
            void Done()
            {
                Menus.I.Extra = null;
                In.Hush();
                Settings.Load();
                c.RemoveFromHierarchy();
                cam.SetParent(P.transform);
                P.enabled = true;
                Destroy(stage.gameObject);
                P.Frozen = false;
                P.Place(back, yaw);
            }
            c.Button("Keep farming", "btn alt",
                     () =>
                     {
                         Done();
                         Hud.I.ShowHud(true);
                         Cursor.lockState = CursorLockMode.Locked;
                         Cursor.visible = false;
                         G.Advance(13);
                         G.Save();
                         Destroy(gameObject);
                     });
            c.Button("Title screen", "btn",
                     () =>
                     {
                         Done();
                         G.Advance(13);
                         G.Save();
                         Menus.I.Title();
                         Destroy(gameObject);
                     });
            if (Application.platform != RuntimePlatform.Android) c.Button("Buy me a coffee", "btn gold", Menus.Coffee);
        }
    }
}
