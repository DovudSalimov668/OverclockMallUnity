using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The strip with everything you wear. A click takes it off.</summary>
    public class GearRow : MonoBehaviour
    {
        [SerializeField] GameData data;
        [SerializeField] PlayerGear gear;
        [SerializeField, Tooltip("In the order of PlayerGear.Slots")] List<Button> buttons;
        [SerializeField] List<RawImage> pictures;
        [SerializeField, Tooltip("The symbol in an empty place")] List<Graphic> symbols;
        [SerializeField, Tooltip("The frame gets the color of the rarity")] List<Graphic> edges;
        [SerializeField] ItemIcons icons;

        void Awake()
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                string slot = PlayerGear.Slots[i];
                buttons[i].onClick.AddListener(() => gear.TakeOff(slot));
            }
        }

        // The strip is only switched on while the window is open.
        void OnEnable()
        {
            gear.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => gear.Changed -= Refresh;

        void Refresh()
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                string slot = PlayerGear.Slots[i];
                var item = gear.Worn(slot);
                buttons[i].interactable = item != null;
                symbols[i].enabled = item == null;
                pictures[i].enabled = item != null;
                if (item != null) pictures[i].texture = icons.Get(item);
                var rarity = item == null ? null : data.Catalog.Rarity(item.Tier);
                edges[i].color = rarity == null ? new Color(1, 1, 1, 0.15f) : PartCatalog.ParseColor(rarity.color);
                buttons[i].GetComponentInChildren<Text>().text = $"<size=16><color=#8a94a6>{slot.ToUpperInvariant()}</color></size>\n" +
                    (item == null ? "<color=#6b7686>empty</color>" : $"<color={rarity.color}>{item.Name}</color>");
            }
        }
    }
}
