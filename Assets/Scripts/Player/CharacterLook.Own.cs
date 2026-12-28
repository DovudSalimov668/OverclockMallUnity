using UnityEngine;

namespace OverclockMall
{
    public enum BodySize { Height, Build, Head, Shoulders, Arms, Chest, Legs, Hands }

    // Your own mixed colors, and the sizes of your body.
    public static partial class CharacterLook
    {
        public const float SmallestSize = 0.8f, LargestSize = 1.25f;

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

        /// <summary>1 is normal.</summary>
        public static float SizeOf(BodySize what) => Mathf.Clamp(PlayerPrefs.GetFloat("body" + what, 1), SmallestSize, LargestSize);
        public static void Resize(BodySize what, float size) => PlayerPrefs.SetFloat("body" + what, Mathf.Clamp(size, SmallestSize, LargestSize));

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
