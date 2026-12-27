using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The window that opens with Esc. The game stands still while it is open.</summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] PlayerMovement movement;
        [SerializeField] GameSettings settings;
        [SerializeField] ThirdPerson view;

        [Header("Parts of the window")]
        [SerializeField] GameObject window;
        [SerializeField] Slider volume, sensitivity, viewAngle;
        [SerializeField] Text volumeText, sensitivityText, viewAngleText;
        [SerializeField] Button continueButton, quitButton, menuButton;
        [SerializeField, Tooltip("These three are only in the mall")] Button robotsButton, creativeButton, viewButton;

        Text menuText;
        string menuName;

        void Awake()
        {
            window.SetActive(false);
            if (GetComponentInParent<AccentPaint>() is { } paint) SkinPicker.AddTo(continueButton.transform.parent, Vector2.one, new(-210, -62), paint);
            SettingsPage.AddTo(continueButton.transform.parent, Vector2.one, new(-507, -62)).Closed += ShowSliders;
            if (view != null) // only in the mall: in the Backrooms you could look through the walls
            {
                var photo = PhotoMode.AddTo(movement, view);
                FramePicker.MakeButton(continueButton.transform.parent, Vector2.one, new(-745, -62), 210, () =>
                {
                    SetOpen(false);
                    photo.Open();
                }).text = "PHOTO MODE [P]";
            }
            continueButton.onClick.AddListener(() => SetOpen(false));
            quitButton.onClick.AddListener(Quit);
            menuButton.onClick.AddListener(ToMenu);
            foreach (var line in window.GetComponentsInChildren<Text>(true)) if (line.text.StartsWith("OVERCLOCK MALL")) line.enabled = false; // it ran under the keys
            menuText = menuButton.GetComponentInChildren<Text>();
            menuName = menuText.text;
            if (robotsButton == null) return;
            robotsButton.onClick.AddListener(() =>
            {
                settings.RobotsOn = !settings.RobotsOn;
                ShowNumbers();
            });
            creativeButton.onClick.AddListener(() =>
            {
                settings.CreativeOn = !settings.CreativeOn;
                ShowNumbers();
            });
            viewButton.onClick.AddListener(() =>
            {
                view.View = (CameraView)(((int)view.View + 1) % 10);
                ShowNumbers();
            });
        }

        void Start()
        {
            // First show the saved values, and only then listen for changes.
            ShowSliders();
            volume.onValueChanged.AddListener(value => { settings.Volume = value; ShowNumbers(); });
            sensitivity.onValueChanged.AddListener(value => { settings.Sensitivity = value; ShowNumbers(); });
            viewAngle.onValueChanged.AddListener(value => { settings.ViewAngle = value; ShowNumbers(); });
        }

        void ShowSliders()
        {
            volume.SetValueWithoutNotify(settings.Volume);
            sensitivity.SetValueWithoutNotify(settings.Sensitivity);
            viewAngle.SetValueWithoutNotify(settings.ViewAngle);
            ShowNumbers();
        }

        // Update runs before every LateUpdate, and the other windows close in LateUpdate. So when
        // Esc closes one of them, this menu still sees it open and stays away.
        void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true || SettingsPage.IsListening) return;
            if (window.activeSelf) SetOpen(false);
            else if (!movement.MouseIsFree) SetOpen(true);
        }

        void SetOpen(bool open)
        {
            if (open) menuText.text = BackroomsGate.IsVisit ? "TO THE MALL" : menuName;
            if (open) ShowNumbers(); // the view can also be changed with a key
            window.SetActive(open);
            movement.MouseIsFree = open;
            Time.timeScale = open ? 0 : 1; // 0 stops everything that uses Time.deltaTime or Time.time
            AudioListener.pause = open;
            if (!open) PlayerPrefs.Save(); // write the settings to disk now, in case the game crashes later
        }

        void ShowNumbers()
        {
            volumeText.text = $"{settings.Volume * 100:0} %";
            sensitivityText.text = $"{settings.Sensitivity:0.0} x";
            viewAngleText.text = $"{settings.ViewAngle:0}°";
            if (robotsButton == null) return;
            ShowSwitch(robotsButton, settings.RobotsOn);
            ShowSwitch(creativeButton, settings.CreativeOn);
            ShowSwitch(viewButton, view.IsBehind);
            viewButton.GetComponentInChildren<Text>().text = view.View.ToString().ToUpper();
        }

        static void ShowSwitch(Button button, bool on)
        {
            button.GetComponentInChildren<Text>().text = on ? "ON" : "OFF";
            button.image.color = on ? Accent.Now : new Color(0.18f, 0.18f, 0.18f);
        }

        static void ToMenu()
        {
            Time.timeScale = 1;
            if (BackroomsGate.TryReturn()) return;
            PlayerPrefs.Save();
            Backrooms.GameChoice.Mode = Backrooms.GameMode.Menu;
            UnityEngine.SceneManagement.SceneManager.LoadScene(Backrooms.GameChoice.StartScene);
        }

        public static void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false; // Application.Quit does nothing in the Editor
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            // These two belong to the whole program, not to this scene.
            Time.timeScale = 1;
            AudioListener.pause = false;
        }
    }
}
