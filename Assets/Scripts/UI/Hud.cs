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

        const float MessageSeconds = 2.5f, FadeSeconds = 0.3f, ComeSeconds = 0.22f;
        float hideMessageAt, shownAt, messageY;

        CanvasGroup messageGroup; // fades the strip together with the frame that some styles put on it

        void Awake()
        {
            messageGroup = messageBack.gameObject.AddComponent<CanvasGroup>();
            messageGroup.blocksRaycasts = false;
            promptBox.SetActive(false);
            message.enabled = false;
            messageGroup.alpha = 0;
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
            messageY = Cursor.lockState == CursorLockMode.Locked ? 236 : 938;
            // News after news only jumps, it doesn't fly in again.
            shownAt = message.enabled ? Time.unscaledTime - ComeSeconds * 0.6f : Time.unscaledTime;
            message.enabled = true;
            hideMessageAt = Time.time + MessageSeconds;
        }

        public void ShowBackpack(Backpack backpack)
        {
            float full = Mathf.Clamp01((float)(backpack.WeightKg / backpack.MaxKg));
            backpackLabel.text = $"{backpack.Items.Count} {(backpack.Items.Count == 1 ? "item" : "items")}   <color=#7fa9b5>{backpack.WeightKg:0.0} / {backpack.MaxKg:0} kg</color>";
            weightBar.localScale = new Vector3(full, 1, 1);
            weightBar.GetComponent<Image>().color = full > 0.85f ? Accent.Now : new Color(1, 1, 1);
        }

        void Update()
        {
            if (!message.enabled) return;
            // In from the left, with a stretch, and out to the right.
            float alpha = Mathf.Clamp01((hideMessageAt - Time.time) / FadeSeconds), come = Mathf.Clamp01((Time.unscaledTime - shownAt) / ComeSeconds), back = come - 1;
            float eased = 1 + 2.7f * back * back * back + 1.7f * back * back;
            var place = new Vector2((eased - 1) * 700 + (1 - alpha) * (1 - alpha) * 500, messageY);
            message.rectTransform.anchoredPosition = place;
            var strip = (RectTransform)messageBack.transform;
            strip.anchoredPosition = place + Vector2.down * 2;
            strip.localScale = message.rectTransform.localScale = new Vector3(1 + (1 - come) * 0.5f, Mathf.Lerp(0.35f, 1, come), 1);
            message.canvasRenderer.SetAlpha(alpha);
            messageGroup.alpha = alpha;
            if (alpha == 0) message.enabled = false;
        }
    }
}
