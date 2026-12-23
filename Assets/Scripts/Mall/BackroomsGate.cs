using System.Collections;
using System.Collections.Generic;
using OverclockMall.Backrooms;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OverclockMall
{
    /// <summary>
    /// The black doors under the mall. Walk into one and you fall into a level of the Backrooms. The mall
    /// waits meanwhile, just as you left it, and you come back out of the same door.
    /// </summary>
    public class BackroomsGate : MonoBehaviour
    {
        const float Reach = 0.75f;

        [SerializeField] PlayerMovement player;
        [SerializeField] Hud hud;
        [SerializeField, Tooltip("In the order of the levels. Blue arrow = away from the wall")] Transform[] doors = { };
        [SerializeField] AudioSource fall;

        readonly List<GameObject> asleep = new();
        readonly List<Behaviour> paused = new();
        GameMode modeBefore;
        int door;

        public bool IsAway { get; private set; }
        public Transform[] Doors => doors;

        void Update()
        {
            if (IsAway || Time.timeScale == 0) return;
            for (int i = 0; i < doors.Length; i++)
                if ((player.transform.position - doors[i].position).sqrMagnitude < Reach * Reach) { Enter(i); return; }
        }

        public void Enter(int level)
        {
            if (IsAway) return;
            IsAway = true;
            door = level;
            modeBefore = GameChoice.Mode;
            (GameChoice.Mode, GameChoice.Level) = (GameMode.Escape, level);
            if (fall.clip != null) fall.Play();
            FallAsleep();
            StartCoroutine(Load());
        }

        IEnumerator Load()
        {
            SceneManager.sceneLoaded += OnLoaded;
            yield return SceneManager.LoadSceneAsync(GameChoice.StartScene, LoadSceneMode.Additive);
        }

        // Light and haze belong to the active scene, so it has to change before the level is built.
        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.SetActiveScene(scene);
        }

        // Everything stops, except for the maps of the robots: they would take seconds to make again.
        void FallAsleep()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root == gameObject || !root.activeSelf) continue;
                if (!root.TryGetComponent<WalkMap>(out _))
                {
                    Sleep(root);
                    continue;
                }
                foreach (Transform child in root.transform) if (child.gameObject.activeSelf) Sleep(child.gameObject);
                foreach (var part in root.GetComponents<Behaviour>())
                {
                    if (part is WalkMap || !part.enabled) continue;
                    part.enabled = false;
                    paused.Add(part);
                }
            }

            void Sleep(GameObject thing)
            {
                thing.SetActive(false);
                asleep.Add(thing);
            }
        }

        /// <summary>True in a level that you entered through one of the doors.</summary>
        public static bool IsVisit => FindAnyObjectByType<BackroomsGate>() is { IsAway: true };

        /// <summary>Back to the mall, if you came from there. False if you started in the main menu.</summary>
        public static bool TryReturn()
        {
            var gate = FindAnyObjectByType<BackroomsGate>();
            if (gate == null || !gate.IsAway) return false;
            gate.StartCoroutine(gate.Return());
            return true;
        }

        IEnumerator Return()
        {
            GameChoice.Mode = modeBefore;
            var level = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(gameObject.scene);
            yield return SceneManager.UnloadSceneAsync(level);
            foreach (var thing in asleep) if (thing != null) thing.SetActive(true);
            foreach (var part in paused) if (part != null) part.enabled = true;
            asleep.Clear();
            paused.Clear();
            var exit = doors[door];
            player.JumpTo(exit.position + exit.forward * 1.6f);
            player.transform.rotation = Quaternion.Euler(0, exit.eulerAngles.y, 0);
            hud.ShowMessage("You are back under the mall. The elevator takes you up.");
            IsAway = false;
        }
    }
}
