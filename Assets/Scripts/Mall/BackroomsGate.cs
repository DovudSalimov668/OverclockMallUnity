using System.Collections;
using System.Linq;
using OverclockMall.Backrooms;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OverclockMall
{
    /// <summary>
    /// The black doors under the mall. Walk into one and you are in a level of the Backrooms. You
    /// keep your body, your bag and your weapons. The mall waits meanwhile, just as you left it, and you come
    /// back out of the door that belongs to the level you leave.
    /// </summary>
    public class BackroomsGate : MonoBehaviour
    {
        const float Reach = 0.75f, Farthest = 90;

        [SerializeField] PlayerMovement player;
        [SerializeField] Hud hud;
        [SerializeField, Tooltip("In the order of the levels. Blue arrow = away from the wall")] Transform[] doors = { };

        readonly MallSleep mall = new();
        GameMode modeBefore;
        int door;
        bool isLeaving;
        PartSpawner parts;
        Camera view;
        CameraClearFlags clearBefore;
        Color colorBefore;
        float farBefore, gravityBefore, gripBefore;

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
            parts = FindAnyObjectByType<PartSpawner>();
            door = level;
            modeBefore = GameChoice.Mode;
            (GameChoice.Mode, GameChoice.Level) = (GameMode.Visit, level);
            parts.Hide();
            mall.Begin(gameObject, player, hud, parts, FindAnyObjectByType<GameData>(), FindAnyObjectByType<ItemIcons>(), FindAnyObjectByType<ShotEffects>(),
                FindAnyObjectByType<GameSounds>(), FindAnyObjectByType<CombatSounds>(), FindAnyObjectByType<GameSettings>(), UnityEngine.EventSystems.EventSystem.current);
            TakeEyes();
            StartCoroutine(Load());
        }

        IEnumerator Load()
        {
            SceneManager.sceneLoaded += OnLoaded;
            player.enabled = false; // there is no floor yet
            yield return SceneManager.LoadSceneAsync(GameChoice.StartScene, LoadSceneMode.Additive);
        }

        // Light and haze belong to the active scene, so it has to change before the level is built.
        void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.SetActiveScene(scene);
            // It has its own display, pause menu and mouse for those who start in the main menu.
            foreach (var menu in Find<PauseMenu>(scene)) menu.enabled = false;
            foreach (var counter in Find<FpsCounter>(scene)) counter.gameObject.SetActive(false);
            foreach (var mouse in Find<UnityEngine.EventSystems.EventSystem>(scene)) mouse.gameObject.SetActive(false);
            foreach (var settings in Find<GameSettings>(scene)) settings.gameObject.SetActive(false);
            foreach (var canvas in Find<Canvas>(scene)) if (canvas.isRootCanvas) canvas.sortingOrder = -1; // the old tape lies behind your own display
            foreach (var game in Find<BackroomsGame>(scene)) game.Bring(player);
        }

        static T[] Find<T>(Scene scene) => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

        // A black, closed world: no sky, and the walls of the mall hide nothing here.
        void TakeEyes()
        {
            view = Camera.main;
            (clearBefore, colorBefore, farBefore) = (view.clearFlags, view.backgroundColor, view.farClipPlane);
            (gravityBefore, gripBefore) = (player.GravityFactor, player.Grip);
            (view.clearFlags, view.backgroundColor, view.farClipPlane, view.useOcclusionCulling) = (CameraClearFlags.SolidColor, Color.black, Farthest, false);
            (player.GravityFactor, player.Grip) = (1, 1);
        }

        void GiveEyesBack()
        {
            (view.clearFlags, view.backgroundColor, view.farClipPlane, view.useOcclusionCulling) = (clearBefore, colorBefore, farBefore, true);
            (player.GravityFactor, player.Grip) = (gravityBefore, gripBefore);
        }

        /// <summary>True in a level that you entered through one of the doors.</summary>
        public static bool IsVisit => FindAnyObjectByType<BackroomsGate>() is { IsAway: true };

        /// <summary>Back to the mall, if you came from there. False if you started in the main menu.</summary>
        public static bool TryReturn(int level = -1)
        {
            var gate = FindAnyObjectByType<BackroomsGate>();
            if (gate == null || !gate.IsAway) return false;
            if (level >= 0 && level < gate.doors.Length) gate.door = level;
            gate.StartCoroutine(gate.Return());
            return true;
        }

        IEnumerator Return()
        {
            if (isLeaving) yield break;
            isLeaving = true;
            GameChoice.Mode = modeBefore;
            Destroy(player.GetComponent<PlayerBody>());
            var level = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(gameObject.scene);
            yield return SceneManager.UnloadSceneAsync(level);
            mall.End();
            GiveEyesBack();
            (player.enabled, player.IsFrozen) = (true, false);
            var exit = doors[door];
            player.JumpTo(exit.position + exit.forward * 1.6f);
            player.transform.rotation = Quaternion.Euler(0, exit.eulerAngles.y, 0);
            parts.Show(player.transform.position);
            hud.ShowMessage("You are back under the mall. The elevator takes you up.");
            IsAway = false;
            isLeaving = false;
        }
    }
}
