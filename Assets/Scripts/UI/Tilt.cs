using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    /// <summary>
    /// Turns a window towards the mouse, or lets a part of the HUD lag behind when you look around.
    /// Its children lie at different depths (their z), so they slide over each other like layers of paper.
    /// </summary>
    public class Tilt : MonoBehaviour
    {
        [SerializeField, Tooltip("Degrees at the edge of the screen")] float strength = 7;
        [SerializeField, Tooltip("Empty: it follows the mouse. Otherwise it swings when this turns")] Transform head;
        [SerializeField, Tooltip("How it always leans")] Vector3 rest;

        Vector2 now;
        float roll;
        Quaternion before;

        public Vector3 Rest { set => rest = value; }
        public float Strength { set => strength = value; }

        /// <summary>An extra turn, for windows that fly in.</summary>
        public float Roll { set { roll = value; Show(); } }

        void OnEnable()
        {
            now = Vector2.zero;
            if (head != null) before = head.rotation;
            Show();
        }

        void LateUpdate()
        {
            Vector2 goal;
            if (head == null)
            {
                if (Mouse.current == null) return;
                Vector2 mouse = Mouse.current.position.ReadValue();
                goal = new(Mathf.Clamp(mouse.x / Screen.width * 2 - 1, -1, 1), Mathf.Clamp(mouse.y / Screen.height * 2 - 1, -1, 1));
            }
            else
            {
                var turn = (Quaternion.Inverse(before) * head.rotation).eulerAngles;
                before = head.rotation;
                float time = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
                goal = new(Mathf.Clamp(-Mathf.DeltaAngle(0, turn.y) / time / 200, -1, 1), Mathf.Clamp(Mathf.DeltaAngle(0, turn.x) / time / 200, -1, 1));
            }
            var next = Vector2.Lerp(now, goal, 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime));
            if ((next - now).sqrMagnitude < 1e-7f) return; // at rest: the canvas isn't drawn anew
            now = next;
            Show();
        }

        void Show()
        {
            float wild = UiSkin.Now.isWild ? 1 : 0.2f; // most styles have straight windows
            transform.localRotation = Quaternion.Euler(rest * (wild < 1 ? 0 : 1)) * Quaternion.Euler(now.y * strength * 0.7f * wild, -now.x * strength * wild, roll);
        }
    }
}
