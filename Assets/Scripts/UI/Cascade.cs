using UnityEngine;

namespace OverclockMall
{
    /// <summary>When a window opens, these parts fly in from the side, one after the other, and overshoot a little.</summary>
    public class Cascade : MonoBehaviour
    {
        const float Seconds = 0.34f, Gap = 0.035f;

        [SerializeField] RectTransform[] parts = { };
        [SerializeField, Tooltip("Where they come from, seen from their place")] Vector2 way = new(-260, 0);
        [SerializeField, Tooltip("Seconds until the first one starts")] float wait = 0.05f;

        Vector2[] homes;
        CanvasGroup[] groups;
        float age;

        public Vector2 Way { set => way = value; }

        void Awake()
        {
            homes = System.Array.ConvertAll(parts, p => p.anchoredPosition);
            groups = System.Array.ConvertAll(parts, p => p.TryGetComponent<CanvasGroup>(out var group) ? group : p.gameObject.AddComponent<CanvasGroup>());
        }

        void OnEnable()
        {
            age = -wait;
            Place();
        }

        void OnDisable()
        {
            age = 100;
            Place();
        }

        void Update()
        {
            if (age > Seconds + Gap * parts.Length) return;
            age += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Place();
        }

        void Place()
        {
            for (int i = 0; i < parts.Length; i++)
            {
                float t = Mathf.Clamp01((age - i * Gap) / Seconds), back = t - 1;
                float eased = 1 + 2.4f * back * back * back + 1.4f * back * back;
                parts[i].anchoredPosition = homes[i] + way * (1 - eased);
                groups[i].alpha = Mathf.Clamp01(t * 2.5f);
            }
        }
    }
}
