using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>A square with the picture of one item, or empty. It grows under the mouse and pops when it gets something new.</summary>
    public class ItemSlot : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        const float Stiff = 420, Damp = 24, HoverSize = 1.07f, PictureHover = 1.16f;

        [SerializeField] RawImage picture;
        [SerializeField, Tooltip("Shown while the mouse is on it, or while it is chosen")] GameObject mark;
        [SerializeField, Tooltip("These two can stay empty")] Text label;
        [SerializeField] Graphic stripe;

        readonly DoubleTap twice = new();
        float size = 1, speed, wait;
        bool isPointed, isMoving;

        public Item Item { get; private set; }
        public event Action<ItemSlot, bool> Clicked; // true = right mouse button
        public event Action<ItemSlot> Entered, Left;

        public void Show(Item item, ItemIcons icons)
        {
            bool isNew = item != null && item != Item;
            Item = item;
            picture.enabled = item != null;
            if (item != null) picture.texture = icons.Get(item);
            if (isNew) Pop(0);
        }

        /// <summary>The same with a name below and the color of the rarity.</summary>
        public void Show(Item item, ItemIcons icons, string name, Color rarity, float delay)
        {
            Item = item;
            picture.enabled = label.enabled = stripe.enabled = item != null;
            if (item == null) return;
            picture.texture = icons.Get(item);
            label.text = name;
            stripe.color = rarity;
            Pop(delay);
        }

        /// <summary>It gets small and jumps back to its size.</summary>
        public void Pop(float delay)
        {
            (size, speed, wait, isMoving) = (0.55f, 0, delay, true);
            Apply();
        }

        public void SetMark(bool on) => mark.SetActive(on);

        // A finger that touches a slot may only want to push the list. So there it counts when it lets go.
        public void OnPointerDown(PointerEventData click)
        {
            if (!TouchControls.IsOn) Take(click);
        }

        public void OnPointerClick(PointerEventData click)
        {
            if (!TouchControls.IsOn) return;
            if (Item != null && twice.IsSecond(Item)) click.button = PointerEventData.InputButton.Right; // two taps do what the right mouse button does
            Take(click);
        }

        void Take(PointerEventData click)
        {
            if (click.button == PointerEventData.InputButton.Middle) return;
            (speed, isMoving) = (-3.5f, true);
            Clicked?.Invoke(this, click.button == PointerEventData.InputButton.Right);
        }

        public void OnPointerEnter(PointerEventData _)
        {
            isPointed = isMoving = true;
            Entered?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData _)
        {
            (isPointed, isMoving) = (false, true);
            Left?.Invoke(this);
        }

        void Update()
        {
            if (!isMoving) return; // a window can have hundreds of these
            float time = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            if ((wait -= time) > 0) return;
            float goal = isPointed ? HoverSize : 1;
            speed += ((goal - size) * Stiff - speed * Damp) * time;
            size += speed * time;
            if (Mathf.Abs(goal - size) < 0.002f && Mathf.Abs(speed) < 0.02f) (size, speed, isMoving) = (goal, 0, false);
            Apply();
        }

        void Apply()
        {
            transform.localScale = Vector3.one * size;
            float t = Mathf.InverseLerp(1, HoverSize, size);
            picture.transform.localScale = Vector3.one * Mathf.Lerp(1, PictureHover, t);
            picture.transform.localRotation = Quaternion.Euler(0, 0, t * -6);
        }

        void OnDisable()
        {
            (isPointed, isMoving, size, speed) = (false, false, 1, 0);
            Apply();
        }
    }
}
