using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.Backrooms
{
    /// <summary>What a monster looks like, put together from simple shapes, and how it moves.</summary>
    public class MonsterBody : MonoBehaviour
    {
        [SerializeField] Material skin, pale, glow, hole, tooth;
        [SerializeField, Tooltip("Downloaded models. Without them the monster is made of simple shapes")] MonsterModel flayed, guest;

        readonly List<Transform> arms = new(), legs = new();
        readonly List<Mesh> meshes = new();
        Transform head, all;
        MonsterKind kind;
        float height, walked, shake, faceUp;
        MonsterModel model;

        public void Build(MonsterKind kind, float height)
        {
            (this.kind, this.height) = (kind, height);
            var found = kind switch { MonsterKind.Shadow => flayed != null ? flayed : guest, MonsterKind.Guest or MonsterKind.Statue => guest, _ => null };
            if (found != null)
            {
                // The guests are as tall as people. The other one is not.
                model = found;
                model.Begin(kind == MonsterKind.Shadow ? Mathf.Min(height, 2.45f) : 1.85f, kind == MonsterKind.Statue ? new[] { pale } : null);
                (head, faceUp) = (model.Head, kind == MonsterKind.Shadow ? -0.12f : 0.07f);
                return;
            }
            all = new GameObject("Shape").transform;
            all.SetParent(transform, false);
            switch (kind)
            {
                case MonsterKind.Smiler: Smiler(); break;
                case MonsterKind.Hound: Hound(); break;
                default: Person(kind == MonsterKind.Statue ? pale : skin); break;
            }
        }

        Transform Shape(PrimitiveType type, Transform parent, Material material, Vector3 place, Vector3 size, Vector3 turn = default)
        {
            var shape = GameObject.CreatePrimitive(type);
            Destroy(shape.GetComponent<Collider>());
            shape.transform.SetParent(parent, false);
            shape.transform.SetLocalPositionAndRotation(place, Quaternion.Euler(turn));
            shape.transform.localScale = size;
            var look = shape.GetComponent<MeshRenderer>();
            look.sharedMaterial = material;
            if (material == glow) look.shadowCastingMode = ShadowCastingMode.Off;
            return shape.transform;
        }

        Transform Joint(Transform parent, Vector3 place)
        {
            var joint = new GameObject("Joint").transform;
            joint.SetParent(parent, false);
            joint.localPosition = place;
            return joint;
        }

        // Much too tall and thin, bent forward, with arms that reach below its knees.
        void Person(Material material)
        {
            float h = height;
            Skin(all, material, Flesh.Make(new Flesh.Ring[]
            {
                new(h * 0.44f, h * 0.02f, h * 0.02f), new(h * 0.475f, h * 0.056f, h * 0.036f), new(h * 0.55f, h * 0.031f, h * 0.026f),
                new(h * 0.65f, h * 0.062f, h * 0.046f, h * 0.006f), new(h * 0.735f, h * 0.074f, h * 0.045f, h * 0.012f), new(h * 0.775f, h * 0.07f, h * 0.03f, h * 0.022f),
                new(h * 0.8f, h * 0.02f, h * 0.021f, h * 0.036f), new(h * 0.86f, h * 0.014f, h * 0.016f, h * 0.056f)
            }, 0.1f, 7));
            head = Joint(all, new(0, h * 0.83f, h * 0.045f));
            Skin(head, material, Flesh.Make(new Flesh.Ring[]
            {
                new(h * 0.012f, 0.001f, 0.001f, h * 0.03f), new(h * 0.02f, h * 0.018f, h * 0.02f, h * 0.03f), new(h * 0.055f, h * 0.026f, h * 0.036f, h * 0.018f),
                new(h * 0.09f, h * 0.036f, h * 0.045f, h * 0.012f), new(h * 0.135f, h * 0.039f, h * 0.05f, h * 0.006f), new(h * 0.165f, h * 0.022f, h * 0.03f), new(h * 0.174f, 0.001f, 0.001f)
            }, 0.07f));
            bool statue = material == pale;
            // A mouth that is far too long, torn open, with teeth in it.
            Shape(PrimitiveType.Sphere, head, hole, new(0, h * 0.045f, h * 0.049f), new(h * 0.03f, h * 0.062f, h * 0.02f));
            for (int i = -2; i <= 2; i++)
                foreach (int row in new[] { -1, 1 })
                    Shape(PrimitiveType.Cube, head, tooth, new(i * h * 0.0046f, h * (0.045f + row * (0.024f - Mathf.Abs(i) * 0.003f)), h * 0.056f), new(h * 0.003f, h * 0.011f, h * 0.003f), new(0, 0, i * 7 * row));
            foreach (int side in new[] { -1, 1 })
            {
                Shape(PrimitiveType.Sphere, head, hole, new(side * h * 0.0165f, h * 0.098f, h * 0.05f), new(h * 0.024f, h * 0.03f, h * 0.018f), new(0, 0, side * 14));
                if (!statue) Shape(PrimitiveType.Sphere, head, glow, new(side * h * 0.0165f, h * 0.097f, h * 0.058f), Vector3.one * (h * 0.0058f));
                var arm = Joint(all, new(side * h * 0.078f, h * 0.765f, h * 0.02f));
                Skin(arm, material, Flesh.Limb(h * 0.25f, h * 0.026f)).localRotation = Quaternion.Euler(0, 0, side * 5);
                var lower = Joint(arm, new(side * h * 0.022f, -h * 0.25f, 0));
                lower.localRotation = Quaternion.Euler(-14, 0, 0);
                Skin(lower, material, Flesh.Limb(h * 0.27f, h * 0.022f));
                for (int finger = -2; finger <= 2; finger++)
                {
                    var hand = Joint(lower, new(finger * h * 0.005f, -h * 0.272f, 0));
                    hand.localRotation = Quaternion.Euler(-10 - Mathf.Abs(finger) * 5, 0, finger * 9);
                    Skin(hand, material, Flesh.Limb(h * (0.085f - Mathf.Abs(finger) * 0.01f), h * 0.0085f));
                }
                arms.Add(arm);
                var leg = Joint(all, new(side * h * 0.036f, h * 0.48f, 0));
                Skin(leg, material, Flesh.Limb(h * 0.245f, h * 0.04f)).localRotation = Quaternion.Euler(-7, 0, 0);
                var shin = Joint(leg, new(0, -h * 0.24f, h * 0.03f));
                shin.localRotation = Quaternion.Euler(8, 0, 0);
                Skin(shin, material, Flesh.Limb(h * 0.23f, h * 0.032f));
                Shape(PrimitiveType.Capsule, shin, material, new(0, -h * 0.232f, h * 0.022f), new(h * 0.026f, h * 0.04f, h * 0.017f), new(80, 0, 0)); // the foot
                legs.Add(leg);
            }
        }

        Transform Skin(Transform parent, Material material, Mesh mesh)
        {
            meshes.Add(mesh);
            var part = new GameObject("Skin", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            part.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        // Unity doesn't throw away meshes from code by itself.
        void OnDestroy()
        {
            foreach (var mesh in meshes) Destroy(mesh);
        }

        // Only eyes and teeth, floating in the dark.
        void Smiler()
        {
            head = Joint(all, new(0, 1.75f, 0));
            foreach (int side in new[] { -1, 1 }) Shape(PrimitiveType.Sphere, head, glow, new(side * 0.17f, 0.16f, 0), new(0.12f, 0.17f, 0.04f), new(0, 0, side * -14));
            for (int i = -6; i <= 6; i++) // the teeth, on a curve
                Shape(PrimitiveType.Cube, head, glow, new(i * 0.055f, -0.2f + i * i * 0.0062f, 0), new(0.043f, 0.12f - Mathf.Abs(i) * 0.007f, 0.02f), new(0, 0, i * 5));
        }

        // Something on four legs that shouldn't have so many joints.
        void Hound()
        {
            Skin(all, skin, Flesh.Make(new Flesh.Ring[] // lying down: "up" is forward
            {
                new(-0.62f, 0.001f, 0.001f), new(-0.55f, 0.09f, 0.1f), new(-0.35f, 0.12f, 0.14f), new(-0.1f, 0.075f, 0.09f, 0.03f),
                new(0.2f, 0.14f, 0.19f), new(0.45f, 0.13f, 0.17f), new(0.62f, 0.07f, 0.08f, -0.06f), new(0.72f, 0.05f, 0.06f, -0.12f)
            }, 0.14f, 8)).SetLocalPositionAndRotation(new(0, 0.9f, -0.05f), Quaternion.Euler(90, 0, 0));
            for (int i = 0; i < 9; i++) Shape(PrimitiveType.Cube, all, skin, new(0, 1.03f + Mathf.Sin(i * 0.5f) * 0.05f, -0.55f + i * 0.12f), new(0.018f, 0.15f, 0.04f), new(-35, 0, i % 2 * 12 - 6)); // the spine
            head = Joint(all, new(0, 1.02f, 0.62f));
            Skin(head, skin, Flesh.Make(new Flesh.Ring[]
            {
                new(-0.05f, 0.001f, 0.001f), new(0, 0.08f, 0.09f), new(0.12f, 0.1f, 0.1f), new(0.24f, 0.062f, 0.06f), new(0.44f, 0.045f, 0.035f), new(0.48f, 0.001f, 0.001f)
            }, 0.1f)).localRotation = Quaternion.Euler(90, 0, 0);
            var jaw = Skin(head, skin, Flesh.Make(new Flesh.Ring[] { new(0, 0.04f, 0.03f), new(0.2f, 0.05f, 0.025f), new(0.36f, 0.03f, 0.015f), new(0.4f, 0.001f, 0.001f) }, 0.1f));
            jaw.SetLocalPositionAndRotation(new(0, -0.05f, 0.05f), Quaternion.Euler(118, 0, 0)); // hangs open much too far
            for (int i = 0; i < 6; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    float z = 0.24f + i * 0.036f, x = side * (0.055f - i * 0.005f), size = i == 4 ? 0.075f : 0.045f;
                    Shape(PrimitiveType.Cube, head, tooth, new(x, -0.03f - size / 2, z), new(0.009f, size, 0.012f), new(side * 4, 0, side * -8));
                    Shape(PrimitiveType.Cube, jaw, tooth, new(x * 0.7f, 0.14f + i * 0.036f, -0.045f), new(0.008f, 0.012f, 0.045f));
                }
            foreach (int side in new[] { -1, 1 })
            {
                Shape(PrimitiveType.Sphere, head, hole, new(side * 0.075f, 0.055f, 0.19f), new(0.05f, 0.05f, 0.07f));
                Shape(PrimitiveType.Sphere, head, glow, new(side * 0.09f, 0.06f, 0.21f), Vector3.one * 0.022f);
                foreach (float z in new[] { 0.42f, -0.5f })
                {
                    var leg = Joint(all, new(side * 0.13f, 0.92f, z));
                    float bend = z > 0 ? 24 : -26;
                    Skin(leg, skin, Flesh.Limb(0.48f, 0.11f)).localRotation = Quaternion.Euler(bend, 0, side * 7);
                    var lower = Joint(leg, Quaternion.Euler(bend, 0, side * 7) * new Vector3(0, -0.47f, 0));
                    lower.localRotation = Quaternion.Euler(-bend * 0.9f, 0, 0);
                    Skin(lower, skin, Flesh.Limb(0.45f, 0.07f));
                    for (int claw = -1; claw <= 1; claw++) Shape(PrimitiveType.Capsule, lower, tooth, new(claw * 0.03f, -0.46f, 0.05f), new(0.014f, 0.05f, 0.014f), new(75, claw * 18, 0));
                    legs.Add(leg);
                }
            }
        }

        /// <summary>The last thing you see: it jumps in front of your eyes.</summary>
        public IEnumerator Scare(PlayerBody player)
        {
            player.Freeze();
            var eyes = player.Eyes;
            eyes.localRotation = Quaternion.identity;
            var light = new GameObject("Scare Light").AddComponent<Light>();
            light.transform.SetParent(eyes, false);
            light.transform.localPosition = new Vector3(0.15f, -0.45f, 0.1f); // from below, like a flashlight under a chin
            (light.range, light.intensity, light.color) = (3, 0.55f, new Color(1, 0.8f, 0.7f));
            foreach (var arm in arms) arm.localRotation = Quaternion.Euler(-105, 0, 0);
            transform.rotation = Quaternion.LookRotation(-player.transform.forward);
            if (model != null) model.Once("Scream", 1.6f, 3);
            for (float t = 0; t < 1.15f; t += Time.deltaTime)
            {
                float near = Mathf.Lerp(1.5f, model != null ? 0.5f : 0.62f, Mathf.Clamp01(t * 6));
                Vector3 face = eyes.position + eyes.forward * near + UnityEngine.Random.insideUnitSphere * 0.035f;
                transform.position += face - (head.position + transform.up * (model != null ? faceUp : kind is MonsterKind.Smiler or MonsterKind.Hound ? 0 : height * 0.08f));
                if (model == null) head.rotation = Quaternion.LookRotation(eyes.position - head.position) * Quaternion.Euler(0, 0, Mathf.Sin(t * 60) * 12);
                yield return new WaitForEndOfFrame();
            }
            Destroy(light.gameObject);
        }

        Quaternion upright;
        bool knowsUpright;

        /// <summary>0 = stands straight, 1 = throws its whole body at you, below 0 = you hit it.</summary>
        public void Lean(float amount)
        {
            var figure = model != null ? model.transform : all;
            if (!knowsUpright) (upright, knowsUpright) = (figure.localRotation, true);
            figure.localRotation = Quaternion.Euler(24 * amount, 0, 0) * upright;
        }

        /// <summary>It hits you with its claws. Not every model has a movement for that.</summary>
        public void Strike()
        {
            if (model != null) model.Once("Attack", 2.2f, 1.1f);
            else foreach (var arm in arms) arm.localRotation = Quaternion.Euler(-140, 0, 0);
        }

        public void Animate(float speed, bool hunting, Vector3 eyes)
        {
            if (model != null)
            {
                model.Animate(speed, kind == MonsterKind.Statue && speed < 0.05f);
                return;
            }
            walked += speed * Time.deltaTime;
            float swing = Mathf.Sin(walked * (kind == MonsterKind.Hound ? 4.5f : 2.4f)) * Mathf.Clamp01(speed / 2);
            for (int i = 0; i < legs.Count; i++) legs[i].localRotation = Quaternion.Euler(swing * (i is 0 or 3 ? 34 : -34), 0, 0);
            // While it hunts, it holds both arms out in front of it.
            for (int i = 0; i < arms.Count; i++)
                arms[i].localRotation = Quaternion.Slerp(arms[i].localRotation, Quaternion.Euler(hunting ? -78 + swing * 12 : swing * (i == 0 ? -18 : 18), 0, 0), Time.deltaTime * 5);

            if (speed > 0.05f || kind != MonsterKind.Statue)
            {
                head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(eyes - head.position), Time.deltaTime * 6);
                // Now and then its head twitches.
                if (UnityEngine.Random.value < Time.deltaTime * 0.8f) shake = 1;
                shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 4);
                head.localRotation *= Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 70) * 16 * shake);
            }
            if (kind == MonsterKind.Smiler) all.localPosition = Vector3.up * (Mathf.Sin(Time.time * 1.6f) * 0.09f);
        }
    }
}
