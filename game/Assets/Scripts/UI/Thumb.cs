using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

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
            const int W = 480, H = 270;
            string dest = At(Game.Slot);
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var was = cam.targetTexture;
            var part = cam.rect;
            cam.rect = new Rect(0, 0, 1, 1); // the game may only have part of the screen
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = was;
            cam.rect = part;
            if (!Game.Web && SystemInfo.supportsAsyncGPUReadback)
            {
                AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32, req =>
                {
                    RenderTexture.ReleaseTemporary(rt);
                    if (req.hasError) return;
                    byte[] raw = req.GetData<byte>().ToArray();
                    Task.Run(() =>
                    {
                        try
                        {
                            byte[] jpg = ImageConversion.EncodeArrayToJPG(raw, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB, W, H, 0, 82);
                            if (jpg != null) File.WriteAllBytes(dest, jpg);
                        }
                        catch
                        {
                            // a farm without a picture still plays
                        }
                    });
                });
                return;
            }
            var t = new Texture2D(W, H, TextureFormat.RGB24, false);
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(rt);
            try
            {
                File.WriteAllBytes(dest, t.EncodeToJPG(82));
            }
            catch
            {
                // a farm without a picture still plays
            }
            Destroy(t);
        }
    }
}
