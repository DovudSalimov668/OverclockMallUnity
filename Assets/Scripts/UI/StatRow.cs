using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>One number of an item: its name, a bar, the value, and how much better or worse than yours.</summary>
    public class StatRow : MonoBehaviour
    {
        [SerializeField] Text label, value, difference;
        [SerializeField] RectTransform bar;

        static readonly Color better = new(1, 1, 1), worse = new(0.91f, 0, 0.11f);

        public void Show(StatInfo stat, double now, double best, double? other)
        {
            bool isCost = stat.better == "lower"; // of heat, for example, you want as little as possible
            label.text = stat.label;
            value.text = Number(now, stat) + stat.unit;
            // The square root, so that small numbers are more than a dot next to the best gun.
            bar.localScale = new Vector3(Mathf.Sqrt(Mathf.Clamp01((float)(System.Math.Abs(now) / best))), 1, 1);
            bar.GetComponent<Image>().color = now < 0 ? worse : isCost ? new Color(0.55f, 0.55f, 0.55f) : new Color(0.91f, 0, 0.11f);

            double change = other == null ? 0 : now - other.Value;
            bool same = Number(System.Math.Abs(change), stat) == Number(0, stat);
            difference.text = same ? "" : (change > 0 ? "+" : "-") + Number(System.Math.Abs(change), stat);
            difference.color = change > 0 != isCost ? better : worse;
        }

        static string Number(double value, StatInfo stat) => value.ToString(stat.decimals == 0 ? "0" : "0." + new string('#', stat.decimals), CultureInfo.InvariantCulture);
    }
}
