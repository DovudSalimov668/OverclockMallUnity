using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>Everything about one item: it turns in front of you, with its numbers as bars and its story.</summary>
    public class ItemDetails : MonoBehaviour
    {
        const float RowHeight = 26, Gap = 8;

        [SerializeField] GameData data;
        [SerializeField] ItemPreview preview;
        [SerializeField, Tooltip("The light behind the item, in the color of its rarity")] Graphic glow;
        [SerializeField] GameObject stage;
        [SerializeField] Text title, info;
        [SerializeField, Tooltip("One for each number of an item. The first one is the highest")] StatRow[] rows;

        readonly Dictionary<string, double> best = new(); // the highest value any item has

        /// <summary>"worn" is what you use now, to compare with. It can be null.</summary>
        public void Show(Item item, FusedItem worn = null, string extra = null, string first = null)
        {
            var rarity = data.Catalog.Rarity(item.Tier);
            var color = PartCatalog.ParseColor(rarity.color);
            stage.SetActive(true);
            preview.Show(item);
            color.a = glow.color.a;
            glow.color = color;
            title.gameObject.SetActive(true);
            title.text = FusionTexts.Title(item, rarity);

            int used = 0;
            if (item is FusedItem fused)
                foreach (var (id, value) in fused.Stats)
                {
                    if (used == rows.Length) break;
                    double? other = worn != null && worn != item && worn.Stats.TryGetValue(id, out double old) ? old : null;
                    rows[used++].Show(data.FusionData.Stat(id), value, Best(id), other);
                }
            else if (item is PartInstance part)
                rows[used++].Show(new StatInfo { label = "Quality" }, part.Quality, 100, null);
            ShowRows(used);

            float top = title.rectTransform.anchoredPosition.y - title.rectTransform.sizeDelta.y - used * RowHeight - Gap;
            Write((first == null ? "" : first + "\n\n") + FusionTexts.Story(item) + (extra == null ? "" : "\n\n" + extra), top);
        }

        /// <summary>Only a text, for example when nothing is chosen.</summary>
        public void Show(string text)
        {
            stage.SetActive(false);
            title.gameObject.SetActive(false);
            preview.Show(null);
            ShowRows(0);
            Write(text, 0);
        }

        void ShowRows(int used)
        {
            for (int i = 0; i < rows.Length; i++) rows[i].gameObject.SetActive(i < used);
        }

        // The text gets all the room below "top".
        void Write(string text, float top)
        {
            info.text = text;
            info.rectTransform.anchoredPosition = new Vector2(0, top);
            info.rectTransform.sizeDelta = new Vector2(info.rectTransform.sizeDelta.x, ((RectTransform)transform).rect.height + top);
        }

        double Best(string stat)
        {
            if (best.TryGetValue(stat, out double value)) return value;
            return best[stat] = data.FusionData.Tables.bases.Where(b => b.stats.ContainsKey(stat)).Select(b => System.Math.Abs(b.stats[stat][1])).DefaultIfEmpty(1).Max();
        }
    }
}
