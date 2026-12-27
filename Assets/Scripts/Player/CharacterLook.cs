using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>Everything you can change about your character. "Menu" is the color of all menus.</summary>
    public enum LookPart { Hair, HairColor, Beard, Skin, HeadGear, Jacket, Trousers, Boots, Metal, Glow, Menu }

    /// <summary>What a piece of clothing is made of. The numbers are places in CyborgBody's list of cloths.</summary>
    public enum Cloth { Fabric, Rubber, Carbon, Tech, Gold, Carpet }

    /// <summary>
    /// The choices for your character, and which ones you made. They are saved on this computer, so the
    /// menu, the mall and every new game show the same person.
    /// </summary>
    [NoAutoStaticsCleanup] // the lists never change
    public static partial class CharacterLook
    {
        public readonly struct Choice
        {
            public readonly string name;
            public readonly Color color;
            public readonly Cloth cloth;
            public readonly float shine, metal;

            public Choice(string name, string color, Cloth cloth = Cloth.Fabric, float shine = 0.15f, float metal = 0) =>
                (this.name, this.color, this.cloth, this.shine, this.metal) = (name, PartCatalog.ParseColor(color), cloth, shine, metal);

            Choice(Choice like, Color color, float shine, float metal) =>
                (name, this.color, cloth, this.shine, this.metal) = (like.name, color, like.cloth, shine, metal);

            public Choice With(Color newColor, float newShine, float newMetal) => new(this, newColor, newShine, newMetal);
        }

        public static readonly LookPart[] Parts = (LookPart[])Enum.GetValues(typeof(LookPart));

        static readonly Choice[] hair = { new("SHORT", "#ffffff"), new("BUZZ CUT", "#ffffff"), new("LONG", "#ffffff"), new("BUNS", "#ffffff"), new("BALD", "#ffffff") };
        static readonly Choice[] beard = { new("CLEAN", "#ffffff"), new("BEARD", "#ffffff") };
        static readonly Choice[] headGear = { new("NOTHING", "#ffffff"), new("NEON VISOR", "#ffffff"), new("HEADPHONES", "#ffffff"), new("HORNS", "#ffffff"), new("HALO", "#ffffff"), new("CROWN", "#ffffff"), new("CAP", "#ffffff"), new("NINJA MASK", "#ffffff") };
        static readonly Choice[] hairColor =
        {
            new("BROWN", "#4a372c"), new("BLACK", "#17151a"), new("BLOND", "#c9a263"), new("GINGER", "#a3481d"), new("SILVER", "#c3c8d0"),
            new("RED", "#c4122b"), new("PINK", "#ff5fae"), new("BLUE", "#2a63ff"), new("GREEN", "#24c065"), new("VIOLET", "#8b3dff"), new("WHITE", "#f4f4f6"), new("TEAL", "#12b8a6")
        };
        // From "WARM" on, the second skin picture is used. It is darker.
        static readonly Choice[] skin = { new("LIGHT", "#ffffff"), new("ROSY", "#ffe3da"), new("TAN", "#e6c19c"), new("WARM", "#ffffff"), new("BROWN", "#cfa58c"), new("DEEP", "#94705f"), new("ALIEN", "#7ddc8a"), new("ANDROID", "#a9c6e6"), new("LAVA", "#ff8a70"), new("VAMPIRE", "#cfc8d8"), new("VOID", "#6a5a8c"), new("GOLDEN", "#ffd98a") };
        static readonly Choice[] jacket =
        {
            new("STREET", "#4a2f2a"), new("NIGHT", "#23252d"), new("LEATHER", "#2b2523", Cloth.Rubber, 0.55f), new("CARBON", "#8f97a3", Cloth.Carbon, 0.6f, 0.3f), new("RED ALERT", "#a5101f"),
            new("HAZARD", "#d9a013"), new("ARCTIC", "#d5dfea"), new("JUNGLE", "#3f5a35"), new("NEON PINK", "#d62d86", Cloth.Rubber, 0.6f), new("CIRCUIT", "#4d7f9d", Cloth.Tech, 0.5f, 0.4f), new("GOLD", "#ffd36b", Cloth.Gold, 0.45f, 0.85f), new("PERSIAN", "#b5523c", Cloth.Carpet, 0.05f)
        };
        static readonly Choice[] trousers =
        {
            new("JEANS", "#3d4a5c"), new("BLACK", "#1c1d22"), new("SAND", "#a48c68"), new("ARMY", "#4c5637"), new("WHITE", "#d8dce2"),
            new("LEATHER", "#2a2422", Cloth.Rubber, 0.5f), new("CARBON", "#7f8894", Cloth.Carbon, 0.55f, 0.3f), new("WINE", "#571925"), new("CIRCUIT", "#4d7f9d", Cloth.Tech, 0.5f, 0.4f), new("GOLD", "#ffd36b", Cloth.Gold, 0.45f, 0.85f), new("NEON PINK", "#d62d86", Cloth.Rubber, 0.6f), new("PERSIAN", "#b5523c", Cloth.Carpet, 0.05f)
        };
        static readonly Choice[] boots =
        {
            new("BLACK", "#1b1a1c", Cloth.Rubber, 0.4f), new("BROWN", "#5a3a24", Cloth.Rubber, 0.4f), new("WHITE", "#e4e6ea", Cloth.Rubber, 0.5f), new("RED", "#b3142a", Cloth.Rubber, 0.55f),
            new("LIME", "#8fe02b", Cloth.Rubber, 0.5f), new("CARBON", "#8f97a3", Cloth.Carbon, 0.6f, 0.3f), new("GOLD", "#ffd36b", Cloth.Gold, 0.45f, 0.85f),
            new("BLUE", "#2456d8", Cloth.Rubber, 0.5f), new("PINK", "#ff5fae", Cloth.Rubber, 0.55f), new("CIRCUIT", "#4d7f9d", Cloth.Tech, 0.5f, 0.4f), new("ARMY", "#4c5637"), new("VIOLET", "#7440cf", Cloth.Rubber, 0.55f)
        };
        static readonly Choice[] metal =
        {
            new("WHITE STEEL", "#dfe4ea"), new("BLACK", "#2b2e35"), new("GOLD", "#ffc85a"), new("COPPER", "#d98757"), new("RED", "#c01a2c"),
            new("BLUE", "#2f62d8"), new("GREEN", "#2f9c5a"), new("PINK", "#f07ab4"), new("VIOLET", "#7440cf"), new("TEAL", "#1ba89c"), new("ROSE GOLD", "#e8a598"), new("ORANGE", "#e8701a")
        };
        static readonly Choice[] glow =
        {
            new("CYAN", "#35e0ff"), new("RED", "#ff2b36"), new("ORANGE", "#ff8a1f"), new("YELLOW", "#ffe02e"), new("GREEN", "#4dff5e"),
            new("BLUE", "#3d6bff"), new("VIOLET", "#a24dff"), new("PINK", "#ff4fb6"), new("WHITE", "#ffffff"), new("LIME", "#b6ff2e"), new("TEAL", "#21ffc0"), new("AMBER", "#ffb52e")
        };
        static readonly Choice[] menu = { new("RED", "#e8001c"), new("ORANGE", "#f06a00"), new("LIME", "#4aa800"), new("TEAL", "#009c9c"), new("BLUE", "#1463ff"), new("VIOLET", "#7a22ee"), new("PINK", "#e8128a") };

        /// <summary>A ready-made look. The numbers are in the order of LookPart, without the menu.</summary>
        public static readonly (string name, int[] parts)[] Outfits =
        {
            ("MIKA", new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }),
            ("NIGHT RUNNER", new[] { 1, 1, 1, 2, 1, 2, 1, 0, 1, 1 }),
            ("NEON", new[] { 3, 6, 0, 1, 2, 8, 1, 2, 7, 7 }),
            ("GOLDEN BOY", new[] { 0, 2, 0, 3, 5, 10, 4, 6, 2, 3 }),
            ("SHADOW NINJA", new[] { 4, 1, 0, 0, 7, 1, 1, 0, 1, 6 }),
            ("HAZARD CREW", new[] { 1, 3, 1, 4, 6, 5, 3, 1, 1, 2 }),
            ("ICE KING", new[] { 2, 4, 1, 7, 5, 6, 4, 2, 5, 0 }),
            ("DEMON", new[] { 2, 5, 0, 5, 3, 4, 5, 3, 4, 1 }),
            ("ANGEL", new[] { 2, 2, 0, 0, 4, 6, 4, 2, 2, 8 }),
            ("MACHINE", new[] { 4, 1, 0, 7, 1, 3, 6, 5, 0, 4 })
        };

        public static Choice[] Of(LookPart part) => part switch
        {
            LookPart.Hair => hair, LookPart.HairColor => hairColor, LookPart.Beard => beard, LookPart.Skin => skin, LookPart.HeadGear => headGear,
            LookPart.Jacket => jacket, LookPart.Trousers => trousers, LookPart.Boots => boots, LookPart.Metal => metal, LookPart.Glow => glow, _ => menu
        };

        /// <summary>The number of your choice.</summary>
        public static int Chosen(LookPart part) => Mathf.Clamp(PlayerPrefs.GetInt("look" + part, 0), 0, Of(part).Length - 1);
        public static Choice Now(LookPart part) => WithOwn(part, Of(part)[Chosen(part)]);
        public static void Choose(LookPart part, int number)
        {
            ForgetMix(part);
            PlayerPrefs.SetInt("look" + part, number);
        }
        /// <summary>The first tones are light, the others use the darker picture.</summary>
        public static bool IsDarkSkin => Chosen(LookPart.Skin) is >= 3 and <= 5;

        public static void Wear(int outfit)
        {
            for (int i = 0; i < Outfits[outfit].parts.Length; i++) Choose((LookPart)i, Outfits[outfit].parts[i]);
        }

        /// <summary>The outfit you wear, or -1 if you mixed your own.</summary>
        public static int Outfit()
        {
            for (int i = 0; i < Outfits.Length; i++)
            {
                bool isSame = true;
                for (int k = 0; k < Outfits[i].parts.Length; k++) isSame &= Chosen((LookPart)k) == Outfits[i].parts[k];
                if (isSame) return i;
            }
            return -1;
        }

        public static void Shuffle()
        {
            foreach (var part in Parts) if (part != LookPart.Menu) Choose(part, UnityEngine.Random.Range(0, Of(part).Length));
        }
    }
}
