using UnityEngine;

namespace OverclockMall
{
    /// <summary>A window doesn't just appear: it flies in from the left, turns, goes a little too far and swings back.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class PopIn : MonoBehaviour
    {
        const float Seconds = 0.26f, Way = 420, Turn = 9;

        CanvasGroup group;
        RectTransform area;
        Tilt tilt;
        Vector2 home;
        float progress, growth = 1;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            area = (RectTransform)transform;
            home = area.anchoredPosition;
            tilt = GetComponent<Tilt>();
        }

        void OnEnable()
        {
            progress = 0;
            // The backpack already fills the whole height with the row below it.
            growth = GetComponentInChildren<GearRow>(true) != null ? 1 : FingerFit.Growth(area, area.rect.size);
            Show();
        }

        void OnDisable()
        {
            progress = 1;
            Show();
        }

        void Update()
        {
            if (progress >= 1) return;
            // Unscaled, because the time stands still behind the pause menu.
            progress = Mathf.Min(1, progress + Time.unscaledDeltaTime / Seconds);
            Show();
        }

        void Show()
        {
            // 0 at the start, over 1 shortly before the end, then exactly 1.
            float back = progress - 1, eased = 1 + 2.6f * back * back * back + 1.6f * back * back;
            group.alpha = Mathf.Clamp01(progress * 3);
            area.anchoredPosition = home + Vector2.left * ((1 - eased) * Way);
            float turn = (1 - eased) * Turn;
            if (tilt != null) tilt.Roll = turn;
            else area.localRotation = Quaternion.Euler(0, 0, turn);
            area.localScale = Vector3.one * (growth * Mathf.LerpUnclamped(0.8f, 1, eased));
        }
    }
}
