using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    // The page for phones: high rows and big arrows, in a list that you push up and down with a finger
    public partial class SettingsPage
    {
        const float ListTop = 425, ListHeight = 850, Gap = 4;
        static readonly float[] places = new float[8]; // where the list of every tab was, because a click on a tab builds the page again

        RectTransform AddList(int count)
        {
            var view = SkinPicker.Box(page.transform, "List", Vector2.one / 2, new(0, ListTop - ListHeight / 2), new(Width, ListHeight), Color.clear).rectTransform;
            view.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view, false);
            (content.anchorMin, content.anchorMax, content.pivot) = (new(0.5f, 1), new(0.5f, 1), new(0.5f, 1));
            content.sizeDelta = new Vector2(Width, count * (FingerRow + Gap));
            int number = tab;
            content.anchoredPosition = new Vector2(0, Mathf.Min(places[number], Mathf.Max(0, content.sizeDelta.y - ListHeight)));
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            (scroll.content, scroll.viewport, scroll.horizontal, scroll.movementType) = (content, view, false, ScrollRect.MovementType.Clamped);
            scroll.onValueChanged.AddListener(_ => places[number] = content.anchoredPosition.y);
            return content;
        }

        void AddFingerRow(Transform list, SettingChoice line, int number)
        {
            var back = Color.Lerp(Paper, UiSkin.Now.ink, number % 2 == 0 ? 0.1f : 0.03f);
            var row = SkinPicker.Box(list, line.name, new(0.5f, 1), new(0, -FingerRow / 2 - number * (FingerRow + Gap)), new(Width, FingerRow), back).transform;
            Words(row, line.name, 30, new(-530, 0), new(460, 90), TextAnchor.MiddleLeft);
            Vector2 arrow = new(150, FingerRow - 12);
            Button(row, "<", new(-215, 0), arrow, () => Step(line, -1));
            rows.Add((line, Words(row, "", 32, new(0, 0), new(270, 90), TextAnchor.MiddleCenter)));
            Button(row, ">", new(215, 0), arrow, () => Step(line, 1));
            Words(row, line.hint, 24, new(540, 0), new(450, 90), TextAnchor.MiddleLeft);
        }
    }
}
