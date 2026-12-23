using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>A button that answers the mouse: larger and brighter under it, smaller while pressed.</summary>
    [RequireComponent(typeof(Selectable))]
    public class HoverGrow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField, Tooltip("Lights up under the mouse. Can be empty")] Graphic glow;
        [SerializeField] float larger = 1.06f, lean = 1.6f;

        Selectable button;
        Thick thick;
        bool isOver, isDown;
        float light;
        Quaternion rest;

        public float Larger { set => larger = value; }

        void Awake() => (button, thick, rest) = (GetComponent<Selectable>(), GetComponent<Thick>(), transform.localRotation);
        void OnEnable() => Calm();
        void OnDisable() => Calm();

        void Calm()
        {
            isOver = isDown = false;
            light = 0;
            transform.localScale = Vector3.one;
            Shine();
        }

        void Update()
        {
            bool on = isOver && button.interactable;
            float size = on ? isDown ? 0.97f : larger : 1, goal = on ? 1 : 0;
            if (thick != null) thick.Pressed = Mathf.MoveTowards(thick.Pressed, isDown && on ? 1 : 0, Time.unscaledDeltaTime * 14);
            if (light == goal && transform.localScale.x == size) return; // nothing to do for most buttons
            // It jumps up and leans to the left.
            float step = Time.unscaledDeltaTime * 12;
            light = Mathf.MoveTowards(light, goal, step);
            transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, size, step * 0.12f);
            Shine();
        }

        void Shine()
        {
            transform.localRotation = rest * Quaternion.Euler(0, 0, light * lean);
            if (glow == null) return;
            var color = glow.color;
            color.a = light * 0.2f;
            glow.color = color;
        }

        public void OnPointerEnter(PointerEventData _) => isOver = true;
        public void OnPointerExit(PointerEventData _) => isOver = isDown = false;
        public void OnPointerDown(PointerEventData _) => isDown = true;
        public void OnPointerUp(PointerEventData _) => isDown = false;
    }
}
