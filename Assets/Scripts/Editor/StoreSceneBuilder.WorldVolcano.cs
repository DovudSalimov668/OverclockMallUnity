using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Floor 1: lava streams along the hall and falls down the walls at both ends.
    public static partial class StoreSceneBuilder
    {
        const float StreamFrom = 11.05f, StreamTo = 12;

        static void Volcano(FloorTheme theme)
        {
            Material lava = materials.Lava, rock = materials.Rock;
            float half = plan.width / 2;
            foreach (int side in new[] { -1, 1 })
            {
                float a = side * StreamFrom, b = side * StreamTo;
                Flowing("Lava Stream", new(0.025f * side, 0), m => m.Add(lava, At(-half, 0.002f, Mathf.Min(a, b)), At(half, 0.007f, Mathf.Max(a, b)), only: s => s == Vector3.up));
                // Flat stones along both banks. You can walk over them.
                for (float x = -half + 0.4f; x < half; x += Roll(0.35f, 0.8f))
                    mesher.Ball(rock, At(x, -0.01f, (dice.Next(2) == 0 ? a : b) + Roll(-0.06f, 0.06f)), Roll(0.12f, 0.3f), 0.25f, 7);
            }
            LavaFall(-half, 2);
            LavaFall(half, -5);
        }

        // A wall of lava with a pool at its foot. x is the wall, z the middle.
        static void LavaFall(float x, float z)
        {
            const float wide = 2.3f, deep = 2.6f;
            Material lava = materials.Lava, rock = materials.Rock;
            float inwards = -Mathf.Sign(x), front = x + inwards * 0.05f, edge = x + inwards * deep;
            var face = Vector3.right * inwards;
            Flowing("Lava Fall", new(0, 0.14f), m => m.Add(lava, At(Mathf.Min(x, front), 0, z - wide), At(Mathf.Max(x, front), plan.floorHeight - 0.3f, z + wide), only: s => s == face));
            Flowing("Lava Pool", new(0.03f * -inwards, 0), m => m.Add(lava, At(Mathf.Min(x, edge), 0.05f, z - wide), At(Mathf.Max(x, edge), 0.12f, z + wide), only: s => s == Vector3.up));
            // Boulders around the pool, and a frame of rock up the wall.
            for (float t = 0; t <= deep; t += 0.5f)
                foreach (int s in new[] { -1, 1 }) Boulder(x + inwards * t, z + s * (wide + 0.1f));
            for (float t = -wide; t <= wide; t += 0.5f) Boulder(edge, z + t);
            for (float y = 0.5f; y < plan.floorHeight - 0.3f; y += 0.45f)
                foreach (int s in new[] { -1, 1 }) mesher.Ball(rock, At(x, y, z + s * (wide + Roll(-0.05f, 0.2f))), Roll(0.3f, 0.5f), 1, 8);
            Solid(At(Mathf.Min(x, edge), 0, z - wide - 0.2f), At(Mathf.Max(x, edge), 0.9f, z + wide + 0.2f));

            void Boulder(float bx, float bz) => mesher.Ball(rock, At(bx + Roll(-0.1f, 0.1f), 0.05f, bz + Roll(-0.1f, 0.1f)), Roll(0.28f, 0.5f), 0.8f, 8);
        }

        // An object of its own, because its picture moves.
        static void Flowing(string name, Vector2 speed, System.Action<BoxMesher> draw)
        {
            var piece = OwnMesh(name, draw);
            piece.SetParent(store);
            foreach (var surface in piece.GetComponentsInChildren<Renderer>())
            {
                surface.gameObject.isStatic = false;
                surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                surface.gameObject.AddComponent<Flow>().Speed = speed;
            }
        }
    }
}
