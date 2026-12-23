using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OverclockMall.Backrooms
{
    /// <summary>The first screen of the game: choose a mode, choose a level, and go.</summary>
    public class StartMenu : MonoBehaviour
    {
        [Serializable]
        public class ModeText
        {
            public GameMode mode;
            public string title;
            [TextArea] public string text;
        }

        const float WalkSpeed = 1.1f, TurnSpeed = 38;

        [SerializeField] BackroomsGame game;
        [SerializeField] PlayerMovement movement;
        [SerializeField] VhsScreen vhs;
        [SerializeField] GameObject window, levelBox;
        [SerializeField] ModeText[] modes;
        [SerializeField, Tooltip("In the order of the modes")] Button[] modeButtons;
        [SerializeField] Button[] levelButtons;
        [SerializeField] Button startButton, quitButton;
        [SerializeField] Text title, text, record;

        readonly Color normal = new(0.15f, 0.15f, 0.17f), chosen = new(0.91f, 0, 0.11f);
        Vector2Int goal;
        int mode, level;

        public ModeText[] Modes { get => modes; set => modes = value; }

        void Start()
        {
            bool show = !BackroomsGate.IsVisit;
            window.SetActive(show);
            for (int i = 0; i < modeButtons.Length; i++)
            {
                int number = i; // a new variable, so that every button remembers its own number
                modeButtons[i].onClick.AddListener(() => ChooseMode(number));
            }
            for (int i = 0; i < levelButtons.Length; i++)
            {
                int number = i;
                levelButtons[i].onClick.AddListener(() => ChooseLevel(number));
            }
            startButton.onClick.AddListener(Go);
            quitButton.onClick.AddListener(PauseMenu.Quit);
            if (!show) return;
            Time.timeScale = 1;
            movement.MouseIsFree = true;
            movement.enabled = false; // the camera walks by itself
            movement.transform.position = Maze.Middle(game.Level.StartCell) + Vector3.up * 0.05f;
            goal = game.Level.StartCell;
            level = Mathf.Clamp(GameChoice.Reached, 0, levelButtons.Length - 1);
            ChooseMode(Mathf.Clamp(PlayerPrefs.GetInt("lastMode", 0), 0, modes.Length - 1));
        }

        void ChooseMode(int number)
        {
            mode = number;
            for (int i = 0; i < modeButtons.Length; i++) modeButtons[i].image.color = i == mode ? chosen : normal;
            var now = modes[mode];
            title.text = now.title;
            text.text = now.text;
            levelBox.SetActive(now.mode is GameMode.Escape or GameMode.Blackout or GameMode.TimeAttack or GameMode.Explore);
            int best = GameChoice.Best(now.mode);
            record.text = best == 0 ? "" : now.mode == GameMode.Endless ? $"YOUR RECORD:  {best} LEVELS" : "YOU HAVE ESCAPED BEFORE";
            vhs.Burst(0.3f);
            ChooseLevel(level);
        }

        void ChooseLevel(int number)
        {
            level = number;
            for (int i = 0; i < levelButtons.Length; i++) levelButtons[i].image.color = i == level ? chosen : normal;
        }

        void Go()
        {
            var now = modes[mode].mode;
            PlayerPrefs.SetInt("lastMode", mode);
            GameChoice.Mode = now;
            GameChoice.Level = level;
            PlayerPrefs.Save();
            if (now is GameMode.Mall or GameMode.Creative)
            {
                PlayerPrefs.SetInt("creative", now == GameMode.Creative ? 1 : 0);
                vhs.SetStatic(1);
                SceneManager.LoadScene(GameChoice.MallScene);
                return;
            }
            window.SetActive(false);
            movement.enabled = true;
            movement.MouseIsFree = false;
            game.Begin(now, levelBox.activeSelf ? level : UnityEngine.Random.Range(0, levelButtons.Length));
        }

        void Update()
        {
            if (!window.activeSelf || game.Level.Maze == null) return;
            var maze = game.Level.Maze;
            var walker = movement.transform;
            var here = maze.CellAt(walker.position);
            if (here == goal) goal = new Vector2Int(UnityEngine.Random.Range(0, maze.Width), UnityEngine.Random.Range(0, maze.Depth));
            Vector3 way = Maze.Middle(maze.Next(here, goal)) - walker.position;
            way.y = 0;
            if (way.sqrMagnitude < 0.01f) return;
            var look = Quaternion.LookRotation(way);
            walker.rotation = Quaternion.RotateTowards(walker.rotation, look, TurnSpeed * Time.deltaTime);
            // Straight on only while it looks about that way, or it would walk sideways.
            if (Quaternion.Angle(walker.rotation, look) < 60) walker.position += Vector3.ClampMagnitude(way, WalkSpeed * Time.deltaTime);
        }
    }
}
