#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OverclockMall
{
    /// <summary>
    /// Tests the VIDEO page in the finished program: -videocheck FOLDER. Unity leaves out parts of the shaders that seem
    /// unused, so a setting can work in the Editor and look broken here. Takes pictures, measures, and puts everything back.
    /// </summary>
    public class VideoCheck : MonoBehaviour
    {
        string folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var words = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(words, "-videocheck");
            if (i < 0 || i + 1 >= words.Length) return;
            var check = new GameObject("Video Check").AddComponent<VideoCheck>();
            check.folder = words[i + 1];
            DontDestroyOnLoad(check.gameObject);
        }

        IEnumerator Start()
        {
            var log = new List<string>();
            var lines = VideoSettings.Lines;
            var before = lines.Select(l => l.get()).ToArray();
            SettingChoice Line(string start) => lines.First(l => l.name.StartsWith(start));
            void Say(string line)
            {
                log.Add(line);
                File.WriteAllLines(Path.Combine(folder, "video.txt"), log);
            }
            IEnumerator Look(string start, int value)
            {
                var line = Line(start);
                line.set(value);
                yield return new WaitForSecondsRealtime(0.7f);
                int from = Time.frameCount;
                float time = Time.realtimeSinceStartup;
                yield return new WaitForSecondsRealtime(1);
                Say($"{start} {value} ({line.Words}): {(Time.realtimeSinceStartup - time) * 1000 / (Time.frameCount - from):0.00} ms, {Screen.width} x {Screen.height}, {Screen.fullScreenMode}");
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, start + value + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            Application.runInBackground = true;
            yield return SceneManager.LoadSceneAsync("Mall");
            yield return new WaitForSecondsRealtime(3);
            foreach (var (start, values) in new (string, int[])[]
            {
                ("QUALITY", new[] { 2, 0, 1, 3 }), ("SHARPNESS", new[] { 0 }), ("SHADOWS", new[] { 0 }), ("TEXTURES", new[] { 0 }), ("DARK", new[] { 0 }),
                ("SMOOTH", new[] { 1, 2, 4 }), ("GLOW", new[] { 0 }), ("TAPE", new[] { 0 }), ("BRIGHTNESS", new[] { 10 })
            })
            {
                foreach (int value in values)
                {
                    VideoSettings.Reset();
                    Line("FRAMES").set(4); // no limit, to see what each choice costs
                    yield return Look(start, value);
                }
            }
            VideoSettings.Reset();
            var sizes = Line("RESOLUTION").choices();
            yield return Look("RESOLUTION", Array.IndexOf(sizes, "1280 x 720"));
            yield return Look("WINDOW", 0);
            yield return Look("RESOLUTION", Array.IndexOf(sizes, "1920 x 1200"));
            yield return Look("WINDOW", 1);
            for (int i = 2; i < lines.Length; i++) if (lines[i].name != "QUALITY") lines[i].set(before[i]);
            PlayerPrefs.Save();
            Say("done");
            Application.Quit();
        }
    }
}
#endif
