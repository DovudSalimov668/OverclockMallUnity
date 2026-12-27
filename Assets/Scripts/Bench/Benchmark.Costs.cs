#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OverclockMall
{
    // Finds out what each part of the picture costs: it switches one thing off, measures, and switches it on again.
    public partial class Benchmark
    {
        IEnumerator Costs()
        {
            FindAnyObjectByType<RobotSpawner>().IsOn = false;
            var data = view.GetUniversalAdditionalCameraData();
            var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            var aa = data.antialiasing;
            var occlusion = Resources.FindObjectsOfTypeAll<ScriptableRendererFeature>().Where(x => x.isActive).ToArray();
            var lights = FindObjectsByType<Light>().Where(l => l.enabled && l.type != LightType.Directional).ToArray();
            var canvases = FindObjectsByType<Canvas>().Where(c => c.enabled && c.name != "Sign").ToArray();
            var meshes = FindObjectsByType<MeshRenderer>().Where(m => m.enabled).ToArray();
            var clear = meshes.Where(m => m.sharedMaterials.Any(x => x != null && x.renderQueue > 2500)).ToArray();
            void Show(IEnumerable<Renderer> all, bool on) { foreach (var one in all) one.enabled = on; }
            IEnumerable<Renderer> OtherFloors() => meshes.Where(m => m.bounds.min.y > place.y + 4 || m.bounds.max.y < place.y - 2.5f);

            var tests = new (string name, Action<bool> set)[]
            {
                ("everything on", _ => { }),
                ("effects (post-processing)", on => data.renderPostProcessing = on),
                ("smooth edges (SMAA)", on => data.antialiasing = on ? aa : AntialiasingMode.None),
                ("ambient occlusion (SSAO)", on => { foreach (var one in occlusion) one.SetActive(on); }),
                ("copy of the picture (opaque texture)", on => data.requiresColorTexture = on),
                ("lamps", on => { foreach (var one in lights) one.enabled = on; }),
                ("windows and numbers (UI)", on => { foreach (var one in canvases) one.enabled = on; }),
                ("glass and other clear things", on => Show(clear, on)),
                ("other floors", on => Show(OtherFloors(), on)),
                ("half the pixels each way", on => urp.renderScale = on ? 1 : 0.5f),
                ("everything on again", _ => { })
            };
            var table = new List<string> { "place," + string.Join(",", tests.Select(t => t.name + " gpu," + t.name + " cpu")) };
            for (int spot = 0; spot < mallWay.Length; spot++)
            {
                Follow(mallWay, spot + 0.2f);
                yield return new WaitForSecondsRealtime(1);
                var row = new List<string> { "mall " + spot };
                foreach (var (_, set) in tests)
                {
                    set(false);
                    yield return new WaitForSecondsRealtime(0.3f);
                    double gpu = 0, cpu = 0;
                    int count = 0;
                    var timing = new FrameTiming[1];
                    for (float end = Time.realtimeSinceStartup + 0.8f; Time.realtimeSinceStartup < end;)
                    {
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) (gpu, cpu, count) = (gpu + timing[0].gpuFrameTime, cpu + timing[0].cpuMainThreadFrameTime, count + 1);
                        yield return null;
                    }
                    set(true);
                    row.Add((gpu / count).ToString("0.00"));
                    row.Add((cpu / count).ToString("0.00"));
                }
                table.Add(string.Join(",", row));
            }
            File.WriteAllLines(Path.Combine(folder, "costs.csv"), table);
            File.WriteAllLines(Path.Combine(folder, "results.csv"), table);
        }
    }
}
#endif
