using UnityEngine;

namespace OverclockMall
{
    // The mall cop mech and the boss, for when the downloaded models are missing. All of them look toward +Z.
    public partial class RobotModels
    {
        Mesh MechBody()
        {
            Begin();
            BigBody("#2f4f8f");
            At(0, 2.0f, 0.48f, "#ffd700", Surface.Metal, 90, 0, 0).Cylinder(0.12f, 0.12f, 0.03f, 6);
            At(0, 2.84f, 0.05f, "#16181d", Surface.Plastic).Cylinder(0.3f, 0.36f, 0.08f, 20); // a police cap
            return End("Mech");
        }

        // The same body in green overalls, with a bucket on its back and a mop in its hand.
        Mesh JanitorBody()
        {
            Begin();
            BigBody("#2f8f6a");
            At(0, 2.87f, 0.05f, "#ffd23f", Surface.Plastic).Cylinder(0.24f, 0.33f, 0.14f, 20); // a cap
            At(0, 2.82f, 0.38f, "#ffd23f", Surface.Plastic).Box(new Vector3(0.36f, 0.03f, 0.24f));
            At(0, 2.0f, -0.68f, "#3fa2ff", Surface.Plastic).Cylinder(0.42f, 0.32f, 0.75f, 24);
            At(0, 2.38f, -0.68f, "#dff1ff", Surface.Plastic).Sphere(0.36f); // foam
            At(0.86f, 1.55f, 0.62f, "#b98352", Surface.Plastic, 14).Cylinder(0.035f, 0.035f, 2.9f, 10);
            At(0.86f, 0.14f, 0.27f, "#8a94a6", Surface.Metal, 14).Box(new Vector3(0.5f, 0.08f, 0.12f));
            for (int i = 0; i < 7; i++)
                At(0.64f + i * 0.073f, 0.07f, 0.27f + (i % 2) * 0.08f, "#f2f2f2", Surface.Plastic, 20 - i * 6).Cylinder(0.035f, 0.05f, 0.22f, 8);
            return End("Janitor");
        }

        void BigBody(string armor)
        {
            const string steel = "#8a94a6", dark = "#16181d";
            At(0, 1.95f, 0, armor, Surface.Metal).Box(new Vector3(1.25f, 0.95f, 0.85f));
            At(0, 2.0f, 0.44f, "#d7dbe3", Surface.Metal).Box(new Vector3(0.8f, 0.4f, 0.05f)); // the badge plate
            At(0, 1.35f, 0, dark, Surface.Plastic).Box(new Vector3(0.75f, 0.3f, 0.6f));
            At(0, 2.62f, 0.05f, armor, Surface.Metal).Box(new Vector3(0.55f, 0.36f, 0.5f));
            foreach (int side in new[] { -1, 1 })
            {
                At(side * 0.8f, 2.2f, 0, steel, Surface.Metal).Sphere(0.27f);
                At(side * 0.86f, 1.75f, 0.05f, steel, Surface.Metal).Cylinder(0.13f, 0.12f, 0.6f, 14);
                At(side * 0.86f, 1.3f, 0.2f, armor, Surface.Metal, 35).Box(new Vector3(0.36f, 0.6f, 0.36f));
                At(side * 0.86f, 0.98f, 0.42f, dark, Surface.Metal, 35).Box(new Vector3(0.4f, 0.2f, 0.4f)); // fists
                At(side * 0.34f, 0.9f, 0, steel, Surface.Metal).Cylinder(0.15f, 0.13f, 0.7f, 14);
                At(side * 0.34f, 0.42f, 0.02f, armor, Surface.Metal).Box(new Vector3(0.36f, 0.6f, 0.42f));
                At(side * 0.34f, 0.07f, 0.1f, dark, Surface.Plastic).Box(new Vector3(0.44f, 0.14f, 0.72f));
            }
        }

        Mesh MechEyes()
        {
            Begin();
            At(0, 2.64f, 0.31f, "#ffffff", Surface.Plastic).Box(new Vector3(0.42f, 0.08f, 0.03f));
            foreach (int side in new[] { -1, 1 })
                At(side * 0.14f, 2.95f, 0.05f, "#ffffff", Surface.Plastic).Box(new Vector3(0.2f, 0.12f, 0.12f)); // the light bar
            return End("Mech eyes");
        }

        Mesh TurretBody()
        {
            Begin();
            foreach (int i in new[] { 0, 1, 2 })
                At(0, 0.2f, 0, "#8a94a6", Surface.Metal, 28, i * 120).Cylinder(0.02f, 0.025f, 0.46f, 8);
            At(0, 0.46f, 0, "#2b2f38", Surface.Plastic).Box(new Vector3(0.2f, 0.2f, 0.26f));
            foreach (int side in new[] { -1, 1 })
                At(side * 0.05f, 0.47f, 0.24f, "#8a94a6", Surface.Metal, 90).Cylinder(0.018f, 0.018f, 0.28f, 10);
            return End("Turret");
        }

        Mesh TurretEyes()
        {
            Begin();
            At(0, 0.58f, 0, "#ffffff", Surface.Plastic).Cylinder(0.05f, 0.06f, 0.04f, 12);
            return End("Turret light");
        }

        // A glowing person, a bit like you.
        Mesh DecoyBody()
        {
            Begin();
            At(0, 1.62f, 0, "#ffffff", Surface.Plastic).Sphere(0.13f);
            At(0, 1.18f, 0, "#ffffff", Surface.Plastic).Cylinder(0.2f, 0.16f, 0.6f, 14);
            foreach (int side in new[] { -1, 1 })
            {
                At(side * 0.1f, 0.44f, 0, "#ffffff", Surface.Plastic).Cylinder(0.08f, 0.06f, 0.86f, 12);
                At(side * 0.27f, 1.15f, 0, "#ffffff", Surface.Plastic, 0, 0, side * 8).Cylinder(0.05f, 0.04f, 0.62f, 10);
            }
            return End("Hologram");
        }
    }
}
