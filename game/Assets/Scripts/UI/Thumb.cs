using System.IO;
using UnityEngine;

namespace Beets
{
    /// <summary>Takes the small picture of a farm that the save list shows.</summary>
    [DefaultExecutionOrder(190)]
    public class Thumb : MonoBehaviour
    {
        static bool want;
        bool suspended;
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
        void OnApplicationPause(bool paused) => suspended = paused;

        /// <summary>The beets and grass are only queued for drawing once everything else has updated.</summary>
        void LateUpdate()
        {
            if (!want) return;
            want = false;
            // iOS can run one last frame while suspending. Save the farm without submitting another Metal render.
            if (Settings.Phone && (suspended || !Application.isFocused)) return;
            last = Time.unscaledTime;
            var cam = Game.I.Player.cam;
            var rt = RenderTexture.GetTemporary(480, 270, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var was = cam.targetTexture;
            var part = cam.rect;
            var old = RenderTexture.active;
            Texture2D t = null;
            try
            {
                cam.rect = new Rect(0, 0, 1, 1);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                t = new Texture2D(480, 270, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, 480, 270), 0, 0);
                File.WriteAllBytes(At(Game.Slot), t.EncodeToJPG(82));
            }
            catch
            {
                // a farm without a picture still plays
            }
            finally
            {
                cam.targetTexture = was;
                cam.rect = part;
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(rt);
                if (t) Destroy(t);
            }
        }
    }
}
