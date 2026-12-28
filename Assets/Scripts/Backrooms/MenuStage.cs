using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.Backrooms
{
    /// <summary>
    /// The place behind the start menu: your own character on a round platform, with scenery that fits
    /// the chosen entry. It lies far below the levels and is only switched on while the menu is open.
    /// </summary>
    public class MenuStage : MonoBehaviour
    {
        [Serializable]
        public class Scenery
        {
            public string name;
            public GameObject things;
            public Color air, ambient, key, sides;
            public float fog, keyLight;
            [Tooltip("The shape of the weapon in the hand. Empty: no weapon")] public string weapon;
        }

        // What the camera looks at: the height, how far away, and how far right of the middle the character stands.
        static readonly (float height, float distance, float side)
            home = (0.88f, 4.6f, 0.085f), whole = (0.88f, 4.5f, 0.005f), head = (1.66f, 1.75f, 0.02f), chest = (1.28f, 2.6f, 0.01f), legs = (0.72f, 2.7f, 0.01f), feet = (0.3f, 2.1f, 0.02f);
        // The blade hangs beside the leg, the tip a little to the front.
        static readonly Vector3 Grip = new(-0.12f, 0.03f, 0), BladeWay = new(0.62f, -0.72f, 0.32f);

        const float BackToFront = 5; // seconds until the character faces you again

        [SerializeField] Camera eyes, gameEyes;
        [SerializeField] CyborgBody cyborg;
        [SerializeField] Transform table;
        [SerializeField] Scenery[] sceneries;
        [SerializeField] Light key, left, right;
        [SerializeField, Tooltip("They shine in the menu color")] Renderer[] rings;
        [SerializeField] Material itemMaterial;
        [SerializeField] Texture reflection;
        [SerializeField, Tooltip("Plays everywhere but in the Backrooms")] AudioSource music;
        [SerializeField] BackroomsSound horror;

        (float height, float distance, float side) goal = home, now = home;
        Material ringPaint;
        MeshFilter weapon;
        Mesh blade;
        Scenery scenery;
        float turn, turnSpeed, touched = -100;
        Vector2 sway;

        public Scenery[] Sceneries { get => sceneries; set => sceneries = value; }

        void OnEnable()
        {
            gameEyes.enabled = false;
            (RenderSettings.defaultReflectionMode, RenderSettings.customReflectionTexture, RenderSettings.reflectionIntensity) = (DefaultReflectionMode.Custom, reflection, 0.9f);
            now = (home.height, home.distance + 2.5f, home.side); // the camera comes closer at the start
        }

        void OnDisable()
        {
            if (gameEyes != null) gameEyes.enabled = true;
            (RenderSettings.defaultReflectionMode, RenderSettings.reflectionIntensity) = (DefaultReflectionMode.Skybox, 0.15f);
            if (horror != null) horror.IsSilent = false;
        }

        void OnDestroy()
        {
            Destroy(ringPaint);
            Destroy(blade);
        }

        /// <summary>Changes the scenery behind the character.</summary>
        public void Show(string name)
        {
            var next = Array.Find(sceneries, s => s.name == name);
            if (next == null || next == scenery) return;
            scenery = next;
            foreach (var other in sceneries) other.things.SetActive(other == scenery);
            (RenderSettings.fog, RenderSettings.fogMode, RenderSettings.fogColor, RenderSettings.fogDensity) = (true, FogMode.ExponentialSquared, scenery.air, scenery.fog);
            RenderSettings.ambientLight = scenery.ambient;
            eyes.backgroundColor = scenery.air;
            (key.color, key.intensity) = (scenery.key, scenery.keyLight);
            left.color = right.color = scenery.sides;
            horror.IsSilent = scenery.name != "Backrooms";
            TakeWeapon();
        }

        // The lamps of the stage are so strong that polished steel would only be a white line.
        static MaterialPropertyBlock Duller()
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.5f, 0.51f, 0.55f));
            block.SetFloat("_Smoothness", 0.45f);
            return block;
        }

        void TakeWeapon()
        {
            Destroy(blade);
            blade = null;
            if (weapon == null)
            {
                weapon = new GameObject("Weapon", typeof(MeshRenderer)).AddComponent<MeshFilter>();
                weapon.transform.SetParent(table, false);
                weapon.GetComponent<MeshRenderer>().sharedMaterial = itemMaterial;
            }
            var real = RealWeapons.Mesh(scenery.weapon); // a scanned one if there is one
            var paint = weapon.GetComponent<MeshRenderer>();
            paint.sharedMaterial = real != null ? RealWeapons.Material(scenery.weapon) : itemMaterial;
            paint.SetPropertyBlock(real != null ? Duller() : null);
            if (real != null) blade = Instantiate(real); // a copy, because it is thrown away later
            else if (!string.IsNullOrEmpty(scenery.weapon) && DetailedModels.Find(scenery.weapon) is { } draw)
            {
                var sketch = new MeshSketch();
                draw(new ModelKit(sketch, CharacterLook.Now(LookPart.Metal).color, CharacterLook.Now(LookPart.Glow).color));
                blade = sketch.Build("Menu Weapon");
            }
            weapon.sharedMesh = blade;
        }

        /// <summary>Moves the camera to the part that is being changed. Null = the normal view of the menu.</summary>
        public void LookAt(LookPart? part, bool isCustomizing) => goal = !isCustomizing ? home : part switch
        {
            LookPart.Hair or LookPart.HairColor or LookPart.Beard or LookPart.Skin or LookPart.HeadGear => head,
            LookPart.Jacket or LookPart.Metal => chest,
            LookPart.Trousers => legs,
            LookPart.Boots => feet,
            _ => whole
        };

        /// <summary>Shows a changed look at once.</summary>
        public void Dress(bool withMove)
        {
            cyborg.ApplyLook();
            PaintRings();
            if (blade != null) TakeWeapon(); // the light saber shines in the color of the machine parts
            if (withMove && !cyborg.IsBusy) cyborg.Play("Interact", 1.1f);
        }

        void PaintRings()
        {
            ringPaint ??= new Material(rings[0].sharedMaterial);
            var color = Accent.Now;
            ringPaint.color = color;
            ringPaint.SetColor("_EmissionColor", color.linear * 3);
            foreach (var ring in rings) ring.sharedMaterial = ringPaint;
        }

        /// <summary>Turns the character with the mouse.</summary>
        public void Turn(float degrees)
        {
            turnSpeed = degrees / Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            turn = Mathf.DeltaAngle(0, turn + degrees);
            touched = Time.unscaledTime;
        }

        void Start()
        {
            PlayOptions.Prepare(music);
            PaintRings();
        }

        void LateUpdate()
        {
            cyborg.Move(0, false, false);
            music.volume = Mathf.MoveTowards(music.volume, scenery != null && scenery.name != "Backrooms" ? 0.4f * PlayOptions.Music : 0, Time.unscaledDeltaTime * 0.6f);
            float ease = 1 - Mathf.Exp(-4.5f * Time.unscaledDeltaTime);
            now = (Mathf.Lerp(now.height, goal.height, ease), Mathf.Lerp(now.distance, goal.distance, ease), Mathf.Lerp(now.side, goal.side, ease));

            // It spins on for a moment when you let go, and faces you again after a while.
            float since = Time.unscaledTime - touched;
            if (since > 0.02f) turnSpeed *= Mathf.Exp(-4 * Time.unscaledDeltaTime);
            if (since is > 0.02f and < BackToFront) turn = Mathf.DeltaAngle(0, turn + turnSpeed * Time.unscaledDeltaTime);
            if (since > BackToFront) turn = Mathf.LerpAngle(turn, 0, ease * 0.5f);
            table.localRotation = Quaternion.Euler(0, turn + 14, 0);

            // The camera floats a little, and follows the mouse.
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var wanted = mouse == null ? Vector2.zero : new Vector2(Mathf.Clamp01(mouse.position.x.ReadValue() / Screen.width) - 0.5f, Mathf.Clamp01(mouse.position.y.ReadValue() / Screen.height) - 0.5f);
            sway = Vector2.Lerp(sway, wanted, ease * 0.6f);
            float t = Time.unscaledTime;
            var focus = new Vector3(now.side * now.distance / 1.4f, now.height, 0);
            var place = focus + new Vector3(-sway.x * 0.5f + Mathf.Sin(t * 0.4f) * 0.03f, 0.1f + sway.y * 0.25f + Mathf.Sin(t * 0.55f) * 0.02f, now.distance);
            eyes.transform.SetLocalPositionAndRotation(place, Quaternion.LookRotation(focus - place));

            if (blade == null) return;
            var hold = Quaternion.LookRotation(table.TransformDirection(BladeWay), table.right) * Quaternion.Euler(0, -90, 0);
            weapon.transform.SetPositionAndRotation(cyborg.Palm - hold * Grip, hold);
        }
    }
}
