using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>A bar while you eat, and a list of what your food does for you and for how long.</summary>
    public class FoodHud : MonoBehaviour
    {
        const float RefreshSeconds = 0.25f;

        [SerializeField] PlayerFood food;
        [SerializeField] GameObject eatingBox;
        [SerializeField] RectTransform eatingBar;
        [SerializeField] Text eatingText, boostText;

        readonly StringBuilder text = new();
        float nextRefresh;

        void Start()
        {
            eatingBox.SetActive(false);
            boostText.text = "";
            food.Started += item => eatingText.text = item.Name;
        }

        void Update()
        {
            bool eating = food.Eating != null;
            if (eatingBox.activeSelf != eating) eatingBox.SetActive(eating);
            if (eating) eatingBar.localScale = new Vector3(food.Progress, 1, 1);

            // A new text costs memory, so not in every frame.
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            text.Clear();
            if (food.HasSecondChance) text.AppendLine("<color=#ffd700>Second chance</color>");
            foreach (var boost in food.Boosts)
                text.AppendLine($"<color=#8ce99a>{FusionTexts.Boost(boost.stat, boost.amount)}</color>  {Mathf.CeilToInt(boost.until - Time.time)} s");
            string now = text.ToString();
            if (boostText.text != now) boostText.text = now;
        }
    }
}
