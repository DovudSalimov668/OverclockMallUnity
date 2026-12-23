using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OverclockMall
{
    /// <summary>Tells you when the mouse moves onto something. A Button only knows about clicks.</summary>
    public class HoverArea : MonoBehaviour, IPointerEnterHandler
    {
        public event Action Entered;

        // Unity's Event System calls this by itself.
        public void OnPointerEnter(PointerEventData eventData) => Entered?.Invoke();
    }
}
