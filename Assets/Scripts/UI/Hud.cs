using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The text on the screen. It only changes a text when something happened, not every frame.</summary>
    public class Hud : MonoBehaviour
    {
        [Header("The thing you look at")]
        [SerializeField] Text prompt;
        [SerializeField] GameObject promptBox;
        [SerializeField] RawImage promptPicture;
        [SerializeField, Tooltip("Gets the color of the rarity")] Graphic promptEdge;
        [SerializeField] ItemIcons icons;

        [Header("News")]
        [SerializeField] Text message;
        [SerializeField, Tooltip("The dark strip behind the news")] CanvasRenderer messageBack;

        [Header("The backpack in the corner")]
        [SerializeField] Text backpackLabel;
        [SerializeField] RectTransform weightBar;

        const float MessageSeconds = 2.5f, FadeSeconds = 0.35f;
        float hideMessageAt;

        void Awake()
        {
            promptBox.SetActive(false);
            message.enabled = false;
            messageBack.SetAlpha(0);
        }

        public void ShowTarget(PartItem item)
        {
            promptBox.SetActive(item != null);
            if (item == null) return;
            prompt.text = $"<size=28>{item.Item.Name}</size>\n" +
                          $"<color={item.Rarity.color}>{item.Rarity.name}</color>  ·  {item.Item.WeightKg:0.##} kg";
            promptPicture.texture = icons.Get(item.Item);
            promptEdge.color = PartCatalog.ParseColor(item.Rarity.color);
        }

        public void ShowMessage(string text)
        {
            message.text = text;
            // While a window is open the news is in its title bar, so it covers no button.
            float y = Cursor.lockState == CursorLockMode.Locked ? 170 : 938;
            message.rectTransform.anchoredPosition = new Vector2(0, y);
            messageBack.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, y - 2);
            message.enabled = true;
            hideMessageAt = Time.time + MessageSeconds;
        }

        public void ShowBackpack(Backpack backpack)
        {
            float full = Mathf.Clamp01((float)(backpack.WeightKg / backpack.MaxKg));
            backpackLabel.text = $"{backpack.Items.Count} {(backpack.Items.Count == 1 ? "item" : "items")}   <color=#7fa9b5>{backpack.WeightKg:0.0} / {backpack.MaxKg:0} kg</color>";
            weightBar.localScale = new Vector3(full, 1, 1);
            weightBar.GetComponent<Image>().color = full > 0.85f ? new Color(0.91f, 0, 0.11f) : new Color(1, 1, 1);
        }

        void Update()
        {
            if (!message.enabled) return;
            // Slowly away in the last moment.
            float alpha = Mathf.Clamp01((hideMessageAt - Time.time) / FadeSeconds);
            message.canvasRenderer.SetAlpha(alpha);
            messageBack.SetAlpha(alpha);
            if (alpha == 0) message.enabled = false;
        }
    }
}
