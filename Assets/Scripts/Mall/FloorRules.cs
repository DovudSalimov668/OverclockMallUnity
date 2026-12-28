using System;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>What is special about a floor: weak gravity, slippery ice, jump pads. It also tells you its name when you arrive.</summary>
    public class FloorRules : MonoBehaviour
    {
        [Serializable]
        public struct Rule
        {
            public string title, idea;
            public Color color;
            [Tooltip("1 is normal")] public float gravity, grip;
        }

        [SerializeField] FloorMood mood;
        [SerializeField] PlayerMovement player;
        [SerializeField, Tooltip("From the lowest floor up")] Rule[] rules = { };
        [SerializeField] int lowestFloor = -2;
        [SerializeField, Tooltip("The middle of every jump pad, on the floor")] Vector3[] pads = { };
        [SerializeField] float padRadius = 1.3f, padSpeed = 10.5f, showSeconds = 3.5f;
        [SerializeField] CanvasGroup banner;
        [SerializeField] Text title, idea;
        [SerializeField] Image line;
        [SerializeField] AudioSource jelly;

        CharacterController body;
        float shownAt = -100;

        public Rule[] Rules { get => rules; set => rules = value; }
        public Vector3[] Pads { get => pads; set => pads = value; }

        void Start()
        {
            body = player.GetComponent<CharacterController>();
            banner.alpha = 0;
            mood.Changed += Arrive;
            Arrive(mood.Floor);
        }

        // The mall falls asleep while you are in another world: no half faded title may stay.
        void OnDisable()
        {
            if (banner != null) banner.alpha = 0; // it is already gone when the game ends
        }

        void OnDestroy() => mood.Changed -= Arrive;

        void Arrive(int floor)
        {
            int number = floor - lowestFloor;
            if (number < 0 || number >= rules.Length) return;
            var rule = rules[number];
            (player.GravityFactor, player.Grip) = (rule.gravity, rule.grip);
            (title.text, idea.text, title.color, line.color) = (rule.title, rule.idea, rule.color, rule.color);
            shownAt = Time.time;
        }

        void Update()
        {
            // In quickly, out slowly.
            float age = Time.time - shownAt;
            banner.alpha = Mathf.Clamp01(age * 3) * Mathf.Clamp01((showSeconds - age) * 1.2f);

            if (!body.isGrounded) return;
            Vector3 feet = player.transform.position;
            foreach (var pad in pads)
            {
                Vector3 way = feet - pad;
                if (Mathf.Abs(way.y) > 0.9f || way.x * way.x + way.z * way.z > padRadius * padRadius) continue;
                player.Bounce(padSpeed);
                if (jelly.clip != null) jelly.Play();
                return;
            }
        }
    }
}
