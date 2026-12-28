using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// The machine half of the cyborg: right arm, left lower leg, spine and eye. Everything becomes ONE
    /// mesh, and every part is tied to one bone. The character looks to -Z here, so its right is -X.
    /// </summary>
    public partial class CyborgParts
    {
        static readonly Color EyeRed = PartCatalog.ParseColor("#ff3b30");

        readonly Color Glow;
        readonly List<Hem> hems;
        readonly CharacterLook.Choice cloth;

        readonly BodyCutter cutter;
        readonly Vector3 toUsualHead; // the head is drawn for the usual body and then moved
        readonly Vector3[] jacket;
        readonly BoneWeight[] jacketWeights;
        readonly MeshSketch sketch = new();
        readonly ModelKit k;
        readonly List<BoneWeight> weights = new();
        readonly Dictionary<string, int> numbers = new();

        /// <param name="jacket">The spine lies on top of it</param>
        /// <param name="hems">The openings of the jacket. They get a seam in the color of the cloth</param>
        public CyborgParts(BodyCutter cutter, Mesh jacket, List<Hem> hems, CharacterLook.Choice cloth, Color shell, Color glow, Vector3 toUsualHead)
        {
            this.toUsualHead = toUsualHead;
            Glow = glow;
            (this.hems, this.cloth) = (hems, cloth);
            this.cutter = cutter;
            (this.jacket, jacketWeights) = (jacket.vertices, jacket.boneWeights);
            k = new ModelKit(sketch, shell, glow);
            for (int i = 0; i < cutter.Bones.Length; i++) numbers[cutter.Bones[i].name] = i;
        }

        /// <param name="gear">What is on the head: the name of a choice in CharacterLook</param>
        public static Mesh Gear(string gear, Color shell, Color glow)
        {
            var parts = new CyborgParts(shell, glow);
            parts.HeadGear(gear);
            return parts.sketch.Build(gear);
        }

        /// <summary>Only for a photo of the headgear, without a body.</summary>
        CyborgParts(Color shell, Color glow) => (Glow, k) = (glow, new ModelKit(sketch, shell, glow));

        /// <param name="gear">What is on the head: the name of a choice in CharacterLook</param>
        public Mesh Build(string gear)
        {
            Arm();
            Leg();
            Spine();
            Zipper();
            Seams();
            int first = sketch.Count;
            Head();
            On("Head", () => HeadGear(gear));
            sketch.Shift(first, -toUsualHead);
            var mesh = sketch.Build("Machine", true);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = cutter.Rest;
            return mesh;
        }

        /// <summary>Where a joint is before the character moves.</summary>
        Vector3 At(string bone) => cutter.Rest[numbers[bone]].inverse.GetColumn(3);

        // Everything drawn in here moves with this bone.
        void On(string bone, Action draw) => On(new BoneWeight { boneIndex0 = numbers[bone], weight0 = 1 }, draw);

        // Sewn onto the jacket: it moves with the nearest point of the cloth.
        void OnJacket(Vector3 place, Action draw)
        {
            int nearest = 0;
            for (int i = 1; i < jacket.Length; i++)
                if ((jacket[i] - place).sqrMagnitude < (jacket[nearest] - place).sqrMagnitude) nearest = i;
            On(jacketWeights[nearest], draw);
        }

        void On(BoneWeight weight, Action draw)
        {
            draw();
            while (weights.Count < sketch.Count) weights.Add(weight);
        }

        void Arm()
        {
            Vector3 shoulder = At("upperarm_r"), elbow = At("lowerarm_r"), wrist = At("hand_r");
            Vector3 On1(float t) => Vector3.Lerp(shoulder, elbow, t);
            Vector3 On2(float t) => Vector3.Lerp(elbow, wrist, t);
            Vector3 up = Vector3.up, back = Vector3.forward;
            On("upperarm_r", () =>
            {
                k.Ball(shoulder + Vector3.left * 0.01f, new(0.075f, 0.082f, 0.082f), ModelKit.Dark, Surface.Metal);
                k.Ball(shoulder + new Vector3(-0.022f, 0.022f, 0), new(0.082f, 0.072f, 0.088f), k.Base, Surface.Plate);
                k.Ring(On1(0.36f), ModelKit.AlongX, 0.056f, 0.006f, Glow, Surface.Plastic, 1);
                k.Pipe(On1(0.2f), On1(0.98f), 0.03f, ModelKit.Steel, Surface.Steel);
                k.Pipe(On1(0.4f), On1(0.78f), 0.055f, k.Base, Surface.Plate, 0.049f, 20);
                k.Pipe(On1(0.47f), On1(0.7f), 0.0565f, ModelKit.Black, Surface.Carbon, 0.0535f, 20);
                foreach (int side in new[] { -1, 1 })
                {
                    k.Pipe(On1(0.7f) + back * side * 0.036f, On1(0.97f) + back * side * 0.036f, 0.008f, ModelKit.Copper, Surface.Copper);
                    k.Cable(On1(0.3f) + up * side * 0.045f, On1(0.95f) + up * side * 0.034f, side * -0.012f, 0.005f, side > 0 ? Color.red : ModelKit.Black);
                }
            });
            On("lowerarm_r", () =>
            {
                k.Pipe(elbow - back * 0.052f, elbow + back * 0.052f, 0.042f, ModelKit.Dark, Surface.Metal, -1, 20);
                k.Pipe(elbow - back * 0.056f, elbow + back * 0.056f, 0.022f, Glow, Surface.Plastic, -1, 16, 0.9f);
                k.Pipe(On2(0.05f), On2(1), 0.024f, ModelKit.Steel, Surface.Steel);
                k.Pipe(On2(0.2f), On2(0.82f), 0.053f, k.Base, Surface.Plate, 0.037f, 20);
                k.Pipe(On2(0.17f), On2(0.23f), 0.056f, ModelKit.Black, Surface.Scuffed, -1, 20);
                k.Pipe(On2(0.8f), On2(0.86f), 0.041f, ModelKit.Black, Surface.Scuffed, -1, 20);
                // A screen and a line of light on top, a cable below
                k.Box(On2(0.42f).x, On2(0.42f).y + 0.046f, On2(0.42f).z, 0.07f, 0.008f, 0.04f, Color.white, Surface.TechLight, 3, 0.3f);
                k.Box(On2(0.68f).x, On2(0.68f).y + 0.041f, On2(0.68f).z, 0.05f, 0.006f, 0.008f, Glow, Surface.Plastic, 3, 1);
                k.Cable(On2(0.18f) - up * 0.05f, On2(0.9f) - up * 0.03f, 0.012f, 0.005f, Glow);
                k.Ring(On2(0.93f), ModelKit.AlongX, 0.03f, 0.007f, ModelKit.Steel, Surface.Steel);
            });
            On("hand_r", () =>
            {
                Vector3 middle = (wrist + At("middle_01_r")) / 2;
                k.Ball(wrist, Vector3.one * 0.03f, ModelKit.Dark, Surface.Metal);
                k.Box(middle.x, middle.y, middle.z, 0.1f, 0.028f, 0.085f, ModelKit.Dark, Surface.Metal);
                k.Box(middle.x, middle.y + 0.015f, middle.z, 0.075f, 0.01f, 0.07f, k.Base, Surface.Plate);
                k.Pipe(middle + up * 0.02f, middle + up * 0.022f, 0.014f, Glow, Surface.Plastic, -1, 16, 1);
            });
            foreach (string finger in new[] { "thumb", "index", "middle", "ring", "pinky" })
                for (int i = 1; i <= 3; i++)
                {
                    string next = i < 3 ? $"{finger}_0{i + 1}_r" : $"{finger}_04_leaf_r";
                    Vector3 from = At($"{finger}_0{i}_r"), to = numbers.ContainsKey(next) ? At(next) : from + (from - At($"{finger}_02_r")) * 0.9f;
                    float thick = 0.0105f - i * 0.0008f;
                    On($"{finger}_0{i}_r", () =>
                    {
                        k.Ball(from, Vector3.one * (thick * 1.25f), ModelKit.Black, Surface.Scuffed);
                        k.Pipe(from, to, thick, i == 2 ? k.Base : ModelKit.Steel, Surface.Steel, thick * 0.85f, 10);
                        if (i == 3) k.Ball(to, Vector3.one * (thick * 0.9f), ModelKit.Black, Surface.Rubber);
                    });
                }
        }
    }
}
