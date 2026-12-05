using System.IO;
using UnityEngine;

namespace Beets
{
    /// <summary>Takes the small picture of a farm that the save list shows.</summary>
    [DefaultExecutionOrder(190)]
    public class Thumb : MonoBehaviour
    {
        static bool want;
        static float last = -99;
        static string At(int slot) => Path.ChangeExtension(Game.PathOf(slot), "jpg");
        public static void Take()
        {
            if (!Game.NoSave && Time.unscaledTime - last > 40) want = true;
        }
        public static Texture2D Load(int slot)
        {
            try
            {
                if (!File.Exists(At(slot))) return null;
                var t = new Texture2D(2, 2);
                return t.LoadImage(File.ReadAllBytes(At(slot))) ? t : null;
            }
            catch
            {
                return null;
            }
        }
        /// <summary>The beets and grass are only queued for drawing once everything else has updated.</summary>
        void LateUpdate()
        {
            if (!want) return;
            want = false;
            last = Time.unscaledTime;
            var cam = Game.I.Player.cam;
            var rt = RenderTexture.GetTemporary(480, 270, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var was = cam.targetTexture;
            var part = cam.rect;
            cam.rect = new Rect(0, 0, 1, 1);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = was;
            cam.rect = part;
            var t = new Texture2D(480, 270, TextureFormat.RGB24, false);
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            t.ReadPixels(new Rect(0, 0, 480, 270), 0, 0);
            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(rt);
            try
            {
                File.WriteAllBytes(At(Game.Slot), t.EncodeToJPG(82));
            }
            catch
            {
                // a farm without a picture still plays
            }
            Destroy(t);
        }
    }
}
