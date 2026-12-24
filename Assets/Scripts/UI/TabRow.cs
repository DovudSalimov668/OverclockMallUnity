using System;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>A row of buttons of which one is chosen.</summary>
    public class TabRow : MonoBehaviour
    {
        [SerializeField] Button[] tabs;

        readonly Color normal = new(0.15f, 0.15f, 0.17f);
        static Color marked => Accent.Now;

        /// <summary>The number of the chosen tab. The first one is 0.</summary>
        public int Chosen { get; private set; }
        public event Action Changed;

        void Awake()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i; // a new variable, so that every button remembers its own number
                tabs[i].onClick.AddListener(() => Choose(index));
            }
            Choose(0);
        }

        void Choose(int index)
        {
            Chosen = index;
            for (int i = 0; i < tabs.Length; i++) tabs[i].image.color = i == index ? marked : normal;
            Changed?.Invoke();
        }

        /// <summary>False while you may not switch.</summary>
        public void SetInteractable(bool value)
        {
            foreach (var tab in tabs) tab.interactable = value;
        }
    }
}
