using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// The energy field around the workbench. It comes when you walk up to the table: robots can't see or hurt you
    /// inside. Three seconds after a fusion it goes out, and opening the table brings it back. An attack from the
    /// inside also switches it off, or you could fight without any danger.
    /// </summary>
    public class SafeField : MonoBehaviour
    {
        const float Radius = 3.6f, SecondsAfterFusion = 3, GrowSeconds = 0.45f;
        static readonly int Power = Shader.PropertyToID("_Power"), HitGlow = Shader.PropertyToID("_Hit");

        Workbench bench;
        FusionPanel panel;
        PlayerHealth player;
        PlayerWeapon weapon;
        RobotSpawner robots;
        Hud hud;
        Transform dome;
        Material material;
        bool isInside, isOn, wasOpen;
        float offAt = float.MaxValue, power, hit;

        void Start()
        {
            bench = GetComponent<Workbench>();
            panel = FindAnyObjectByType<FusionPanel>(FindObjectsInactive.Include);
            player = FindAnyObjectByType<PlayerHealth>();
            weapon = player.GetComponent<PlayerWeapon>();
            robots = FindAnyObjectByType<RobotSpawner>();
            hud = FindAnyObjectByType<Hud>();

            dome = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            dome.name = "Energy Field";
            Destroy(dome.GetComponent<Collider>()); // you walk through it
            var picture = dome.GetComponent<MeshRenderer>();
            material = picture.sharedMaterial = new Material(Resources.Load<Shader>("EnergyField"));
            (picture.shadowCastingMode, picture.receiveShadows) = (UnityEngine.Rendering.ShadowCastingMode.Off, false);
            dome.localScale = Vector3.one * (Radius * 2);
            dome.gameObject.SetActive(false);

            bench.Finished += OnFinished;
            weapon.Fired += OnFired;
            player.Blocked += OnBlocked;
        }

        // The mall sleeps while you are in another world. There is no field there.
        void OnDisable()
        {
            if (player != null) player.IsSafe = false;
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (player != null) player.Blocked -= OnBlocked;
            if (weapon != null) weapon.Fired -= OnFired;
        }

        void OnFinished(FusedItem item, bool tooHeavy)
        {
            if (!isOn) return;
            offAt = Time.time + SecondsAfterFusion;
        }

        void OnFired(WeaponDef used)
        {
            if (!isOn) return;
            isOn = false;
            hud.ShowMessage("You attacked. Open the workbench to get the energy field back.");
        }

        void OnBlocked() => hit = 1;

        void Update()
        {
            Vector3 way = player.transform.position - transform.position;
            bool inside = Mathf.Abs(way.y) < 2.5f && new Vector2(way.x, way.z).magnitude < Radius && !player.IsDead;
            if (inside && !isInside) SwitchOn();
            if (!inside) isOn = false;
            isInside = inside;

            bool open = panel.IsOpen;
            if (open && !wasOpen && inside) SwitchOn();
            wasOpen = open;
            if (isOn && Time.time >= offAt && !bench.IsFusing) isOn = false;

            player.IsSafe = isOn;
            if (isOn) PushOut();
            Show();
        }

        void SwitchOn() => (isOn, offAt) = (true, float.MaxValue);

        // Robots that are already at the table have to leave the field.
        void PushOut()
        {
            foreach (var robot in robots.Robots)
            {
                if (robot == null || !robot.isActiveAndEnabled) continue;
                Vector3 way = robot.transform.position - transform.position;
                if (Mathf.Abs(way.y) > 4) continue;
                way.y = 0;
                float least = Radius + 0.4f;
                if (way.magnitude < least) robot.Shove((way == Vector3.zero ? Vector3.forward : way.normalized) * Mathf.Min(least - way.magnitude, 7 * Time.deltaTime));
            }
        }

        void Show()
        {
            power = Mathf.MoveTowards(power, isOn ? 1 : 0, Time.deltaTime / GrowSeconds);
            hit = Mathf.MoveTowards(hit, 0, Time.deltaTime * 4);
            bool show = power > 0;
            if (dome.gameObject.activeSelf != show) dome.gameObject.SetActive(show);
            if (!show) return;
            if (isOn) dome.position = new Vector3(transform.position.x, player.transform.position.y, transform.position.z);
            material.SetFloat(Power, power);
            material.SetFloat(HitGlow, hit);
        }
    }
}
