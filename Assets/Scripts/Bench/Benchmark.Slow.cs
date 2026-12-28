#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace OverclockMall
{
    // Writes down what Unity was busy with in every slow frame, and what is in memory.
    public partial class Benchmark
    {
        const float Slow = 8; // milliseconds
        readonly List<string> report = new();

        IEnumerator FindSlowFrames(int run, (Vector3, Vector3)[] way)
        {
            CountMemory(run);
            report.Add($"WINDOW {Screen.fullScreenMode}, {Screen.width}x{Screen.height}, VSync {QualitySettings.vSyncCount}, {Screen.currentResolution.refreshRateRatio.value:0} Hz");
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var recorders = new List<(string name, ProfilerRecorder recorder)>();
            foreach (var handle in handles)
            {
                var about = ProfilerRecorderHandle.GetDescription(handle);
                if (about.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds) recorders.Add((about.Name, ProfilerRecorder.StartNew(about.Category, about.Name, 1)));
            }
            int collections = GC.CollectionCount(0);
            float start = Time.realtimeSinceStartup, total = SecondsPerLine * way.Length;
            yield return null;
            while (Time.realtimeSinceStartup - start is var t && t < total)
            {
                Follow(way, t / SecondsPerLine);
                int now = GC.CollectionCount(0);
                float ms = Time.unscaledDeltaTime * 1000;
                if (ms > Slow && t > 1)
                {
                    var busy = recorders.Where(r => r.recorder.Valid && r.recorder.LastValue > 1500000).OrderByDescending(r => r.recorder.LastValue).Take(22);
                    report.Add($"run {run} at {t:0.0} s: {ms:0.0} ms, garbage collections {now - collections}: " + string.Join(", ", busy.Select(b => $"{b.name} {b.recorder.LastValue / 1e6:0.0}")));
                    yield return null; // writing this down is slow too, so skip a frame
                }
                collections = GC.CollectionCount(0);
                yield return null;
            }
            foreach (var (_, recorder) in recorders) recorder.Dispose();
            File.WriteAllLines(Path.Combine(folder, "slow.txt"), report);
            File.WriteAllLines(Path.Combine(folder, "results.csv"), report);
        }

        void CountMemory(int run)
        {
            string Count<T>() where T : UnityEngine.Object
            {
                var all = Resources.FindObjectsOfTypeAll<T>();
                long size = all.Sum(x => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x));
                var most = all.GroupBy(x => x.name).OrderByDescending(g => g.Count()).Take(6).Select(g => $"{g.Key} x{g.Count()}");
                return $"{typeof(T).Name} {all.Length} ({size / 1048576f:0.0} MB: {string.Join(", ", most)})";
            }
            report.Add($"MEMORY before run {run}: C# {GC.GetTotalMemory(false) / 1048576f:0.0} MB | {Count<Mesh>()} | {Count<Material>()} | {Count<Texture>()} | {Count<AudioClip>()} | {Count<AnimationClip>()}");
        }
    }
}
#endif
