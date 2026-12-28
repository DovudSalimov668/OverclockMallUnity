using UnityEngine;

namespace OverclockMall
{
    // The names are saved, so new ones may be added but old ones keep their name. Arms and Legs are lengths.
    public enum BodySize
    {
        Height, Build, Head, Shoulders, Arms, Chest, Legs, Hands,
        Fat, Muscle, Neck, Belly, Waist, Hips, Bottom, UpperArms, Forearms, Thighs, Calves, Feet
    }

    // Your own mixed colors, and the sizes of your body.
    public static partial class CharacterLook
    {
        /// <summary>The usual share of fat.</summary>
        public const float UsualFat = 0.18f;

        /// <summary>How far a slider goes, and where it usually stands. 1 = as large as in the model; fat is a share of the body.</summary>
        public static (float least, float usual, float most) Limits(BodySize what) => what switch
        {
            BodySize.Fat => (0.05f, UsualFat, 0.6f),
            BodySize.Arms or BodySize.Legs => (0.7f, 1, 1.4f),
            BodySize.Height or BodySize.Build or BodySize.Head or BodySize.Hands or BodySize.Feet => (0.8f, 1, 1.25f),
            _ => (0.7f, 1, 1.5f)
        };

        public static bool HasOwnColor(LookPart part) => part is not (LookPart.Hair or LookPart.Beard or LookPart.HeadGear);
        public static bool IsCloth(LookPart part) => part is LookPart.Jacket or LookPart.Trousers or LookPart.Boots;

        static string OwnKey(LookPart part) => "lookOwn" + part;

        static Choice WithOwn(LookPart part, Choice choice)
        {
            string saved = PlayerPrefs.GetString(OwnKey(part), "");
            if (saved.Length == 0) return choice;
            return ColorUtility.TryParseHtmlString(saved, out var color)
                ? choice.With(color, PlayerPrefs.GetFloat(OwnKey(part) + "Shine", choice.shine), PlayerPrefs.GetFloat(OwnKey(part) + "Metal", choice.metal)) : choice;
        }

        /// <summary>Mixes your own color for a part. It stays until you click on a card again.</summary>
        public static void Mix(LookPart part, Color color, float shine, float metal)
        {
            PlayerPrefs.SetString(OwnKey(part), "#" + ColorUtility.ToHtmlStringRGB(color));
            PlayerPrefs.SetFloat(OwnKey(part) + "Shine", shine);
            PlayerPrefs.SetFloat(OwnKey(part) + "Metal", metal);
        }

        public static bool IsMixed(LookPart part) => PlayerPrefs.HasKey(OwnKey(part));

        static void ForgetMix(LookPart part)
        {
            PlayerPrefs.DeleteKey(OwnKey(part));
            PlayerPrefs.DeleteKey(OwnKey(part) + "Shine");
            PlayerPrefs.DeleteKey(OwnKey(part) + "Metal");
        }

        public static float SizeOf(BodySize what)
        {
            var (least, usual, most) = Limits(what);
            return Mathf.Clamp(PlayerPrefs.GetFloat("body" + what, usual), least, most);
        }

        public static void Resize(BodySize what, float size) => PlayerPrefs.SetFloat("body" + what, Mathf.Clamp(size, Limits(what).least, Limits(what).most));

        /// <summary>The shape of the body: a man or a woman.</summary>
        public static bool IsWoman
        {
            get => PlayerPrefs.GetInt("lookWoman", 0) == 1;
            set => PlayerPrefs.SetInt("lookWoman", value ? 1 : 0);
        }

        public static void NormalBody()
        {
            foreach (BodySize what in System.Enum.GetValues(typeof(BodySize))) PlayerPrefs.DeleteKey("body" + what);
        }
    }
}
