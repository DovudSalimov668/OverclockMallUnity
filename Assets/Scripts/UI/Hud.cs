using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The text on the screen. It only changes a text when something happened, not every frame.</summary>
    public class Hud : MonoBehaviour
    {
        [SerializeField] Text prompt;
        [SerializeField] Text message;
        [SerializeField] Text backpackLabel;

        const float MessageSeconds = 2.5f;
        float hideMessageAt;

        void Awake()
        {
            prompt.enabled = false;
            message.enabled = false;
        }

        public void ShowTarget(PartItem item)
        {
            prompt.enabled = item != null;
            if (item == null) return;
            prompt.text = $"<b>[E]</b>  Pick up {item.Item.Name}\n" +
                          $"<color={item.Rarity.color}>{item.Rarity.name}</color>  ·  {item.Item.WeightKg:0.##} kg";
        }

        public void ShowMessage(string text)
        {
            message.text = text;
            message.enabled = true;
            hideMessageAt = Time.time + MessageSeconds;
        }

        public void ShowBackpack(Backpack backpack) =>
            backpackLabel.text = $"Backpack: {backpack.Items.Count} {(backpack.Items.Count == 1 ? "item" : "items")}  ·  {backpack.WeightKg:0.##} / {Backpack.MaxKg:0} kg";

        void Update()
        {
            if (message.enabled && Time.time >= hideMessageAt) message.enabled = false;
        }
    }
}
