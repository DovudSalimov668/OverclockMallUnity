using System;
using System.Linq;

namespace OverclockMall.EditorTools
{
    /// <summary>The colors and surfaces of one floor. Every floor of the tower has its own idea.</summary>
    public class FloorTheme
    {
        public int floor;
        public string name, idea;
        /// <summary>Pictures from ambientCG and their colors: the halls, the walls, and the shops (which take turns).</summary>
        public string floorPicture, floorColor, wallPicture, wallColor, shopPicture, shopColor, shopColor2, ceilingColor;
        /// <summary>Signs and lines of light, their partner, the lamps, and the haze in the distance.</summary>
        public string neon, neon2, lamp, haze;

        FloorTheme(int floor, string name, string idea) => (this.floor, this.name, this.idea) = (floor, name, idea);

        FloorTheme Surfaces(string floorPicture, string floorColor, string wallPicture, string wallColor, string ceilingColor)
        {
            (this.floorPicture, this.floorColor, this.wallPicture, this.wallColor, this.ceilingColor) = (floorPicture, floorColor, wallPicture, wallColor, ceilingColor);
            return this;
        }

        FloorTheme Shops(string picture, string color, string color2)
        {
            (shopPicture, shopColor, shopColor2) = (picture, color, color2);
            return this;
        }

        FloorTheme Light(string neon, string neon2, string lamp, string haze)
        {
            (this.neon, this.neon2, this.lamp, this.haze) = (neon, neon2, lamp, haze);
            return this;
        }

        public static FloorTheme[] All()
        {
            return new[]
            {
                new FloorTheme(-2, "THE BACKROOMS", "You should not be here").Surfaces("Carpet", "#a8934a", "Plaster", "#d8c25a", "#d9cf9a").Shops("Plaster", "#d8c25a", "#cbb44e").Light("#ffe97a", "#fff6c8", "#ffe9a0", "#6b5c1e"),
                new FloorTheme(-1, "TOXIC BUNKER", "Parking, warehouse and Bunker 13").Surfaces("ConcreteSmooth", "#9fb08f", "ConcreteOld", "#b6c9a4", "#7f8c74").Shops("ConcreteOld", "#a9bd96", "#93a882").Light("#8dff3f", "#ffd23f", "#cfffb0", "#16240f"),
                new FloorTheme(0, "CRYSTAL PLAZA", "The grand entrance").Surfaces("TilesWhite", "#8792ab", "Plaster", "#2a3658", "#39435e").Shops("Plaster", "#46557d", "#8e9bbd").Light("#19c8ff", "#ff2a9d", "#e6efff", "#16244f"),
                new FloorTheme(1, "VOLCANO", "Shops inside a volcano").Surfaces("ConcreteOld", "#5f4c49", "Bricks", "#7a3226", "#33201d").Shops("Bricks", "#8a4030", "#a8743c").Light("#ff5a1f", "#ffc23d", "#ffb48a", "#3a0f06"),
                new FloorTheme(2, "SILK ROAD BAZAAR", "Tea, spices and carpets").Surfaces("Parquet", "#b98a52", "Bricks", "#a87c3e", "#5a4228").Shops("Plaster", "#b58a44", "#27686c").Light("#ffc83d", "#25d0c8", "#ffe0a6", "#4a2f10"),
                new FloorTheme(3, "NEON CITY", "It is always night here").Surfaces("Tech", "#5c4a94", "Tech", "#5a3f96", "#251a44").Shops("Plaster", "#533a8c", "#8e3a7c").Light("#c04dff", "#19e6ff", "#d2a8ff", "#1d0b3a"),
                new FloorTheme(4, "JUNGLE", "Giant trees and a river").Surfaces("Planks", "#a8c46a", "Wood", "#5a8f4c", "#1f4426").Shops("Wood", "#4f9a44", "#7a9a3a").Light("#5dff6a", "#e8ff5a", "#d8ffb0", "#0f3016"),
                new FloorTheme(5, "OCEAN", "Walk under the sea").Surfaces("TilesBlue", "#5fb0b8", "TilesBlue", "#2c93aa", "#12465c").Shops("TilesBlue", "#2ab0c0", "#1f7f9f").Light("#2ff0e0", "#4fa8ff", "#a8fff4", "#043a4a"),
                new FloorTheme(6, "CANDY LAND", "Jump on the jelly").Surfaces("TilesWhite", "#ff9fce", "Plaster", "#ff8fc4", "#ffe0f0").Shops("Plaster", "#ffb0d8", "#b8f0d8").Light("#ff4fa8", "#7dffd0", "#ffe0f0", "#8a3560"),
                new FloorTheme(7, "ICE WORLD", "Careful, it is slippery").Surfaces("Powder", "#a9d4ea", "Powder", "#7fcdf0", "#c4e6f4").Shops("Plaster", "#bfe9fb", "#e8faff").Light("#8fe6ff", "#ffffff", "#e0f8ff", "#5a8fae"),
                new FloorTheme(8, "SPACE STATION", "Low gravity: jump high").Surfaces("Plate", "#8088b0", "Tech", "#5f6cc0", "#0a0c1c").Shops("Tech", "#3f4a86", "#2a2f55").Light("#6a7dff", "#ff5ad8", "#c4ccff", "#04050f"),
                new FloorTheme(9, "SKY GARDEN", "The roof, at sunset").Surfaces("Planks", "#e8b98a", "Plaster", "#ffd9b0", "#ffffff").Shops("Plaster", "#ffcf9a", "#ff9f6a").Light("#ff9a3d", "#ff5a7a", "#ffd9a8", "#d9825a")
            };
        }

        public static FloorTheme Of(FloorTheme[] all, int floor) => all.FirstOrDefault(t => t.floor == floor) ?? all[2];
    }
}
