using UnityEngine;

namespace OverclockMall
{
    // The security drone. It looks toward +Z.
    public partial class RobotModels
    {
        static readonly Color Shell = PartCatalog.ParseColor("#e3e7ee"), Police = PartCatalog.ParseColor("#2450b8"),
            Coal = PartCatalog.ParseColor("#1c2027"), Yellow = PartCatalog.ParseColor("#ffc93c");

        ModelKit Kit()
        {
            Begin();
            return new ModelKit(sketch, Shell, Police);
        }

        Mesh DroneBody()
        {
            var k = Kit();
            // The hull: a dark belly, a white shell in three steps, a blue nose
            k.Box(0, 0.15f, 0, 0.3f, 0.09f, 0.5f, Coal, Surface.Carbon);
            k.Box(0, 0.215f, -0.01f, 0.27f, 0.06f, 0.46f, Shell, Surface.Paint);
            k.Box(0, 0.255f, -0.03f, 0.2f, 0.04f, 0.34f, Shell, Surface.Paint);
            k.Box(0, 0.205f, 0.21f, 0.22f, 0.05f, 0.09f, Police, Surface.Paint, -14);
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.137f, 0.215f, -0.02f, 0.004f, 0.026f, 0.36f, Police, Surface.Paint);
                for (int i = 0; i < 5; i++) k.Box(side * 0.152f, 0.15f, -0.12f + i * 0.03f, 0.004f, 0.045f, 0.012f, Color.black, Surface.Rubber);
                k.Cable(new(side * 0.1f, 0.19f, -0.24f), new(side * 0.05f, 0.12f, -0.24f), 0.04f, 0.007f, Yellow);
            }
            k.Box(0, 0.278f, -0.06f, 0.12f, 0.012f, 0.18f, Coal, Surface.Plastic); // the battery
            k.Box(0, 0.286f, -0.06f, 0.05f, 0.006f, 0.12f, Yellow, Surface.Paint);
            k.Pipe(new(0.06f, 0.27f, -0.18f), new(0.08f, 0.42f, -0.22f), 0.004f, Coal, Surface.Rubber, 0.002f, 8); // antenna
            k.Ball(new(0.08f, 0.42f, -0.22f), Vector3.one * 0.008f, Yellow, Surface.Plastic);

            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                {
                    Vector3 hub = new(x * 0.42f, 0.22f, z * 0.42f), root = new(x * 0.12f, 0.19f, z * 0.17f);
                    k.Pipe(root, hub, 0.024f, Coal, Surface.Carbon, 0.018f);
                    k.Pipe(root, Vector3.Lerp(root, hub, 0.25f), 0.032f, ModelKit.Steel, Surface.Steel, 0.028f);
                    k.Cable(root + Vector3.down * 0.02f, hub + Vector3.down * 0.03f, 0.02f, 0.004f, PartCatalog.ParseColor("#c9372c"));
                    k.Ring(hub, Quaternion.identity, 0.178f, 0.011f, x * z > 0 ? Shell : Police, Surface.Paint);
                    k.Ring(hub + Vector3.down * 0.025f, Quaternion.identity, 0.174f, 0.007f, Coal, Surface.Plastic);
                    for (int i = 0; i < 3; i++)
                    {
                        var way = Quaternion.Euler(0, i * 120 + 45, 0) * Vector3.forward * 0.175f;
                        k.Pipe(hub + Vector3.down * 0.022f, hub + way + Vector3.down * 0.022f, 0.005f, Coal, Surface.Plastic, -1, 8);
                    }
                    k.Pipe(hub + Vector3.down * 0.05f, hub + Vector3.up * 0.02f, 0.034f, ModelKit.Steel, Surface.Steel, 0.03f);
                    k.Pipe(hub + Vector3.down * 0.03f, hub + Vector3.down * 0.01f, 0.0355f, ModelKit.Copper, Surface.Copper);
                    // Landing legs
                    k.Pipe(new(x * 0.13f, 0.12f, z * 0.15f), new(x * 0.2f, -0.02f, z * 0.2f), 0.009f, Coal, Surface.Metal);
                }
            foreach (int side in new[] { -1, 1 }) k.Pipe(new(side * 0.2f, -0.02f, -0.27f), new(side * 0.2f, -0.02f, 0.27f), 0.011f, Coal, Surface.Rubber);

            // The camera hangs in a fork under the nose, the taser next to it.
            foreach (int side in new[] { -1, 1 }) k.Box(side * 0.074f, 0.075f, 0.17f, 0.012f, 0.1f, 0.04f, ModelKit.Steel, Surface.Metal);
            k.Ball(new(0, 0.06f, 0.17f), Vector3.one * 0.066f, Coal, Surface.Plastic);
            k.Pipe(new(0, 0.06f, 0.22f), new(0, 0.06f, 0.25f), 0.036f, ModelKit.Steel, Surface.Steel);
            foreach (int side in new[] { -1, 1 })
            {
                k.Pipe(new(side * 0.12f, 0.085f, 0.02f), new(side * 0.12f, 0.085f, 0.3f), 0.017f, Coal, Surface.Metal, 0.012f);
                for (int i = 0; i < 4; i++) k.Ring(new(side * 0.12f, 0.085f, 0.13f + i * 0.035f), ModelKit.AlongZ, 0.018f, 0.004f, ModelKit.Copper, Surface.Copper);
            }
            return End("Drone");
        }

        // These light up in the color of its mood.
        Mesh DroneEyes()
        {
            var k = Kit();
            k.Pipe(new(0, 0.06f, 0.24f), new(0, 0.06f, 0.254f), 0.027f, Color.white, Surface.Plastic);
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.065f, 0.208f, 0.257f, 0.06f, 0.016f, 0.01f, Color.white, Surface.Plastic, -14);
                k.Box(side * 0.045f, 0.292f, 0.07f, 0.06f, 0.028f, 0.04f, Color.white, Surface.Plastic); // police lights
                k.Ball(new(side * 0.12f, 0.085f, 0.302f), Vector3.one * 0.012f, Color.white, Surface.Plastic);
                foreach (int z in new[] { -1, 1 }) k.Ball(new(side * 0.42f, 0.165f, z * 0.42f), Vector3.one * 0.014f, Color.white, Surface.Plastic);
            }
            return End("Drone eyes");
        }

        // One rotor around its own middle. The robot carries four of them.
        Mesh DroneRotor()
        {
            var k = Kit();
            k.Pipe(new(0, -0.005f, 0), new(0, 0.02f, 0), 0.016f, Yellow, Surface.Paint, 0.01f);
            for (int i = 0; i < 3; i++)
            {
                var turn = Quaternion.Euler(0, i * 120, 0);
                k.Pipe(turn * new Vector3(0, 0.006f, 0.01f), turn * new Vector3(0, 0.006f, 0.16f), 0.009f, Coal, Surface.Carbon, 0.004f, 6);
            }
            return End("Drone rotor");
        }
    }
}
