using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// One large row of the start menu. Quiet: white letters on a black strip. Chosen: it jumps out to
    /// the right on a colored slab with a white edge, and its symbol appears.
    /// </summary>
    public class MenuEntry : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        const float Far = 58, Speed = 11;

        [SerializeField] Image paper, slab;
        [SerializeField] Text label;
        [SerializeField, Tooltip("Appears while chosen")] CanvasGroup mark;
        [SerializeField, Tooltip("Moves when chosen. The row itself stays, or it would run away from the mouse")] RectTransform inside;

        bool isChosen;
        float amount;

        public event Action Hovered, Clicked;

        public bool IsChosen
        {
            get => isChosen;
            set => isChosen = value;
        }

        void OnEnable() => Show(amount = isChosen ? 1 : 0);

        void Update()
        {
            float goal = isChosen ? 1 : 0;
            if (amount == goal) return;
            amount = Mathf.MoveTowards(Mathf.Lerp(amount, goal, 1 - Mathf.Exp(-Speed * Time.unscaledDeltaTime)), goal, Time.unscaledDeltaTime * 0.4f);
            Show(amount);
        }

        void Show(float t)
        {
            float over = Mathf.Sin(t * Mathf.PI) * 0.35f; // it swings a little too far
            inside.anchoredPosition = new Vector2((t + over * 0.4f) * Far, 0);
            inside.localScale = Vector3.one * (1 + t * 0.14f + over * 0.06f);
            inside.localRotation = Quaternion.Euler(0, 0, t * 2.2f);
            slab.rectTransform.localScale = new Vector3(t, 0.6f + t * 0.4f, 1);
            slab.enabled = t > 0.01f;
            paper.color = new Color(0.04f, 0.04f, 0.05f, 0.86f * (1 - t));
            mark.alpha = t;
        }

        public void OnPointerEnter(PointerEventData _) => Hovered?.Invoke();
        public void OnPointerClick(PointerEventData _) => Clicked?.Invoke();
    }
}
