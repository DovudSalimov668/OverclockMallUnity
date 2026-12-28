using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// Makes the windows usable with fingers. Around every small button is an invisible area that counts too.
    /// It reaches as far as a finger needs, but never past the middle to the next button.
    /// </summary>
    public class FingerFit : MonoBehaviour
    {
        const float Finger = 0.1f; // of the height of the screen. On the Honor 9 Lite that is 6.4 mm
        const float Seconds = 0.4f, Largest = 1.35f;

        class Target
        {
            public Rect area;
            public Component part;
        }

        readonly List<Target> targets = new();
        readonly List<Graphic> graphics = new();
        readonly Vector3[] corners = new Vector3[4];
        float next;

        /// <summary>How much bigger a window may be on this screen, so that the button BACK stays free.</summary>
        public static float Growth(RectTransform window, Vector2 size)
        {
            if (!TouchControls.IsOn) return 1;
            var screen = ((RectTransform)window.GetComponentInParent<Canvas>().rootCanvas.transform).rect.size;
            return Mathf.Clamp(Mathf.Min(screen.y * 0.97f / (size.y + 40), (screen.x - 290) / (size.x + 40)), 1, Largest);
        }

        /// <summary>The line at the bottom of a window explains the mouse and the keys. On a phone it says something else.</summary>
        public static void Tell(GameObject window, string words)
        {
            if (!TouchControls.IsOn) return;
            foreach (var text in window.GetComponentsInChildren<Text>(true)) if (text.name == "Help" && text.text != "") text.text = words;
        }

        void Start()
        {
            // A finger is never quite still. Without this, many taps would count as pushing the list.
            if (EventSystem.current != null) EventSystem.current.pixelDragThreshold = Mathf.Max(10, Screen.height / 40);
        }

        void Update()
        {
            if (Time.unscaledTime < next || Cursor.lockState == CursorLockMode.Locked && !Application.isMobilePlatform) return;
            next = Time.unscaledTime + Seconds;
            targets.Clear();
            foreach (var canvas in FindObjectsByType<Canvas>())
                if (canvas.isRootCanvas && canvas.renderMode != RenderMode.WorldSpace) Collect(canvas);
            foreach (var target in targets) Widen(target);
        }

        void Collect(Canvas canvas)
        {
            foreach (var part in canvas.GetComponentsInChildren<Component>())
            {
                if (part is not (IPointerClickHandler or IPointerDownHandler) || part.transform is not RectTransform place) continue;
                if (targets.Count > 0 && targets[^1].part.transform == part.transform) continue; // two scripts on one button
                place.GetWorldCorners(corners);
                Vector2 low = Vector2.Min(Vector2.Min(corners[0], corners[1]), Vector2.Min(corners[2], corners[3]));
                Vector2 high = Vector2.Max(Vector2.Max(corners[0], corners[1]), Vector2.Max(corners[2], corners[3]));
                targets.Add(new() { part = part, area = Rect.MinMaxRect(low.x, low.y, high.x, high.y) });
            }
        }

        void Widen(Target target)
        {
            float finger = Screen.height * Finger;
            var area = target.area;
            float sideways = Mathf.Max(0, finger - area.width) / 2, upright = Mathf.Max(0, finger - area.height) / 2;
            float left = sideways, right = sideways, down = upright, up = upright;
            foreach (var other in targets)
            {
                if (other == target) continue;
                var o = other.area;
                bool isBeside = o.yMin < area.yMax && o.yMax > area.yMin, isAbove = o.xMin < area.xMax && o.xMax > area.xMin;
                if (isBeside && o.center.x < area.center.x) left = Mathf.Min(left, Mathf.Max(0, (area.xMin - o.xMax) / 2));
                if (isBeside && o.center.x > area.center.x) right = Mathf.Min(right, Mathf.Max(0, (o.xMin - area.xMax) / 2));
                if (isAbove && o.center.y < area.center.y) down = Mathf.Min(down, Mathf.Max(0, (area.yMin - o.yMax) / 2));
                if (isAbove && o.center.y > area.center.y) up = Mathf.Min(up, Mathf.Max(0, (o.yMin - area.yMax) / 2));
            }
            if (left + right + down + up < 1) return;
            float scale = Mathf.Max(0.01f, target.part.transform.lossyScale.x);
            var more = new Vector4(-left, -down, -right, -up) / scale; // less padding than none makes the area bigger
            target.part.GetComponentsInChildren(graphics);
            foreach (var graphic in graphics) if (graphic.raycastTarget) graphic.raycastPadding = more;
        }
    }
}
