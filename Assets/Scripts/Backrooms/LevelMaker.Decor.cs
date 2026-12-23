using UnityEngine;

namespace OverclockMall.Backrooms
{
    // What stands around in the levels. Everything is close to a wall, so there is always a way through.
    public partial class LevelMaker
    {
        static readonly Vector2Int[] sides = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        void Decorate(Vector2Int cell)
        {
            if (Look.decor == Decor.Pipes) Pipes(cell);
            if (Look.decor == Decor.Pools) Pool(cell);
            if (Chance < 0.05f) pile.Box(blood, At(cell, Between(-1, 0), 0.003f, Between(-1, 0)), At(cell, Between(0.1f, 1), 0.006f, Between(0.1f, 1)), false);

            // One wall of this cell, if it has one. "turn" looks away from that wall.
            var side = sides[random.Next(4)];
            if (!Maze.HasWall(cell, side)) return;
            var turn = Quaternion.LookRotation(new Vector3(-side.x, 0, -side.y));
            Vector3 wall = At(cell) + new Vector3(side.x, 0, side.y) * (Cell / 2 - WallHalf);
            wall += turn * new Vector3(Between(-0.8f, 0.8f), 0, 0);
            void Put(Material material, float x, float y, float z, float width, float height, float depth, bool solid = true) =>
                pile.Turned(material, wall, turn, new(x, y, z), new(width, height, depth), solid);

            switch (Look.decor)
            {
                case Decor.None when Chance < 0.12f: // a socket, or a chair that nobody sat on for years
                    if (Chance < 0.5f) Put(plastic, 0, 0.35f, 0.01f, 0.12f, 0.12f, 0.02f, false);
                    else Chair(Put, 0.7f);
                    break;
                case Decor.Crates when Chance < 0.55f:
                    float large = Between(0.8f, 1.15f);
                    Crate(Put, 0, 0, large);
                    if (Chance < 0.5f) Crate(Put, 0.05f, large, large * 0.8f);
                    if (Chance < 0.4f) Put(cardboard, large * 0.5f + 0.4f, 0.25f, 0.4f, 0.55f, 0.5f, 0.5f);
                    break;
                case Decor.Machines when Chance < 0.6f: Machine(Put); break;
                case Decor.Office when Chance < 0.6f: Desk(Put); break;
                case Decor.Hotel when Chance < 0.6f: HotelDoor(Put); break;
                case Decor.Servers when Chance < 0.7f: ServerRack(Put, -0.65f); ServerRack(Put, 0.05f); ServerRack(Put, 0.75f); break;
                case Decor.Shops when Chance < 0.55f: Shelf(Put); break;
            }
        }

        delegate void Putter(Material material, float x, float y, float z, float width, float height, float depth, bool solid = true);

        void Chair(Putter put, float z)
        {
            put(wood, 0, 0.45f, z, 0.45f, 0.05f, 0.45f);
            put(wood, 0, 0.75f, z - 0.2f, 0.45f, 0.55f, 0.04f);
            foreach (int x in new[] { -1, 1 })
                foreach (int side in new[] { -1, 1 }) put(metal, x * 0.19f, 0.22f, z + side * 0.19f, 0.04f, 0.44f, 0.04f, false);
        }

        void Crate(Putter put, float x, float y, float size)
        {
            float z = size / 2 + 0.05f, half = size / 2;
            put(wood, x, y + half, z, size - 0.06f, size - 0.06f, size - 0.06f);
            foreach (int a in new[] { -1, 1 })
                foreach (int b in new[] { -1, 1 })
                {
                    put(cardboard, x + a * (half - 0.04f), y + half, z + b * (half - 0.04f), 0.09f, size, 0.09f, false);
                    put(cardboard, x, y + half + a * (half - 0.04f), z + b * (half - 0.04f), size, 0.09f, 0.09f, false);
                }
        }

        void Machine(Putter put)
        {
            float width = Between(0.9f, 1.5f), high = Between(1.4f, 2.2f);
            put(metal, 0, high / 2, 0.35f, width, high, 0.7f);
            put(dark, 0, high * 0.7f, 0.71f, width * 0.8f, high * 0.3f, 0.02f, false);
            put(Chance < 0.6f ? flickerLamp : steadyLamp, -width * 0.25f, high * 0.75f, 0.725f, 0.08f, 0.05f, 0.01f, false);
            for (int i = 0; i < 5; i++) put(dark, 0, 0.25f + i * 0.09f, 0.705f, width * 0.7f, 0.035f, 0.02f, false);
            put(warning, 0, high * 0.48f, 0.71f, width, 0.07f, 0.012f, false);
            put(dark, width * 0.3f, (high + Look.height) / 2, 0.2f, 0.14f, Look.height - high, 0.14f, false); // the cable to the ceiling
        }

        void Desk(Putter put)
        {
            put(wood, 0, 0.73f, 0.45f, 1.5f, 0.05f, 0.75f);
            put(metal, -0.7f, 0.36f, 0.45f, 0.05f, 0.7f, 0.7f);
            put(metal, 0.5f, 0.36f, 0.45f, 0.42f, 0.7f, 0.7f);
            for (int i = 0; i < 3; i++) put(dark, 0.5f, 0.15f + i * 0.21f, 0.81f, 0.36f, 0.02f, 0.02f, false);
            put(plastic, -0.15f, 0.95f, 0.3f, 0.5f, 0.38f, 0.4f, false); // an old, deep monitor
            put(Chance < 0.25f ? screen : dark, -0.15f, 0.96f, 0.505f, 0.42f, 0.29f, 0.01f, false);
            put(plastic, -0.15f, 0.77f, 0.68f, 0.45f, 0.025f, 0.15f, false);
            if (Chance < 0.7f) Chair(put, 1.15f);
            if (Chance < 0.5f) put(cardboard, 0.45f, 0.82f, 0.4f, 0.22f, 0.12f, 0.3f, false); // paper
        }

        void HotelDoor(Putter put)
        {
            put(wood, 0, 1.05f, 0.02f, 1, 2.1f, 0.05f, false);
            put(dark, 0, 1.05f, 0.01f, 1.2f, 2.25f, 0.04f, false);
            put(warning, 0.38f, 1.02f, 0.07f, 0.07f, 0.07f, 0.06f, false);
            foreach (float y in new[] { 0.6f, 1.5f }) put(dark, 0, y, 0.048f, 0.6f, 0.55f, 0.005f, false);
            if (Chance < 0.6f) // a lamp next to the door
            {
                put(metal, 0.95f, 1.75f, 0.06f, 0.08f, 0.25f, 0.1f, false);
                put(Chance < 0.7f ? steadyLamp : lampOff, 0.95f, 1.95f, 0.1f, 0.16f, 0.2f, 0.16f, false);
            }
        }

        void ServerRack(Putter put, float x)
        {
            put(dark, x, 1.05f, 0.45f, 0.62f, 2.1f, 0.85f);
            for (int i = 0; i < 9; i++)
            {
                put(metal, x, 0.2f + i * 0.21f, 0.88f, 0.54f, 0.16f, 0.02f, false);
                for (int light = 0; light < 3; light++)
                    if (Chance < 0.6f) put(Chance < 0.5f ? flickerLamp : screen, x - 0.2f + light * 0.06f, 0.2f + i * 0.21f, 0.895f, 0.025f, 0.025f, 0.01f, false);
            }
        }

        void Shelf(Putter put)
        {
            put(metal, 0, 1, 0.04f, 1.6f, 2, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.2f + i * 0.5f;
                put(plastic, 0, y, 0.25f, 1.6f, 0.04f, 0.42f);
                for (int box = 0; box < 5; box++)
                    if (Chance < 0.35f) put(Chance < 0.5f ? cardboard : fabric, -0.62f + box * 0.31f, y + 0.14f, 0.22f, 0.22f, Between(0.15f, 0.27f), 0.22f, false);
            }
        }

        // Along the whole ceiling, in both directions.
        void Pipes(Vector2Int cell)
        {
            float y = Look.height;
            if (cell.x % 2 == 0)
                for (int i = 0; i < 3; i++) pile.Tube(i == 1 ? warning : metal, At(cell, -1.5f + i * 0.32f, y - 0.2f, -2), At(cell, -1.5f + i * 0.32f, y - 0.2f, 2), 0.06f + i * 0.035f);
            if (cell.y % 3 == 0) pile.Tube(dark, At(cell, -2, y - 0.38f, 1.35f), At(cell, 2, y - 0.38f, 1.35f), 0.13f);
            if (Chance < 0.25f && Maze.HasWall(cell, Vector2Int.up)) pile.Tube(metal, At(cell, 1.3f, 0, 1.7f), At(cell, 1.3f, y, 1.7f), 0.08f);
        }

        // Shallow water over the whole floor, and white pillars.
        void Pool(Vector2Int cell)
        {
            pile.Box(water, At(cell, -2, 0.02f, -2), At(cell, 2, 0.14f, 2), false);
            if (Chance > 0.3f) return;
            pile.Tube(Look.wall, At(cell, 1.2f, 0, 1.2f), At(cell, 1.2f, Look.height, 1.2f), 0.35f, 24, true);
        }
    }
}
