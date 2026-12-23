using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>Shows how many pictures per second the game draws. F3 switches it on and off.</summary>
    [RequireComponent(typeof(Text))]
    public class FpsCounter : MonoBehaviour
    {
        const float Every = 0.5f;
        static readonly Color Good = new(0.36f, 0.95f, 0.55f), Okay = new(1, 0.82f, 0.3f), Bad = new(1, 0.36f, 0.36f);

        Text text;
        int frames;
        float start, slowest;

        void Awake()
        {
            text = GetComponent<Text>();
            text.enabled = PlayerPrefs.GetInt("showFps", 1) == 1;
            start = Time.unscaledTime;
        }

        // "unscaled" time also runs while the pause menu is open.
        void Update()
        {
            if (Keyboard.current?.f3Key.wasPressedThisFrame == true)
            {
                text.enabled = !text.enabled;
                PlayerPrefs.SetInt("showFps", text.enabled ? 1 : 0);
            }
            frames++;
            slowest = Mathf.Max(slowest, Time.unscaledDeltaTime);
            float seconds = Time.unscaledTime - start;
            if (seconds < Every) return;
            float fps = frames / seconds;
            text.text = $"{fps:0} FPS   {1000 / fps:0.0} ms   slowest {slowest * 1000:0} ms";
            text.color = fps >= 55 ? Good : fps >= 30 ? Okay : Bad;
            (frames, slowest, start) = (0, 0, Time.unscaledTime);
        }
    }
}
