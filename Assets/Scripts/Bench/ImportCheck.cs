#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// Tests in the finished program whether your own 3D models work: -importcheck FOLDER. It clicks CHOOSE A FILE once for
    /// every model in FOLDER/ask.txt (somebody has to fill in the window), takes pictures in the menu and in the mall,
    /// and puts everything back as it was.
    /// </summary>
    public class ImportCheck : MonoBehaviour
    {
        string folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var words = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(words, "-importcheck");
            if (i < 0 || i + 1 >= words.Length) return;
            var check = new GameObject("Import Check").AddComponent<ImportCheck>();
            check.folder = words[i + 1];
            DontDestroyOnLoad(check.gameObject);
        }

        IEnumerator Start()
        {
            var log = new List<string>();
            void Say(string line)
            {
                log.Add(line);
                File.WriteAllLines(Path.Combine(folder, "import.txt"), log);
            }
            IEnumerator Shoot(string name)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
                yield return new WaitForSecondsRealtime(0.4f);
            }
            string had = MyModels.Current;
            var before = MyModels.Names;
            Application.runInBackground = true;
            yield return SceneManager.LoadSceneAsync("Backrooms");
            yield return new WaitForSecondsRealtime(2);
            var menu = FindObjectsByType<MonoBehaviour>().First(m => m.GetType().Name == "StartMenu");
            var turn = menu.GetType().GetMethod("Turn", BindingFlags.NonPublic | BindingFlags.Instance);
            turn.Invoke(menu, new[] { Enum.Parse(turn.GetParameters()[0].ParameterType, "Look") });
            yield return new WaitForSecondsRealtime(1.2f);
            var picker = FindAnyObjectByType<ModelPicker>();
            var choose = picker.GetComponentsInChildren<Button>().First(b => b.name == "CHOOSE A FILE");
            foreach (string model in File.ReadAllLines(Path.Combine(folder, "ask.txt")).Where(l => l.Length > 0))
            {
                string name = Path.GetFileNameWithoutExtension(model);
                float start = Time.realtimeSinceStartup;
                choose.onClick.Invoke(); // waits until the window is closed
                yield return new WaitForSecondsRealtime(3);
                Say($"{name}: wears '{MyModels.Current}', says '{string.Join(" | ", picker.GetComponentsInChildren<Text>().Select(t => t.text).Where(t => t.Length > 20))}', {Time.realtimeSinceStartup - start:0.0} s");
                yield return Shoot("menu " + name);
            }
            foreach (string model in MyModels.Names.Except(before).ToArray())
            {
                MyModels.Current = model;
                yield return SceneManager.LoadSceneAsync("Mall");
                yield return new WaitForSecondsRealtime(3);
                var view = FindAnyObjectByType<ThirdPerson>();
                var hadView = view.View;
                view.View = CameraView.Front;
                var player = view.GetComponent<CharacterController>();
                for (float t = 0; t < 1.6f; t += Time.deltaTime)
                {
                    player.Move(view.transform.forward * (4.6f * Time.deltaTime)); // the arms and legs must move with it
                    yield return null;
                }
                yield return Shoot("mall " + Path.GetFileNameWithoutExtension(model));
                Say($"mall {model}: has bones {view.GetComponentInChildren<CyborgBody>(true).ModelHasBones}");
                view.View = CameraView.Eyes;
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Shoot("arms " + Path.GetFileNameWithoutExtension(model));
                var photo = FindAnyObjectByType<PhotoMode>();
                photo.Open();
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Shoot("photo " + Path.GetFileNameWithoutExtension(model));
                photo.OpenList();
                yield return null;
                yield return Shoot("textures " + Path.GetFileNameWithoutExtension(model));
                photo.Close();
                view.View = hadView;
            }
            foreach (string model in MyModels.Names.Except(before)) File.Delete(Path.Combine(MyModels.Folder, model));
            MyModels.Current = had;
            PlayerPrefs.Save();
            Say("DONE");
            Application.Quit();
        }
    }
}
#endif
