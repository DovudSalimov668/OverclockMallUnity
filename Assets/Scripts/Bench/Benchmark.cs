#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OverclockMall
{
    /// <summary>
    /// Measures the speed of the game, always along the same way. It is only in Development Builds, and only runs
    /// if you start the program with: -bench FOLDER [-benchruns 3] [-benchshots] [-benchquick] [-benchcosts] [-benchvariants] [-benchslow] [-benchvsync] [-benchpacing]
    /// </summary>
    [DefaultExecutionOrder(10000)] // after everything else that moves the camera
    public partial class Benchmark : MonoBehaviour
    {
        // Lines through the mall that are free of walls: from, to. The camera looks along the line.
        static readonly (Vector3 from, Vector3 to)[] mallWay =
        {
            (new(-60, -3.4f, 2.5f), new(60, -3.4f, 2.5f)), (new(60, 1.6f, 2.5f), new(-60, 1.6f, 2.5f)),
            (new(-60, 6.6f, -14), new(60, 6.6f, -14)), (new(29.5f, 6.6f, 33), new(29.5f, 6.6f, -33)),
            (new(60, 11.6f, -14), new(-60, 11.6f, -14)), (new(-60, 26.6f, -15), new(60, 26.6f, -15))
        };
        const float SecondsPerLine = 10, CampusSeconds = 20, WarmUp = 5;

        static readonly (string name, ProfilerCategory category, string counter)[] counters =
        {
            ("gcBytes", ProfilerCategory.Memory, "GC Allocated In Frame"), ("ram", ProfilerCategory.Memory, "Total Used Memory"),
            ("vram", ProfilerCategory.Memory, "Gfx Used Memory"), ("drawCalls", ProfilerCategory.Render, "Draw Calls Count"),
            ("setPass", ProfilerCategory.Render, "SetPass Calls Count"), ("triangles", ProfilerCategory.Render, "Triangles Count")
        };

        string folder;
        Camera view;
        PlayerMovement player;
        Vector3 place;
        Quaternion turn;
        bool isHolding;
        readonly List<string> lines = new() { "run,part,frames,avg,p95,p99,max,cpuMain,cpuRender,gpu,gpu99,gcBytes,ram,vram,drawCalls,setPass,triangles" };

        static string Argument(string name)
        {
            var all = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(all, name);
            return i < 0 ? null : i + 1 < all.Length ? all[i + 1] : "";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (Argument("-bench") is not { Length: > 0 } where) return;
            var bench = new GameObject("Benchmark").AddComponent<Benchmark>();
            bench.folder = where;
            DontDestroyOnLoad(bench.gameObject);
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture; // 1.5, never 1,5
            Application.runInBackground = true;
            foreach (var device in UnityEngine.InputSystem.InputSystem.devices.ToArray())
                UnityEngine.InputSystem.InputSystem.DisableDevice(device); // a click or a key would spoil the numbers. Alt+F4 still works
            ShowSign();
            int runs = int.TryParse(Argument("-benchruns"), out int n) ? n : 1;
            float scale = Argument("-benchquick") != null ? 0.1f : 1; // only to try whether everything works
            for (int run = 1; run <= runs; run++)
            {
                UnityEngine.Random.InitState(12345);
                yield return SceneManager.LoadSceneAsync("Mall");
                (QualitySettings.vSyncCount, Application.targetFrameRate) = (Argument("-benchvsync") != null ? 1 : 0, -1);
                yield return new WaitForSecondsRealtime(1); // first the game puts the saved settings in place, then we replace them
                Prepare();
                Follow(mallWay, 0);
                isHolding = true;
                yield return new WaitForSecondsRealtime(WarmUp);
                if (Argument("-benchcosts") != null)
                {
                    yield return Costs();
                    Application.Quit();
                    yield break;
                }
                if (Argument("-benchpacing") != null)
                {
                    yield return ComparePacing(mallWay);
                    Application.Quit();
                    yield break;
                }
                if (Argument("-benchslow") != null)
                {
                    yield return FindSlowFrames(run, mallWay);
                    continue;
                }
                bool isComparing = Argument("-benchvariants") != null;
                if (isComparing) yield return Variants("mall", mallWay);
                if (run == 1) ScreenCapture.CaptureScreenshot(Path.Combine(folder, "check.png")); // to see that the camera is right
                yield return new WaitForSecondsRealtime(1);
                if (!isComparing) yield return Record(run, "mall", mallWay, SecondsPerLine * scale);
                if (run == 1 && Argument("-benchshots") != null) yield return Shots("mall", mallWay);

                isHolding = false;
                FindAnyObjectByType<CampusGate>().Enter();
                while (!FindAnyObjectByType<CampusGate>().IsAway) yield return null;
                var here = player.transform;
                Vector3 eye = here.position + Vector3.up * 1.6f;
                var campusWay = new[] { (eye, eye + here.forward * 40 + Vector3.up * 4), (eye + Vector3.up * 6, eye + Vector3.up * 6 + here.right * 40) };
                Follow(campusWay, 0);
                isHolding = true;
                yield return new WaitForSecondsRealtime(WarmUp);
                if (isComparing)
                {
                    yield return Variants("campus", campusWay);
                    Application.Quit();
                    yield break;
                }
                yield return Record(run, "campus", campusWay, CampusSeconds / campusWay.Length * scale);
                if (run == 1 && Argument("-benchshots") != null) yield return Shots("campus", campusWay);
                isHolding = false;
            }
            if (report.Count == 0) File.WriteAllLines(Path.Combine(folder, "results.csv"), lines);
            Application.Quit();
        }

        void ShowSign()
        {
            var sign = new GameObject("Sign", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            DontDestroyOnLoad(sign);
            sign.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            sign.GetComponent<Canvas>().sortingOrder = 30000;
            var text = new GameObject("Text").AddComponent<UnityEngine.UI.Text>();
            text.transform.SetParent(sign.transform, false);
            text.rectTransform.sizeDelta = new Vector2(1600, 200);
            text.rectTransform.anchoredPosition = new Vector2(0, 300);
            (text.font, text.fontSize, text.alignment, text.color) = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), 60, TextAnchor.MiddleCenter, Color.yellow);
            text.text = "MEASURING THE SPEED - PLEASE DON'T TOUCH";
        }

        void Prepare()
        {
            player = FindAnyObjectByType<PlayerMovement>();
            view = Camera.main;
            view.fieldOfView = 75; // not the saved one
            player.enabled = false;
            if (player.TryGetComponent(out CharacterController body)) body.enabled = false;
            int savedView = PlayerPrefs.GetInt("thirdPerson", 0);
            player.GetComponent<ThirdPerson>().View = CameraView.Eyes; // or the camera would be inside the head of your own character
            PlayerPrefs.SetInt("thirdPerson", savedView);
            var health = player.GetComponent<Health>();
            health.ExtraMax = 1000000; // the enemies attack, but can't end the test
            health.Refill();
            FindAnyObjectByType<CreativeMode>().IsOn = false;
            FindAnyObjectByType<RobotSpawner>().IsOn = true;
        }

        void Follow((Vector3 from, Vector3 to)[] way, float t)
        {
            int i = Mathf.Min((int)t, way.Length - 1);
            place = Vector3.Lerp(way[i].from, way[i].to, t - i);
            turn = Quaternion.LookRotation(way[i].to - way[i].from) * Quaternion.Euler(0, Mathf.Sin((t - i) * Mathf.PI * 4) * 50, 0); // look left and right
        }

        void LateUpdate()
        {
            if (!isHolding || view == null) return;
            player.transform.SetPositionAndRotation(place - Vector3.up * 1.6f, Quaternion.Euler(0, turn.eulerAngles.y, 0));
            view.transform.SetPositionAndRotation(place, turn);
        }

        IEnumerator Record(int run, string part, (Vector3, Vector3)[] way, float seconds)
        {
            GC.Collect();
            var recorders = counters.Select(c => ProfilerRecorder.StartNew(c.category, c.counter, 1)).ToArray();
            var sums = new double[counters.Length];
            const int Most = 200000;
            List<float> frames = new(Most), main = new(Most), render = new(Most), gpu = new(Most);
            var timing = new FrameTiming[1];
            float start = Time.realtimeSinceStartup, total = seconds * way.Length;
            yield return null;
            while (Time.realtimeSinceStartup - start is var t && t < total)
            {
                Follow(way, t / seconds);
                frames.Add(Time.unscaledDeltaTime * 1000);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                {
                    main.Add((float)timing[0].cpuMainThreadFrameTime);
                    render.Add((float)timing[0].cpuRenderThreadFrameTime);
                    if (timing[0].gpuFrameTime > 0) gpu.Add((float)timing[0].gpuFrameTime);
                }
                for (int i = 0; i < sums.Length; i++) sums[i] += recorders[i].LastValue;
                yield return null;
            }
            var means = sums.Select(s => (s / frames.Count).ToString("0"));
            string Mean(List<float> all) => all.Count > 0 ? all.Average().ToString("0.00") : "none";
            string Part(List<float> all, float p) { if (all.Count == 0) return "none"; var sorted = all.OrderBy(x => x).ToList(); return sorted[(int)((sorted.Count - 1) * p)].ToString("0.00"); }
            lines.Add(string.Join(",", new[] { run.ToString(), part, frames.Count.ToString(), Mean(frames), Part(frames, 0.95f), Part(frames, 0.99f), Part(frames, 1),
                Mean(main), Mean(render), Mean(gpu), Part(gpu, 0.99f) }.Concat(means)));
            File.WriteAllLines(Path.Combine(folder, $"frames_{part}_{run}.csv"), frames.Select(f => f.ToString("0.000")));
            foreach (var recorder in recorders) recorder.Dispose();
        }

        // Two pictures per line, always from the same places and without enemies.
        IEnumerator Shots(string part, (Vector3, Vector3)[] way)
        {
            FindAnyObjectByType<RobotSpawner>().IsOn = false;
            var canvases = FindObjectsByType<Canvas>().Where(c => c.enabled).ToArray();
            foreach (var canvas in canvases) canvas.enabled = false;
            for (int i = 0; i < way.Length * 2; i++)
            {
                Follow(way, i / 2 + (i % 2 == 0 ? 0.2f : 0.7f));
                yield return new WaitForSecondsRealtime(1.5f);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{part}_{i}.png"));
                yield return new WaitForSecondsRealtime(0.5f);
            }
            foreach (var canvas in canvases) canvas.enabled = true;
            FindAnyObjectByType<RobotSpawner>().IsOn = true;
        }
    }
}
#endif
