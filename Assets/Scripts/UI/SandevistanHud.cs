using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The round clock beside your health: how much slow time is left, or how long the implant still cools.</summary>
    public class SandevistanHud : MonoBehaviour
    {
        static readonly Color Ready = new(0.1f, 1, 0.85f), Running = new(1, 0.25f, 0.75f), Cooling = new(0.45f, 0.45f, 0.5f);

        [SerializeField] Sandevistan implant;
        [SerializeField] Image ring, symbol;
        [SerializeField] RectTransform box;
        [SerializeField, Tooltip("Lines from the edge of the screen while time is slow")] Image rush;

        float pop;
        bool wasReady = true;

        void Start() => implant.Switched += _ => pop = 1;

        void Update()
        {
            ring.fillAmount = implant.Charge;
            Color color = implant.IsOn ? Running : implant.IsReady ? Ready : Cooling;
            ring.color = color;
            symbol.color = Color.Lerp(Color.white, color, implant.IsReady ? 0 : 0.6f);
            if (implant.IsReady && !wasReady) pop = 0.7f; // look, it's ready again
            wasReady = implant.IsReady;
            float time = Time.unscaledDeltaTime;
            pop = Mathf.MoveTowards(pop, 0, time * 3);
            float beat = implant.IsOn ? Mathf.Sin(Time.unscaledTime * 14) * 0.03f : 0;
            box.localScale = Vector3.one * (1 + pop * pop * 0.45f + beat);
            box.localRotation = Quaternion.Euler(0, 0, -5 + pop * pop * 22);
            var c = rush.color;
            c.a = Mathf.MoveTowards(c.a, implant.IsOn ? 0.34f : 0, time * 2);
            rush.color = c;
            rush.enabled = c.a > 0;
            rush.rectTransform.localScale = Vector3.one * (1.06f + Mathf.Sin(Time.unscaledTime * 9) * 0.03f);
        }
    }
}
