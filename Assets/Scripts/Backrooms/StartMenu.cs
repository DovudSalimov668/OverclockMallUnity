using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OverclockMall.Backrooms
{
    /// <summary>
    /// The first screen of the game. Three pages lie beside your character: the main menu, the modes and
    /// levels of the Backrooms, and the page where you change your looks.
    /// </summary>
    public class StartMenu : MonoBehaviour
    {
        public enum Page { Main, Rooms, Look }

        [Serializable]
        public class ModeText
        {
            public GameMode mode;
            public string title;
            [TextArea] public string text;
        }

        const int Rooms = 2, Look = 3, Quit = 4; // rows of the main menu. The first two are the mall and creative

        [SerializeField] BackroomsGame game;
        [SerializeField] PlayerMovement movement;
        [SerializeField] VhsScreen vhs;
        [SerializeField] MenuStage stage;
        [SerializeField] ScreenWipe wipe;
        [SerializeField] LookPanel looks;
        [SerializeField] GameObject window, infoBox, levelBox, hints;
        [SerializeField, Tooltip("In the order of Page")] GameObject[] pages;
        [SerializeField, Tooltip("For the rows of the main menu, then for the modes of the Backrooms")] ModeText[] modes;
        [SerializeField] MenuEntry[] mainRows, roomRows;
        [SerializeField] Button[] levelButtons;
        [SerializeField] Button startButton;
        [SerializeField] Button[] backButtons;
        [SerializeField] Text title, text, record;
        [SerializeField] AudioSource sounds;
        [SerializeField] AudioClip hover, click;

        readonly Color normal = new(0.15f, 0.15f, 0.17f);
        Page page;
        SettingsPage settings;
        int mainRow, roomRow, level;

        public ModeText[] Modes { get => modes; set => modes = value; }
        public Page Now => page;

        void Start()
        {
            bool show = !BackroomsGate.IsVisit;
            window.SetActive(show);
            stage.gameObject.SetActive(show);
            vhs.gameObject.SetActive(!show); // no old tape in front of the menu
            if (!show) return;

            if (window.GetComponentInParent<AccentPaint>(true) is { } paint) SkinPicker.AddTo(window.transform, Vector2.one, new(-200, -70), paint);
            settings = SettingsPage.AddTo(window.transform, Vector2.one, new(-497, -70));
            for (int i = 0; i < mainRows.Length; i++)
            {
                int number = i; // a new variable, so that every row remembers its own number
                mainRows[i].Hovered += () => { if (!wipe.IsBusy) ChooseMain(number); };
                mainRows[i].Clicked += () => { if (wipe.IsBusy) return; ChooseMain(number); Go(); };
            }
            for (int i = 0; i < roomRows.Length; i++)
            {
                int number = i;
                roomRows[i].Clicked += () => ChooseRoom(number);
            }
            for (int i = 0; i < levelButtons.Length; i++)
            {
                int number = i;
                levelButtons[i].onClick.AddListener(() => { ChooseLevel(number); Sound(hover); });
            }
            startButton.onClick.AddListener(Go);
            foreach (var back in backButtons) back.onClick.AddListener(() => Open(Page.Main));

            looks.Opened += part => stage.LookAt(part, true);
            looks.Changed += part => stage.Dress(part == null);

            Time.timeScale = 1;
            movement.MouseIsFree = true;
            movement.enabled = false;
            level = Mathf.Clamp(GameChoice.Reached, 0, levelButtons.Length - 1);
            var last = (GameMode)PlayerPrefs.GetInt("lastGame", (int)GameMode.Mall);
            roomRow = Mathf.Max(0, Array.FindIndex(modes, m => m.mode == last) - mainRows.Length);
            mainRow = last switch { GameMode.Mall => 0, GameMode.Creative => 1, _ => Rooms };
            Turn(Page.Main);
        }

        // --- Pages ---

        void Open(Page next)
        {
            Sound(click);
            wipe.Run(() => Turn(next));
        }

        void Turn(Page next)
        {
            page = next;
            for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == (int)page);
            infoBox.SetActive(page != Page.Look);
            hints.SetActive(page != Page.Look);
            startButton.gameObject.SetActive(page == Page.Rooms);
            stage.LookAt(null, false);
            if (page == Page.Main) ChooseMain(mainRow);
            else if (page == Page.Rooms) ChooseRoom(roomRow);
            else
            {
                stage.Show("Studio");
                looks.Open();
            }
        }

        void ChooseMain(int number)
        {
            if (page != Page.Main) return;
            if (number != mainRow) Sound(hover);
            mainRow = number;
            for (int i = 0; i < mainRows.Length; i++) mainRows[i].IsChosen = i == mainRow;
            stage.Show(mainRow switch { 0 => "Mall", 1 => "Creative", Rooms => "Backrooms", _ => "Studio" });
            levelBox.SetActive(false);
            Describe(modes[mainRow], "");
        }

        void ChooseRoom(int number)
        {
            if (page != Page.Rooms) return;
            if (number != roomRow) Sound(hover);
            roomRow = number;
            for (int i = 0; i < roomRows.Length; i++) roomRows[i].IsChosen = i == roomRow;
            stage.Show("Backrooms");
            var now = modes[mainRows.Length + roomRow];
            levelBox.SetActive(now.mode != GameMode.Endless);
            int best = GameChoice.Best(now.mode);
            Describe(now, best == 0 ? "" : now.mode == GameMode.Endless ? $"YOUR RECORD:  {best} LEVELS" : "YOU HAVE ESCAPED BEFORE");
            ChooseLevel(level);
        }

        void Describe(ModeText now, string best) => (title.text, text.text, record.text) = (now.title, now.text, best);

        void ChooseLevel(int number)
        {
            level = number;
            for (int i = 0; i < levelButtons.Length; i++) levelButtons[i].image.color = i == level ? Accent.Now : normal;
        }

        // --- Start ---

        void Go()
        {
            if (wipe.IsBusy) return;
            if (page == Page.Rooms) { Begin(modes[mainRows.Length + roomRow].mode); return; }
            if (mainRow == Rooms) Open(Page.Rooms);
            else if (mainRow == Look) Open(Page.Look);
            else if (mainRow == Quit) PauseMenu.Quit();
            else Begin(modes[mainRow].mode);
        }

        void Begin(GameMode now)
        {
            Sound(click);
            PlayerPrefs.SetInt("lastGame", (int)now);
            GameChoice.Mode = now;
            GameChoice.Level = level;
            PlayerPrefs.Save();
            if (now is GameMode.Mall or GameMode.Creative)
            {
                PlayerPrefs.SetInt("creative", now == GameMode.Creative ? 1 : 0);
                wipe.Run(() => SceneManager.LoadScene(GameChoice.MallScene), "THE DOORS ARE OPENING");
                return;
            }
            bool isRandom = !levelBox.activeSelf;
            wipe.Run(() =>
            {
                window.SetActive(false);
                stage.gameObject.SetActive(false);
                vhs.gameObject.SetActive(true);
                movement.enabled = true;
                movement.MouseIsFree = false;
                game.Begin(now, isRandom ? UnityEngine.Random.Range(0, levelButtons.Length) : level);
            });
        }

        void Sound(AudioClip clip)
        {
            if (clip != null) sounds.PlayOneShot(clip, clip == click ? 0.7f : 0.35f);
        }

        // --- Keys ---

        void Update()
        {
            if (settings != null && settings.IsOpen) return; // Enter would start the game behind the page
            var keys = Keyboard.current;
            if (!window.activeSelf || keys == null || wipe.IsBusy) return;
            // Enter would press the button that was clicked last, too.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null) EventSystem.current.SetSelectedGameObject(null);
            int down = Pressed(keys.downArrowKey, keys.sKey) - Pressed(keys.upArrowKey, keys.wKey), right = Pressed(keys.rightArrowKey, keys.dKey) - Pressed(keys.leftArrowKey, keys.aKey);
            if (page != Page.Main && keys.escapeKey.wasPressedThisFrame) { Open(Page.Main); return; }
            if (page == Page.Look)
            {
                looks.Move(down, right);
                return;
            }
            if (page == Page.Main && down != 0) ChooseMain((mainRow + down + mainRows.Length) % mainRows.Length);
            if (page == Page.Rooms && down != 0) ChooseRoom((roomRow + down + roomRows.Length) % roomRows.Length);
            if (page == Page.Rooms && right != 0 && levelBox.activeSelf)
            {
                ChooseLevel((level + right + levelButtons.Length) % levelButtons.Length);
                Sound(hover);
            }
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Go();

            static int Pressed(UnityEngine.InputSystem.Controls.KeyControl a, UnityEngine.InputSystem.Controls.KeyControl b) => a.wasPressedThisFrame || b.wasPressedThisFrame ? 1 : 0;
        }
    }
}
