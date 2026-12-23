using UnityEngine;

namespace OverclockMall
{
    // The vacuum with teeth. It looks toward +Z.
    public partial class RobotModels
    {
        Mesh VacuumBody()
        {
            var k = Kit();
            Color red = PartCatalog.ParseColor("#c9372c"), orange = PartCatalog.ParseColor("#ff8c42");
            Vector3 up = Vector3.up;
            void Ring(float low, float high, float radius, float end, Color color, Surface surface) => k.Pipe(up * low, up * high, radius, color, surface, end, 40);
            Ring(0.03f, 0.05f, 0.27f, 0.305f, Coal, Surface.Plastic);
            Ring(0.05f, 0.12f, 0.31f, 0.315f, Coal, Surface.Carbon);
            Ring(0.12f, 0.132f, 0.318f, 0.318f, orange, Surface.Paint);
            Ring(0.132f, 0.18f, 0.314f, 0.3f, Shell, Surface.Paint);
            Ring(0.18f, 0.198f, 0.3f, 0.265f, Shell, Surface.Paint);
            Ring(0.198f, 0.203f, 0.235f, 0.232f, Coal, Surface.Scuffed);
            k.Ring(0, 0.2f, 0, 0.236f, 0.004f, ModelKit.Steel, Surface.Steel);
            for (int i = 0; i < 6; i++) k.Pipe(Around(i * 60 + 30) * 0.215f + up * 0.2f, Around(i * 60 + 30) * 0.215f + up * 0.206f, 0.007f, ModelKit.Steel, Surface.Steel, -1, 6);

            // The turning laser eye, the dust bin with its lid, and a warning stripe somebody added by hand
            k.Pipe(new(0, 0.2f, -0.04f), new(0, 0.225f, -0.04f), 0.075f, Coal, Surface.Plastic, 0.068f, 28);
            k.Pipe(new(0, 0.243f, -0.04f), new(0, 0.262f, -0.04f), 0.068f, Coal, Surface.Plastic, 0.055f, 28);
            for (int i = 0; i < 5; i++) k.Pipe(Around(i * 72) * 0.058f + new Vector3(0, 0.222f, -0.04f), Around(i * 72) * 0.058f + new Vector3(0, 0.245f, -0.04f), 0.005f, Coal, Surface.Plastic, -1, 8);
            k.Box(0, 0.205f, -0.18f, 0.16f, 0.01f, 0.08f, ModelKit.Dark, Surface.Plastic);
            k.Box(0, 0.212f, -0.205f, 0.07f, 0.008f, 0.014f, ModelKit.Steel, Surface.Steel);
            for (int i = 0; i < 4; i++) k.Box(-0.13f + i * 0.018f, 0.2045f, 0.09f, 0.009f, 0.003f, 0.09f, i % 2 == 0 ? Yellow : Color.black, Surface.Paint);
            foreach (int side in new[] { -1, 1 })
            {
                // Wheels, cables that somebody pulled out, and a screwed-on blade
                k.Pipe(new(side * 0.17f, 0.045f, -0.02f), new(side * 0.205f, 0.045f, -0.02f), 0.045f, Color.black, Surface.Rubber, -1, 20);
                k.Cable(new(side * 0.09f, 0.2f, -0.08f), new(side * 0.2f, 0.19f, -0.17f), -0.035f, 0.006f, side > 0 ? red : Yellow);
                k.Pipe(new(side * 0.2f, 0.205f, 0.06f), new(side * 0.2f, 0.215f, 0.06f), 0.016f, ModelKit.Steel, Surface.Steel);
                k.Pipe(new(side * 0.2f, 0.212f, 0.06f), new(side * 0.17f, 0.2f, 0.25f), 0.01f, ModelKit.Steel, Surface.Steel, 0.008f);
                k.Box(side * 0.12f, 0.192f, 0.262f, 0.11f, 0.02f, 0.03f, Coal, Surface.Metal, 12); // angry brows
            }
            // The mouth: two rows of steel teeth
            for (int i = -3; i <= 3; i++)
            {
                var way = Quaternion.Euler(0, i * 11, 0) * Vector3.forward;
                k.Pipe(way * 0.315f + up * 0.112f, way * 0.335f + up * 0.066f, 0.017f, ModelKit.Steel, Surface.Steel, 0.001f, 6);
                if (i < 3) k.Pipe(Quaternion.Euler(0, 5.5f, 0) * way * 0.31f + up * 0.03f, Quaternion.Euler(0, 5.5f, 0) * way * 0.33f + up * 0.078f, 0.015f, ModelKit.Steel, Surface.Steel, 0.001f, 6);
            }
            return End("Vacuum");
        }

        static Vector3 Around(float degrees) => Quaternion.Euler(0, degrees, 0) * Vector3.forward;

        Mesh VacuumEyes()
        {
            var k = Kit();
            foreach (int side in new[] { -1, 1 }) k.Pipe(new(side * 0.115f, 0.162f, 0.265f), new(side * 0.12f, 0.16f, 0.288f), 0.026f, Color.white, Surface.Plastic, 0.02f);
            k.Pipe(new(0, 0.226f, -0.04f), new(0, 0.242f, -0.04f), 0.048f, Color.white, Surface.Plastic);
            k.Box(0, 0.206f, 0.15f, 0.05f, 0.005f, 0.012f, Color.white, Surface.Plastic);
            return End("Vacuum eyes");
        }

        Mesh VacuumBrush()
        {
            var k = Kit();
            for (int i = 0; i < 6; i++)
            {
                var way = Around(i * 60);
                k.Pipe(way * 0.05f + Vector3.up * 0.026f, way * 0.37f + Vector3.up * 0.012f, 0.008f, i % 2 == 0 ? Yellow : Coal, Surface.Fabric, 0.013f, 6);
            }
            return End("Vacuum brush");
        }
    }
}
