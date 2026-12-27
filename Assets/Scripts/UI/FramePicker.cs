using System;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>Makes the small dark buttons at the top of the menus.</summary>
    public static class FramePicker
    {
        /// <summary>A dark button. Answers with its text.</summary>
        public static Text MakeButton(Transform window, Vector2 anchor, Vector2 position, float width, Action clicked)
        {
            var back = new GameObject("Button", typeof(RectTransform)).AddComponent<Image>();
            back.transform.SetParent(window, false);
            var area = back.rectTransform;
            (area.anchorMin, area.anchorMax, area.anchoredPosition, area.sizeDelta) = (anchor, anchor, position, new(width, 46));
            back.color = new Color(0.15f, 0.16f, 0.2f);
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(area, false);
            text.rectTransform.sizeDelta = new(width - 10, 40);
            (text.font, text.fontSize, text.alignment, text.color, text.raycastTarget) = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), 19, TextAnchor.MiddleCenter, Color.white, false);
            back.gameObject.AddComponent<Button>().onClick.AddListener(() => clicked());
            return text;
        }
    }
}
