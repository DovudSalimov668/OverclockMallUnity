using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OverclockMall
{
    public enum SkinShape { Slab, Block, Wood, Ornate, CutCorner, Terminal, Plate, Hologram, Thin, Comic, Soft, Flat }

    /// <summary>
    /// How all menus look. Each style is in the spirit of a kind of game. Shapes and colors are our own.
    /// </summary>
    [NoAutoStaticsCleanup] // the list never changes
    public class UiSkin
    {
        const string Key = "uiSkin";

        public string name, like, font;
        public SkinShape shape;
        public Color accent, paper, ink, frame;
        public float fontScale = 1;
        /// <summary>Paint splashes and dots behind the windows, and slanted letters.</summary>
        public bool isWild;
        /// <summary>Buttons that stick out.</summary>
        public bool isThick;

        static UiSkin Make(string name, string like, SkinShape shape, string font, float fontScale, string accent, string paper, string ink, string frame, bool isThick = false, bool isWild = false) => new()
        {
            name = name, like = like, shape = shape, font = font, fontScale = fontScale, isThick = isThick, isWild = isWild,
            accent = PartCatalog.ParseColor(accent), paper = PartCatalog.ParseColor(paper), ink = PartCatalog.ParseColor(ink), frame = PartCatalog.ParseColor(frame)
        };

        public static readonly UiSkin[] All =
        {
            Make("OVERCLOCK", "the first look of this game", SkinShape.Slab, null, 1, "#e8001c", "#0a0a0a", "#ffffff", "#e8001c", true, true),
            Make("BLOCKS", "like Minecraft", SkinShape.Block, "PixelifySans", 0.95f, "#5b9c3a", "#3b3b3b", "#ffffff", "#9a9a9a"),
            Make("HOLLOW", "like Hollow Knight", SkinShape.Ornate, "Cinzel", 0.8f, "#5d7fa8", "#070b14", "#e8f1ff", "#c3d6ee"),
            Make("NEON CITY", "like Cyberpunk 2077", SkinShape.CutCorner, "Orbitron", 0.78f, "#a8182a", "#0c0d12", "#7df3ff", "#fcee0a"),
            Make("WASTELAND", "like Fallout", SkinShape.Terminal, "VT323", 1.12f, "#157a3a", "#04140a", "#5cff8f", "#2fd66b"),
            Make("HELL", "like DOOM", SkinShape.Plate, "RussoOne", 0.86f, "#a81400", "#1c1310", "#ffd9b0", "#ff5a1f", true),
            Make("SPACESHIP", "like Dead Space", SkinShape.Hologram, "Orbitron", 0.78f, "#0e86a8", "#03161f", "#bdf6ff", "#3fe0ff"),
            Make("EMBER", "like Dark Souls", SkinShape.Thin, "Cinzel", 0.8f, "#7a5a1e", "#0d0b08", "#e9dcc0", "#b8954e"),
            Make("COMIC", "like Borderlands", SkinShape.Comic, "Bangers", 1.02f, "#f08a00", "#1d2a3a", "#fff6d8", "#000000", true, true),
            Make("FARM", "like Stardew Valley", SkinShape.Wood, "PixelifySans", 0.95f, "#c8641e", "#5a3216", "#ffeec2", "#e0a35a"),
            Make("TEST LAB", "like Portal", SkinShape.Soft, null, 1, "#1a86d8", "#2b3440", "#f4f8fc", "#ff9a2e"),
            Make("ARCADE", "like old arcade games", SkinShape.Block, "PressStart2P", 0.48f, "#d61f9c", "#120a2e", "#fff45c", "#35e0ff"),
            Make("SQUAD", "like Counter-Strike", SkinShape.Flat, null, 1, "#6f8a3c", "#1b1f1c", "#e6eadf", "#6b7566")
        };

        public static int Chosen
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, All.Length - 1);
            set => PlayerPrefs.SetInt(Key, value);
        }

        public static UiSkin Now => All[Chosen];

        /// <summary>Every style has its own color. For the first one you choose it under CUSTOMIZE.</summary>
        public static Color AccentNow => Chosen == 0 ? CharacterLook.Now(LookPart.Menu).color : Now.accent;

        /// <summary>Null: the usual letters.</summary>
        public Font LoadFont() => font == null ? null : Resources.Load<Font>("UiFonts/" + font);
    }
}
