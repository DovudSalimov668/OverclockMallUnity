#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // How even are the frames? Tries different ways to time them, on the same piece of the way.
    public partial class Benchmark
    {
        const float PacingSeconds = 14;

        IEnumerator ComparePacing((Vector3, Vector3)[] way)
        {
            var ways = new (string name, int vSync, int limit, int queue)[]
            {
                ("VSync", 1, -1, 2), ("limit = screen", 0, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value), 2), ("limit 200", 0, 200, 2), ("limit 60", 0, 60, 2)
            };
            var timing = new FrameTiming[1];
            report.Add($"{SystemInfo.graphicsDeviceType} {Screen.fullScreenMode} {Screen.currentResolution.refreshRateRatio.value:0} Hz");
            report.Add("round,name,frames,avg,median,p95,p99,max,over 1.5x median %,change from frame to frame,gpu");
            for (int round = 1; round <= 2; round++)
                foreach (var (name, vSync, limit, queue) in ways)
                {
                    (QualitySettings.vSyncCount, Application.targetFrameRate, QualitySettings.maxQueuedFrames) = (vSync, limit, queue);
                    Follow(way, 0);
                    yield return new WaitForSecondsRealtime(2);
                    var times = new List<float>();
                    double gpu = 0;
                    int counted = 0;
                    float start = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - start is var t && t < PacingSeconds)
                    {
                        Follow(way, t / SecondsPerLine);
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) (gpu, counted) = (gpu + timing[0].gpuFrameTime, counted + 1);
                        yield return null;
                        times.Add(Time.unscaledDeltaTime * 1000);
                    }
                    var sorted = times.OrderBy(x => x).ToArray();
                    float At(float part) => sorted[(int)((sorted.Length - 1) * part)];
                    float jumps = times.Zip(times.Skip(1), (a, b) => Mathf.Abs(a - b)).Average();
                    report.Add($"{round},{name},{times.Count},{times.Average():0.00},{At(0.5f):0.00},{At(0.95f):0.00},{At(0.99f):0.00},{sorted[^1]:0.0},{times.Count(x => x > At(0.5f) * 1.5f) * 100f / times.Count:0.0},{jumps:0.00},{gpu / Mathf.Max(1, counted):0.00}");
                }
            File.WriteAllLines(Path.Combine(folder, "results.csv"), report);
        }
    }
}
#endif
