using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall.Snow
{
    /// <summary>Speed, time and points on the mountain, the name of every trick, and the three windows: start, pause and result.</summary>
    public class SnowHud : MonoBehaviour
    {
        static readonly string[] Medals = { "NO MEDAL YET", "BRONZE MEDAL", "SILVER MEDAL", "GOLD MEDAL" };
        static readonly Color[] MedalColors = { new(0.6f, 0.6f, 0.65f), new(0.85f, 0.5f, 0.25f), new(0.85f, 0.9f, 1), new(1, 0.78f, 0.2f) };

        [SerializeField] SnowGame game;
        [SerializeField] SnowLook look;
        [SerializeField] GameObject ride, start, pause, result;
        [SerializeField] Text speed, time, points, coins, trick, trickPoints, resultTitle, resultText;
        [SerializeField] Image progress, medal;
        [SerializeField] CanvasGroup trickGroup;
        [SerializeField] Button go, resume, again, againFromPause, leave, leaveFromPause;

        float trickAt = -100, shownPoints;
        int lastSpeed = -1, lastTime = -1, lastPoints = -1, lastCoins = -1;

        void Awake()
        {
            go.onClick.AddListener(game.Go);
            resume.onClick.AddListener(() => SetPaused(false));
            again.onClick.AddListener(game.Restart);
            againFromPause.onClick.AddListener(() => { SetPaused(false); game.Restart(); });
            leave.onClick.AddListener(Leave);
            leaveFromPause.onClick.AddListener(Leave);
            game.Changed += ShowStage;
            game.Scored += ShowTrick;
            pause.SetActive(false);
        }

        void Leave()
        {
            Time.timeScale = 1;
            if (!SnowGate.TryReturn()) game.Restart();
        }

        void SetPaused(bool isPaused)
        {
            Time.timeScale = isPaused ? 0 : 1;
            pause.SetActive(isPaused);
            FreeMouse(isPaused || game.Now != SnowGame.Stage.Riding);
        }

        static void FreeMouse(bool isFree) => (Cursor.visible, Cursor.lockState) = (isFree, isFree ? CursorLockMode.None : CursorLockMode.Locked);

        void ShowStage()
        {
            start.SetActive(game.Now == SnowGame.Stage.Ready);
            ride.SetActive(game.Now == SnowGame.Stage.Riding);
            result.SetActive(game.Now == SnowGame.Stage.Finished);
            FreeMouse(game.Now != SnowGame.Stage.Riding);
            (shownPoints, trickAt) = (game.Score, -100);
            if (game.Now != SnowGame.Stage.Finished) return;
            resultTitle.text = Medals[game.Medal];
            medal.color = MedalColors[game.Medal];
            resultText.text = $"{game.Score:N0} points{(game.IsRecord ? "   <color=#ffd23a>NEW RECORD</color>" : $"   (best {game.BestScore:N0})")}\n"
                + $"Time {Clock(game.Seconds)}   (best {Clock(game.BestSeconds)})\nCoins {game.Coins} of {game.CoinCount}   ·   Gates {game.GatesPassed} of {game.GateCount}";
        }

        static string Clock(float seconds) => $"{(int)seconds / 60}:{seconds % 60:00.0}";

        void ShowTrick(string name, int won)
        {
            (trick.text, trickPoints.text, trickAt) = (name, won > 0 ? $"+{won:N0}" : "", Time.time);
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && game.Now == SnowGame.Stage.Riding) SetPaused(!pause.activeSelf);
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && !pause.activeSelf && game.Now != SnowGame.Stage.Ready) game.Restart();
            if (game.Now != SnowGame.Stage.Riding) return;
            // New texts only when a number has changed: making texts costs time.
            shownPoints = Mathf.MoveTowards(shownPoints, game.Score, Mathf.Max(200, game.Score - shownPoints) * 4 * Time.deltaTime);
            Show(speed, ref lastSpeed, Mathf.RoundToInt(game.Kmh), n => n.ToString());
            Show(time, ref lastTime, (int)(game.Seconds * 10), n => Clock(n / 10f));
            Show(points, ref lastPoints, Mathf.RoundToInt(shownPoints), n => n.ToString("N0"));
            Show(coins, ref lastCoins, game.Coins, n => $"{n} / {game.CoinCount}");
            progress.fillAmount = game.Progress;
            float age = Time.time - trickAt;
            trickGroup.alpha = Mathf.Clamp01(2.2f - age);
            trickGroup.transform.localScale = Vector3.one * (1 + Mathf.Pow(Mathf.Clamp01(1 - age * 5), 2) * 0.7f);
        }

        static void Show(Text text, ref int last, int now, System.Func<int, string> write)
        {
            if (now == last) return;
            last = now;
            text.text = write(now);
        }
    }
}
