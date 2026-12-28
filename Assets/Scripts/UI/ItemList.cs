using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>Cards of items, in a list that scrolls. The backpack and the workbench both use it.</summary>
    public class ItemList : MonoBehaviour
    {
        [SerializeField] GameData data;
        [SerializeField, Tooltip("Copied once for every item in the list")] Button rowTemplate;

        [SerializeField] ItemIcons icons;
        [SerializeField, Tooltip("Shown when there is nothing in the list")] GameObject emptySign;

        readonly List<ItemCard> rows = new();
        IReadOnlyList<Item> items = Array.Empty<Item>();

        public event Action<Item> Clicked;
        /// <summary>The number of the row under the mouse. The item in it can change, when you drop one for example.</summary>
        public event Action<int> Hovered;

        void Awake() => rowTemplate.gameObject.SetActive(false);

        /// <summary>Shows these items. Cards are made once and used again, which is cheaper than new ones every time.</summary>
        public void Show(IReadOnlyList<Item> newItems, Predicate<Item> isMarked)
        {
            items = newItems;
            while (rows.Count < items.Count) rows.Add(MakeRow(rows.Count));
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].gameObject.SetActive(i < items.Count);
                if (i >= items.Count) continue;
                var item = items[i];
                rows[i].Show(item, Colored(item), Note(item), PartCatalog.ParseColor(data.Catalog.Rarity(item.Tier).color), icons, isMarked(item));
            }
            if (emptySign != null) emptySign.SetActive(items.Count == 0);
        }

        static string Note(Item item)
        {
            var kind = ItemKind.Of(item);
            return $"<b><color={kind.Color}>{kind.Name}</color></b>  {(item is PartInstance part ? $"Q{part.Quality}" : $"{item.WeightKg:0.#} kg")}";
        }

        ItemCard MakeRow(int index)
        {
            var row = Instantiate(rowTemplate, rowTemplate.transform.parent);
            row.onClick.AddListener(() => Clicked?.Invoke(items[index]));
            row.gameObject.AddComponent<HoverArea>().Entered += () => Hovered?.Invoke(index);
            return row.GetComponent<ItemCard>();
        }

        /// <summary>The name in the color of its rarity.</summary>
        public string Colored(Item item) => $"<color={data.Catalog.Rarity(item.Tier).color}>{item.Name}</color>";
    }
}
