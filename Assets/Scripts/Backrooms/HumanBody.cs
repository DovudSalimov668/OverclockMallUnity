using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>Mika: the hand with the flashlight in front of you, and your own body when you look down.</summary>
    public class HumanBody : MonoBehaviour
    {
        [SerializeField] PlayerBody player;
        [SerializeField] CharacterController body;
        [SerializeField] Material jacket, jeans, skin, shoes, metal, lamp;

        readonly List<Mesh> meshes = new();
        readonly List<Transform> legs = new(), shins = new();
        Transform arm;
        MeshRenderer glass;
        float walked, fear;
        Vector3 armPlace;

        void Start()
        {
            // The body stands a little behind the camera, or you would look into your own neck.
            var all = Joint(transform, new(0, 0, -0.2f));
            Part(all, jacket, new Flesh.Ring[]
            {
                new(0.84f, 0.001f, 0.001f), new(0.86f, 0.165f, 0.1f), new(1.05f, 0.14f, 0.085f), new(1.2f, 0.165f, 0.09f), new(1.27f, 0.13f, 0.06f), new(1.3f, 0.001f, 0.001f)
            }, 0.05f);
            foreach (int side in new[] { -1, 1 })
            {
                var leg = Joint(all, new(side * 0.095f, 0.88f, 0));
                Limb(leg, jeans, 0.43f, 0.17f);
                var shin = Joint(leg, new(0, -0.42f, 0));
                Limb(shin, jeans, 0.38f, 0.125f);
                Part(shin, shoes, new Flesh.Ring[] { new(-0.09f, 0.001f, 0.001f), new(-0.07f, 0.045f, 0.04f), new(0.05f, 0.052f, 0.05f), new(0.17f, 0.048f, 0.035f), new(0.21f, 0.001f, 0.001f) }, 0)
                    .SetLocalPositionAndRotation(new(0, -0.41f, 0), Quaternion.Euler(90, 0, 0));
                legs.Add(leg);
                shins.Add(shin);
            }
            BuildArm();
        }

        // The arm comes from the lower right corner of your view and points forward.
        void BuildArm()
        {
            arm = Joint(player.Eyes, armPlace = new(0.24f, -0.27f, 0.42f));
            arm.localRotation = Quaternion.Euler(-4, -7, 0);
            var sleeve = Limb(arm, jacket, 0.5f, 0.115f);
            sleeve.SetLocalPositionAndRotation(new(0.02f, -0.015f, -0.09f), Quaternion.Euler(78, 8, 0));
            Part(arm, skin, new Flesh.Ring[] { new(-0.07f, 0.024f, 0.021f), new(-0.02f, 0.03f, 0.022f), new(0.03f, 0.043f, 0.024f), new(0.075f, 0.04f, 0.022f), new(0.09f, 0.001f, 0.001f) }, 0.04f)
                .SetLocalPositionAndRotation(new(0.012f, -0.022f, -0.03f), Quaternion.Euler(90, 0, -25));
            for (int i = 0; i < 4; i++) // the fingers go around the flashlight from below
            {
                var finger = Joint(arm, new(0.03f, -0.014f, -0.005f + i * 0.021f));
                finger.localRotation = Quaternion.Euler(0, 0, -52);
                Limb(finger, skin, 0.034f, 0.019f);
                var tip = Joint(finger, new(0, -0.034f, 0));
                tip.localRotation = Quaternion.Euler(0, 0, -78);
                Limb(tip, skin, 0.03f, 0.017f);
            }
            var thumb = Joint(arm, new(0.008f, 0.024f, -0.025f));
            thumb.localRotation = Quaternion.Euler(-82, 14, 0);
            Limb(thumb, skin, 0.055f, 0.021f);

            Tube(new(0, 0, 0.03f), 0.034f, 0.19f, metal);
            Tube(new(0, 0, 0.145f), 0.05f, 0.05f, metal);
            glass = Tube(new(0, 0, 0.171f), 0.043f, 0.004f, lamp);
        }

        MeshRenderer Tube(Vector3 place, float wide, float length, Material material)
        {
            var tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(tube.GetComponent<Collider>());
            tube.transform.SetParent(arm, false);
            tube.transform.SetLocalPositionAndRotation(place, Quaternion.Euler(90, 0, 0));
            tube.transform.localScale = new(wide, length / 2, wide);
            var look = tube.GetComponent<MeshRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return look;
        }

        static Transform Joint(Transform parent, Vector3 place)
        {
            var joint = new GameObject("Joint").transform;
            joint.SetParent(parent, false);
            joint.localPosition = place;
            return joint;
        }

        Transform Limb(Transform parent, Material material, float length, float thick) => Put(parent, material, Flesh.Limb(length, thick));
        Transform Part(Transform parent, Material material, Flesh.Ring[] rings, float bumps) => Put(parent, material, Flesh.Make(rings, bumps));

        Transform Put(Transform parent, Material material, Mesh mesh)
        {
            meshes.Add(mesh);
            var part = new GameObject("Part", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            part.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var look = part.GetComponent<MeshRenderer>();
            look.sharedMaterial = material;
            // Your own shadow from your own lamp would cover everything.
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return part;
        }

        void LateUpdate()
        {
            Vector3 speed = body.velocity;
            float pace = new Vector2(speed.x, speed.z).magnitude;
            walked += pace * Time.deltaTime;
            float step = Mathf.Sin(walked * 2.1f), much = Mathf.Clamp01(pace / 5);
            for (int i = 0; i < legs.Count; i++)
            {
                float swing = (i == 0 ? step : -step) * much;
                legs[i].localRotation = Quaternion.Euler(-swing * 34, 0, 0);
                shins[i].localRotation = Quaternion.Euler(Mathf.Max(0, -swing) * 50 + 4, 0, 0);
            }
            // The hand swings with your steps, breathes, and shakes when something is near.
            fear = Mathf.MoveTowards(fear, Mathf.Clamp01(1 - player.Nearest / 12), Time.deltaTime);
            float shake = fear * 0.004f;
            arm.localPosition = armPlace + new Vector3(
                Mathf.Cos(walked * 1.05f) * 0.012f * much + (Mathf.PerlinNoise(Time.time * 17, 0) - 0.5f) * shake * 2,
                Mathf.Abs(step) * -0.014f * much + Mathf.Sin(Time.time * 1.5f) * 0.003f + (Mathf.PerlinNoise(0, Time.time * 19) - 0.5f) * shake * 2, -0.03f * much);
            glass.enabled = player.LightIsOn;
        }

        // Unity doesn't throw away meshes from code by itself.
        void OnDestroy()
        {
            foreach (var mesh in meshes) Destroy(mesh);
        }
    }
}
