using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The name and the health of the boss at the top of the screen, while it is after you.</summary>
    public class BossBar : MonoBehaviour
    {
        const float StaySeconds = 6;

        [SerializeField] RobotSpawner robots;
        [SerializeField] GameObject box;
        [SerializeField] RectTransform bar;
        [SerializeField] Text title;

        Boss boss;
        float width, until, flashUntil, nextLook;

        void Awake()
        {
            width = bar.sizeDelta.x;
            box.SetActive(false);
        }

        void OnEnable() => robots.BossPhase += NewPhase;
        void OnDisable() => robots.BossPhase -= NewPhase;

        void NewPhase(Boss worse) => flashUntil = Time.time + 2.5f;

        void Update()
        {
            if (Time.time >= nextLook && (boss == null || !boss.IsAngry && Time.time >= until)) (nextLook, boss) = (Time.time + 0.5f, robots.Robots.OfType<Boss>().OrderByDescending(b => b.IsAngry).FirstOrDefault());
            if (boss != null && boss.IsAngry && boss.isActiveAndEnabled) until = Time.time + StaySeconds;
            bool show = boss != null && Time.time < until;
            if (box.activeSelf != show) box.SetActive(show);
            if (!show) return;

            bar.sizeDelta = new Vector2(width * boss.HealthShare, bar.sizeDelta.y);
            string text = $"{boss.Kind.name}   ·   {boss.PhaseNumber}/{boss.PhaseCount}  {boss.Phase.name}";
            if (title.text != text) title.text = text;
            // A new part of the fight begins: the name flashes.
            title.color = Time.time < flashUntil && Mathf.Repeat(Time.time, 0.3f) < 0.15f ? new Color(1, 0.35f, 0.35f) : Color.white;
        }
    }
}
