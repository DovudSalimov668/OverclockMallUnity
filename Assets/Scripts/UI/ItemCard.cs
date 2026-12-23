using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>One item in a list: its photo, its name, and a frame in the color of its rarity.</summary>
    public class ItemCard : MonoBehaviour
    {
        [SerializeField] RawImage picture;
        [SerializeField] Text title, note;
        [SerializeField, Tooltip("Things that get the color of the rarity")] Graphic[] colored;
        [SerializeField, Tooltip("Shown while it is chosen")] GameObject mark;

        /// <summary>"item" can be null: an empty place.</summary>
        public void Show(Item item, string name, string more, Color rarity, ItemIcons icons, bool isMarked)
        {
            picture.enabled = item != null;
            if (item != null) picture.texture = icons.Get(item);
            if (title != null && title.text != name) title.text = name;
            if (note != null && note.text != more) note.text = more;
            foreach (var part in colored)
            {
                rarity.a = part.color.a; // each part keeps its own strength
                part.color = rarity;
            }
            if (mark != null && mark.activeSelf != isMarked) mark.SetActive(isMarked);
        }
    }
}
