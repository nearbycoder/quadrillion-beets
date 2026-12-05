using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beets
{
    /// <summary>Keeps a phone smooth as it warms up: when frames run late it draws fewer pixels, and later tries for more again.</summary>
    public class Pace : MonoBehaviour
    {
        public static int Target = 60;
        /// <summary>Recent phones have the memory and the speed for Medium graphics.</summary>
        public static int Suits => SystemInfo.systemMemorySize > 7000 ? 1 : 0;

        const float Least = .5f, Step = .05f;
        static UniversalRenderPipelineAsset asset;
        static float cap = 1;
        static readonly FrameTiming[] times = new FrameTiming[1];
        int frames, late, good, wait = 20;
        float gpu, rise;

        /// <summary>Start from the sharpest picture this graphics setting allows.</summary>
        public static void Cap(UniversalRenderPipelineAsset a, float scale)
        {
            asset = a;
            a.renderScale = cap = scale;
            a.upscalingFilter = UpscalingFilterSelection.FSR;
        }
        void Update()
        {
            var G = Game.I;
            int sleep = G.InMenu || G.Paused ? SleepTimeout.SystemSetting : SleepTimeout.NeverSleep; // a controller does not keep the screen on
            if (Screen.sleepTimeout != sleep) Screen.sleepTimeout = sleep;
            if (!asset) return;
            float dt = Time.unscaledDeltaTime;
            if (dt > .2f)
            {
                frames = late = 0; // loading, or back from another app
                return;
            }
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, times) > 0) gpu += (float)times[0].gpuFrameTime;
            if (dt > 1.4f / Target) late++;
            if (++frames < Target) return;
            // About once a second. Fewer pixels only help when the graphics chip is the slow part.
            bool slow = late > frames * .12f, pixels = gpu <= 0 || gpu / frames > 750f / Target;
            frames = late = 0;
            gpu = 0;
            if (slow)
            {
                good = 0;
                if (!pixels || asset.renderScale <= Least + .01f) return;
                // It was too much last time as well, so wait longer before the next try.
                if (Time.unscaledTime - rise < 15) wait = Mathf.Min(wait * 3, 600);
                asset.renderScale = Mathf.Max(Least, asset.renderScale - Step);
            }
            else if (++good > wait && asset.renderScale < cap - .01f)
            {
                good = 0;
                rise = Time.unscaledTime;
                asset.renderScale = Mathf.Min(cap, asset.renderScale + Step);
            }
        }
    }
}
