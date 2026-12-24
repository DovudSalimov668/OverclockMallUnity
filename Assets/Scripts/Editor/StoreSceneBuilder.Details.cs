using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // The right side of the backpack and of the workbench: one item, seen from close by.
    public static partial class StoreSceneBuilder
    {
        // "position" is the middle of the upper edge.
        static ItemDetails BuildDetails(Transform window, GameData data, Vector2 position, Vector2 size, float stageHeight, float studioDepth)
        {
            var area = new GameObject("Details", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(window, false);
            (area.pivot, area.anchoredPosition, area.sizeDelta) = (new(0.5f, 1), position, size);

            var stage = Fill(area, "Stage", UiPictures.Round, Faded("#1c1c1c", 1)).rectTransform;
            (stage.anchorMin, stage.anchorMax, stage.pivot) = (new(0, 1), Vector2.one, new(0.5f, 1));
            (stage.anchoredPosition, stage.sizeDelta) = (Vector2.zero, new(0, stageHeight));
            var glow = Picture(stage, "Glow", UiPictures.Halo, new Color(1, 1, 1, 0.3f), Vector2.zero, new(size.x * 0.95f, stageHeight));
            glow.type = Image.Type.Simple;
            foreach (var (width, light) in new[] { (0.95f, 0.10f), (0.72f, 0.16f) }) // rings on the floor below the item
                Picture(stage, "Ring", UiPictures.Ring, Faded(Blue, light), new(0, -stageHeight * 0.36f), new(stageHeight * 2 * width, stageHeight * 0.42f * width));
            Fill(stage, "Dots", UiPictures.Halftone, Faded(Red, 0.35f), 6);
            Label(stage, "Drag", "drag to turn", 14, Quiet, new(1, 0), new(-12, 6), new(120, 20)).alignment = TextAnchor.LowerRight;
            var screen = new GameObject("Preview").AddComponent<RawImage>();
            screen.transform.SetParent(stage, false);
            screen.rectTransform.sizeDelta = new Vector2(stageHeight - 10, (stageHeight - 10) / 2) * 2;
            var preview = screen.gameObject.AddComponent<ItemPreview>();
            Set(preview, "data", data);
            preview.Depth = studioDepth;

            var title = Label(area, "Name", "", 19, Quiet, new(0.5f, 1), new(0, -stageHeight - 6), new(size.x, 66), true);
            title.resizeTextForBestFit = false;
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.lineSpacing = 0.85f;

            var rows = new List<Object>();
            for (int i = 0; i < 7; i++) rows.Add(BuildStatRow(area, new(0, -stageHeight - 78 - i * 26), size.x));
            var info = Label(area, "Info", "", 21, Bright, new(0.5f, 1), Vector2.zero, new(size.x - 16, 100));
            info.alignment = TextAnchor.UpperCenter;
            ShrinkToFit(info);

            var details = area.gameObject.AddComponent<ItemDetails>();
            Set(details, "data", data);
            Set(details, "preview", preview);
            Set(details, "glow", glow);
            Set(details, "stage", stage.gameObject);
            Set(details, "title", title);
            Set(details, "info", info);
            Set(details, "rows", rows.ToArray());
            return details;
        }

        static StatRow BuildStatRow(Transform parent, Vector2 position, float width)
        {
            var row = new GameObject("Stat", typeof(RectTransform)).AddComponent<StatRow>();
            var area = row.GetComponent<RectTransform>();
            area.SetParent(parent, false);
            (area.anchorMin, area.anchorMax, area.pivot) = (new(0.5f, 1), new(0.5f, 1), new(0.5f, 1));
            (area.anchoredPosition, area.sizeDelta) = (position, new(width, 26));
            Text Column(string name, string color, float x, float columnWidth, TextAnchor side, bool bold)
            {
                var text = Label(area, name, "", 19, color, Vector2.one / 2, new(x, 0), new(columnWidth, 28), bold);
                text.alignment = side;
                return text;
            }
            float left = -width / 2;
            if (width < 500)
            {
                // Too narrow for a comparison with what you wear.
                Set(row, "label", Column("Label", "#9fc4cc", left + 82, 164, TextAnchor.MiddleLeft, false));
                Set(row, "bar", Meter(area, "Bar", Blue, new(left + 172, 0), width - 262, 10));
                Set(row, "value", Column("Value", "#ffffff", left + width - 40, 80, TextAnchor.MiddleRight, true));
                Set(row, "difference", Column("Difference", Green, 0, 0, TextAnchor.MiddleLeft, true));
                return row;
            }
            Set(row, "label", Column("Label", "#9fc4cc", left + 95, 180, TextAnchor.MiddleLeft, false));
            Set(row, "bar", Meter(area, "Bar", Blue, new(left + 195, 0), width - 410, 9));
            Set(row, "value", Column("Value", "#ffffff", left + width - 155, 100, TextAnchor.MiddleRight, true));
            Set(row, "difference", Column("Difference", Green, left + width - 48, 90, TextAnchor.MiddleLeft, true));
            return row;
        }
    }
}
