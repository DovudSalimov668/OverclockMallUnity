#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using OverclockMall.Backrooms;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OverclockMall
{
    /// <summary>
    /// Checks inside a finished program that the mall works: missions, energy field and all real weapons.
    /// Start it with: Bench.exe -mallcheck FOLDER. It writes mall.txt and pictures there.
    /// </summary>
    public class MallCheck : MonoBehaviour
    {
        string folder;
        readonly StringBuilder report = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var all = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(all, "-mallcheck");
            if (i < 0 || i + 1 >= all.Length) return;
            var check = new GameObject("Mall Check").AddComponent<MallCheck>();
            check.folder = all[i + 1];
            DontDestroyOnLoad(check.gameObject);
        }

        void Say(string line) => report.AppendLine(line);

        IEnumerator Start()
        {
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(2);
            Say($"First scene: {SceneManager.GetActiveScene().name}, menu: {FindAnyObjectByType<StartMenu>() != null}");
            yield return Picture("menu");
            int creative = PlayerPrefs.GetInt("creative", 0);
            PlayerPrefs.SetInt("creative", 0);
            yield return SceneManager.LoadSceneAsync(GameChoice.MallScene);
            yield return new WaitForSecondsRealtime(3);
            PlayerPrefs.SetInt("creative", creative);

            var player = FindAnyObjectByType<PlayerHealth>();
            var gear = player.GetComponent<PlayerGear>();
            var pickup = player.GetComponent<PlayerPickup>();
            var data = FindAnyObjectByType<GameData>();
            var box = FindAnyObjectByType<Hud>().transform.Find("Mission Box");
            Say($"Mission box: {box != null && box.gameObject.activeInHierarchy}");
            Say($"Robots on the ground floor: {FindAnyObjectByType<RobotSpawner>().Robots.Count(r => Mathf.Abs(r.transform.position.y) < 4)}");

            int real = 0, all = 0;
            foreach (var def in data.FusionData.Tables.bases.Where(b => b.category == "melee"))
            {
                all++;
                if (RealWeapons.Mesh(def.model.shape) != null) real++;
            }
            Say($"Close-range weapons: {all}, with a real model: {real}");
            var hammer = data.Fusion.Make(data.FusionData.Tables.bases.First(b => b.id == "sledgehammer"), 3, new SeededRandom(7));
            pickup.Backpack.TryAdd(hammer);
            Say($"Sledgehammer in the hand: {gear.PutOn(hammer)}");

            Vector3 here = player.transform.position;
            var table = FindAnyObjectByType<MallWorkbenches>().Tables.OrderBy(t => (t - here).sqrMagnitude).First();
            player.transform.rotation = Quaternion.LookRotation(Vector3.back);
            player.GetComponent<PlayerMovement>().JumpTo(new Vector3(table.x, here.y, table.z + 3));
            yield return new WaitForSecondsRealtime(1.5f);
            Say($"Safe at the workbench: {player.IsSafe}");
            yield return Picture("field");
            player.GetComponent<PlayerMovement>().JumpTo(here);
            yield return new WaitForSecondsRealtime(1);
            Say($"Safe far away: {player.IsSafe}");
            File.WriteAllText(Path.Combine(folder, "mall.txt"), report.ToString());
            Application.Quit();
        }

        IEnumerator Picture(string name)
        {
            yield return new WaitForEndOfFrame();
            var picture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
            Destroy(picture);
        }
    }
}
#endif
