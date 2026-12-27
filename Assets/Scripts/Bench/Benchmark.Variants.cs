#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Source = UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusionDepthSource;

namespace OverclockMall
{
    // Compares ways to draw the soft shadows in corners: time and pictures from the same places, with the game standing still.
    public partial class Benchmark
    {
        readonly List<string> variantTable = new();

        IEnumerator Variants(string part, (Vector3, Vector3)[] way)
        {
            FindAnyObjectByType<RobotSpawner>().IsOn = false;
            var renderer = (UniversalRenderer)view.GetUniversalAdditionalCameraData().scriptableRenderer;
            var now = VolumeManager.instance.stack.GetComponent<ScreenSpaceAmbientOcclusionVolumeOverride>();
            var volume = new GameObject("Variants").AddComponent<Volume>();
            (volume.isGlobal, volume.priority) = (true, 1000);
            var ao = volume.profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
            for (int i = 0; i < ao.parameters.Count; i++) ao.parameters[i].SetValue(now.parameters[i]);
            float strength = ao.intensity;

            void Set(Source source, bool half, bool after, DepthPrimingMode priming, bool on = true)
            {
                (ao.depthSource, ao.downsample, ao.afterOpaque, renderer.depthPrimingMode) = (source, half, after, priming);
                ao.intensity = on ? strength : 0;
            }
            const DepthPrimingMode no = DepthPrimingMode.Disabled, yes = DepthPrimingMode.Forced;
            var tests = new (string name, Action set)[]
            {
                ("now", () => Set(Source.DepthNormals, false, false, no)),
                ("priming", () => Set(Source.DepthNormals, false, false, yes)),
                ("half", () => Set(Source.DepthNormals, true, false, no)),
                ("depth", () => Set(Source.Depth, false, false, no)),
                ("depth+priming", () => Set(Source.Depth, false, false, yes)),
                ("depth+half+priming", () => Set(Source.Depth, true, false, yes)),
                ("depth+after", () => Set(Source.Depth, false, true, no)),
                ("off", () => Set(Source.Depth, false, false, no, false)),
                ("now again", () => Set(Source.DepthNormals, false, false, no))
            };
            if (variantTable.Count == 0) variantTable.Add("place," + string.Join(",", tests.Select(t => t.name)));
            var canvases = FindObjectsByType<Canvas>().Where(c => c.enabled).ToArray();
            foreach (var canvas in canvases) canvas.enabled = false;
            for (int spot = 0; spot < way.Length; spot++)
            {
                Follow(way, spot + 0.2f);
                Time.timeScale = 1;
                yield return new WaitForSecondsRealtime(1);
                Time.timeScale = 0; // nothing moves, so two pictures differ only by the variant
                var row = new List<string> { part + " " + spot };
                for (int i = 0; i < tests.Length; i++)
                {
                    tests[i].set();
                    yield return new WaitForSecondsRealtime(0.3f);
                    double gpu = 0;
                    int count = 0;
                    var timing = new FrameTiming[1];
                    for (float end = Time.realtimeSinceStartup + 1; Time.realtimeSinceStartup < end;)
                    {
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) (gpu, count) = (gpu + timing[0].gpuFrameTime, count + 1);
                        yield return null;
                    }
                    row.Add((gpu / count).ToString("0.00"));
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{part}{spot}_{i}.png"));
                    yield return new WaitForSecondsRealtime(0.4f);
                }
                variantTable.Add(string.Join(",", row));
            }
            Time.timeScale = 1;
            foreach (var canvas in canvases) canvas.enabled = true;
            Destroy(volume.gameObject);
            renderer.depthPrimingMode = no;
            File.WriteAllLines(Path.Combine(folder, "results.csv"), variantTable);
        }
    }
}
#endif
