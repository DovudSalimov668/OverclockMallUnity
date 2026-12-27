using System;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// The page where you change your looks: groups on the left, cards on the right. Every click shows
    /// on the character at once, and is saved at once.
    /// </summary>
    public class LookPanel : MonoBehaviour
    {
        [Serializable]
        public class Card
        {
            public Button button;
            public Text name;
            [Tooltip("Up to three colors")] public Image[] colors;
            public GameObject frame;
            [Tooltip("For hair and headgear")] public RawImage photo;
        }

        [SerializeField, Tooltip("The first one is for whole outfits, the others are in the order of LookPart")] Button[] groups;
        [SerializeField] Card[] cards;
        [SerializeField] Text heading;
        [SerializeField] Button shuffle, reset;
        [SerializeField] AccentPaint paint;
        [SerializeField] AudioSource sounds;
        [SerializeField] AudioClip pick;
        [SerializeField, Tooltip("What the headings say, in the order of the groups")] string[] titles;

        readonly Color normal = new(0.12f, 0.12f, 0.14f);
        [SerializeField] CyborgBody model;
        [SerializeField] Material itemMaterial;
        LookPhotos photos;
        int group; // 0 = outfits
        TunePanel tune;
        ModelPicker ownModel;

        void OnDestroy() => photos?.Dispose();

        /// <summary>Called after every change. The part is null when several changed.</summary>
        public event Action<LookPart?> Changed;
        /// <summary>Another group was opened.</summary>
        public event Action<LookPart?> Opened;

        public Card[] Cards { get => cards; set => cards = value; }
        public string[] Titles { set => titles = value; }

        LookPart? Part => group == 0 ? null : (LookPart)(group - 1);
        int Count => group == 0 ? CharacterLook.Outfits.Length : CharacterLook.Of(Part.Value).Length;

        void Awake()
        {
            for (int i = 0; i < groups.Length; i++)
            {
                int number = i;
                groups[i].onClick.AddListener(() => Choose(number));
            }
            for (int i = 0; i < cards.Length; i++)
            {
                int number = i;
                cards[i].button.onClick.AddListener(() => Pick(number));
            }
            shuffle.onClick.AddListener(() => { CharacterLook.Shuffle(); Finish(null); });
            reset.onClick.AddListener(() => { CharacterLook.Wear(0); CharacterLook.NormalBody(); Finish(null); });
            tune = TunePanel.AddTo(transform, heading.font, () =>
            {
                if (Part == LookPart.Menu) paint.Paint();
                Changed?.Invoke(Part);
                foreach (var card in cards) card.frame.SetActive(group == 0 && card.frame.activeSelf); // it is none of the cards any more
            });
            ownModel = ModelPicker.AddTo(tune.transform, heading.font, model, () => Changed?.Invoke(null));
        }

        public void Open() => Choose(group);

        void Choose(int number)
        {
            group = number;
            for (int i = 0; i < groups.Length; i++) groups[i].image.color = i == group ? Accent.Now : normal;
            heading.text = titles[group];
            Opened?.Invoke(Part);
            Show();
        }

        void Show()
        {
            tune.Show(Part);
            ownModel.gameObject.SetActive(group == 0); // there the colors leave room for it
            int now = group == 0 ? CharacterLook.Outfit() : CharacterLook.IsMixed(Part.Value) ? -1 : CharacterLook.Chosen(Part.Value);
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                card.button.gameObject.SetActive(i < Count);
                if (i >= Count) continue;
                card.frame.SetActive(i == now);
                bool isShape = Part is LookPart.Hair or LookPart.Beard or LookPart.HeadGear;
                card.photo.texture = isShape ? (photos ??= new LookPhotos(model, itemMaterial)).Take(Part.Value, i) : null;
                card.photo.enabled = card.photo.texture != null;
                if (group == 0)
                {
                    var (name, parts) = CharacterLook.Outfits[i];
                    card.name.text = name;
                    Color Of(LookPart part) => CharacterLook.Of(part)[parts[(int)part]].color;
                    Paint(card, Of(LookPart.Jacket), Of(LookPart.Metal), Of(LookPart.Glow));
                }
                else
                {
                    var choice = CharacterLook.Of(Part.Value)[i];
                    card.name.text = choice.name;
                    // Shapes have a photo instead of a color.
                    if (card.photo.enabled) Paint(card, new Color(0.5f, 0.53f, 0.58f));
                    else if (isShape) Paint(card);
                    else Paint(card, Part == LookPart.Skin ? Skin(i) : choice.color);
                }
            }
        }

        // The colors in the list only tint the pictures of the skin. This is about what you see.
        static Color Skin(int number)
        {
            var picture = number is >= 3 and <= 5 ? new Color(0.55f, 0.36f, 0.26f) : new Color(0.93f, 0.72f, 0.6f);
            return picture * CharacterLook.Of(LookPart.Skin)[number].color;
        }

        static void Paint(Card card, params Color[] colors)
        {
            for (int i = 0; i < card.colors.Length; i++)
            {
                card.colors[i].gameObject.SetActive(i < colors.Length);
                if (i < colors.Length) card.colors[i].color = colors[i];
            }
        }

        void Pick(int number)
        {
            if (group == 0) CharacterLook.Wear(number);
            else CharacterLook.Choose(Part.Value, number);
            Finish(Part);
        }

        void Finish(LookPart? part)
        {
            PlayerPrefs.Save();
            if (pick != null) sounds.PlayOneShot(pick, 0.5f);
            if (part == LookPart.Menu)
            {
                paint.Paint();
                groups[group].image.color = Accent.Now;
            }
            Changed?.Invoke(part);
            Show();
        }

        /// <summary>The arrow keys: up and down for the groups, left and right for the cards.</summary>
        public void Move(int down, int right)
        {
            if (down != 0) Choose((group + down + groups.Length) % groups.Length);
            if (right == 0) return;
            int now = group == 0 ? CharacterLook.Outfit() : CharacterLook.Chosen(Part.Value);
            Pick((Mathf.Max(now, right > 0 ? -1 : 0) + right + Count) % Count);
        }
    }
}
