using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.Backrooms
{
    /// <summary>The few things you see while you play: fuses, battery, breath and the time.</summary>
    public class BackroomsHud : MonoBehaviour
    {
        [SerializeField] PlayerBody player;
        [SerializeField] GameObject box;
        [SerializeField] RectTransform battery, breath;
        [SerializeField] Text fuses, clock;
        [SerializeField] Image danger;

        int shownClock = -1;
        float fear;

        /// <summary>You play with your own body from the mall, so its health bar stays and the breath is not needed.</summary>
        public PlayerBody Player
        {
            set
            {
                player = value;
                if (!value.IsFromMall) return;
                // The battery goes above the picture of your weapon, and the fuses above your bag.
                var corner = (RectTransform)battery.parent.parent;
                breath.parent.gameObject.SetActive(false);
                foreach (var text in corner.GetComponentsInChildren<Text>(true)) if (text.name == "Breath Name") text.enabled = false;
                corner.anchoredPosition = new(-30, 232);
                fuses.rectTransform.anchoredPosition = new(-36, 128);
            }
        }

        public Font Font => fuses.font;

        public bool IsVisible { set => box.SetActive(value); }

        public void ShowFuses(int found, int needed) => fuses.text = needed < 0 ? "" : needed == 0 ? "RUN" : found == needed ? "EXIT IS OPEN" : $"FUSES {found}/{needed}";

        /// <summary>Seconds, or below 0 to show nothing.</summary>
        public void ShowClock(float seconds)
        {
            int now = Mathf.CeilToInt(seconds);
            if (now == shownClock) return;
            shownClock = now;
            clock.text = now < 0 ? "" : $"{now / 60:00}:{now % 60:00}";
            clock.color = now is >= 0 and < 20 ? new Color(1, 0.3f, 0.3f) : Color.white;
        }

        /// <summary>0 = you are alone, 1 = it is right behind you.</summary>
        public float Fear { set => fear = value; }

        void Update()
        {
            battery.localScale = new Vector3(player.Battery, 1, 1);
            breath.localScale = new Vector3(player.Breath, 1, 1);
            float beat = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.Lerp(2, 5, fear)));
            danger.color = new Color(0.55f, 0, 0.02f, fear * beat * 0.75f);
            danger.enabled = fear > 0.01f;
        }
    }
}
