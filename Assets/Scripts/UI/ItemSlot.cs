using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>A square with the picture of one item, or empty.</summary>
    public class ItemSlot : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] RawImage picture;
        [SerializeField, Tooltip("Shown while the mouse is on it, or while it is chosen")] GameObject mark;

        public Item Item { get; private set; }
        public event Action<ItemSlot, bool> Clicked; // true = right mouse button
        public event Action<ItemSlot> Entered, Left;

        public void Show(Item item, ItemIcons icons)
        {
            Item = item;
            picture.enabled = item != null;
            if (item != null) picture.texture = icons.Get(item);
        }

        public void SetMark(bool on) => mark.SetActive(on);

        public void OnPointerDown(PointerEventData click)
        {
            if (click.button != PointerEventData.InputButton.Middle) Clicked?.Invoke(this, click.button == PointerEventData.InputButton.Right);
        }

        public void OnPointerEnter(PointerEventData _) => Entered?.Invoke(this);
        public void OnPointerExit(PointerEventData _) => Left?.Invoke(this);
    }
}
