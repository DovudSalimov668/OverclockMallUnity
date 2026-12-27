using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// Shows how much health a robot loses: a number jumps out of it, rises and fades. Fast hits on
    /// the same robot are added up in one number, or a flamethrower would fill the whole screen.
    /// </summary>
    public class DamageNumbers : MonoBehaviour
    {
        const float LifeSeconds = 0.9f, AddSeconds = 0.35f, FarAway = 45, BigHit = 60;

        [SerializeField] RobotSpawner robots;
        [SerializeField, Tooltip("Used again and again")] Text[] texts;

        class Number
        {
            public Text Text;
            public Component Who;
            public Vector3 Place;
            public float Amount, Age = LifeSeconds, Side;
            public bool IsLast;
        }

        readonly List<Number> numbers = new();
        Camera view;

        void Awake()
        {
            foreach (var text in texts)
            {
                text.enabled = false;
                numbers.Add(new Number { Text = text });
            }
        }

        void OnEnable() => robots.Hurt += Add;
        void OnDisable() => robots.Hurt -= Add;

        void Add(Robot robot, float amount) => Add(robot, (float)robot.Kind.height, amount);

        /// <summary>For everything that is no robot, too. It needs a Health.</summary>
        public void Add(Component who, float height, float amount)
        {
            if (view == null) view = Camera.main;
            if (!PlayOptions.HasNumbers || amount <= 0 || (who.transform.position - view.transform.position).sqrMagnitude > FarAway * FarAway) return;
            Number oldest = null, number = null;
            foreach (var n in numbers)
            {
                if (n.Who == who && n.Age < AddSeconds) number = n;
                if (oldest == null || n.Age > oldest.Age) oldest = n;
            }
            if (number == null)
            {
                number = oldest;
                (number.Who, number.Amount, number.IsLast, number.Side) = (who, 0, false, Random.Range(-1f, 1f));
            }
            number.Amount += amount;
            number.IsLast |= who.GetComponent<Health>().IsDead;
            number.Age = 0;
            number.Place = who.transform.position + Vector3.up * (height * 0.9f);
            number.Text.text = Mathf.Max(1, Mathf.RoundToInt(number.Amount)).ToString();
            number.Text.color = number.IsLast ? new Color(1, 0.36f, 0.33f) : number.Amount >= BigHit ? new Color(1, 0.82f, 0.22f) : Color.white;
        }

        // After the camera has moved.
        void LateUpdate()
        {
            foreach (var n in numbers)
            {
                if (n.Age >= LifeSeconds)
                {
                    if (n.Text.enabled) n.Text.enabled = false;
                    continue;
                }
                n.Age += Time.deltaTime;
                float t = n.Age / LifeSeconds;
                Vector3 place = view.WorldToScreenPoint(n.Place + Vector3.up * (t * 0.7f));
                n.Text.enabled = place.z > 0 && t < 1;
                if (!n.Text.enabled) continue;
                float screen = Screen.height / 1080f;
                n.Text.transform.position = new Vector3(place.x + n.Side * (20 + 40 * t) * screen, place.y, 0);
                // Large for a moment, then its normal size.
                float size = (n.IsLast || n.Amount >= BigHit ? 1.35f : 1) * (1 + 0.8f * Mathf.Clamp01(1 - n.Age / 0.12f));
                n.Text.transform.localScale = Vector3.one * size;
                n.Text.canvasRenderer.SetAlpha(Mathf.Clamp01((1 - t) * 2.5f));
            }
        }
    }
}
