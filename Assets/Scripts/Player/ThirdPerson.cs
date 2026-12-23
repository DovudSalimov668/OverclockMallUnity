using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    /// <summary>
    /// Press V to see yourself from behind. The camera moves back over the right shoulder, but never
    /// through a wall. Your character is a cyborg with the real weapon in its metal hand.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerWeapon))]
    public partial class ThirdPerson : MonoBehaviour
    {
        [SerializeField] Camera camera;
        [SerializeField, Tooltip("The weapon you see in first person")] MeshFilter hand;
        [SerializeField, Tooltip("The animated character")] GameObject body;
        [SerializeField, Tooltip("How high the model is before we change its size")] float modelHeight = 1;
        [SerializeField] InputAction switchKey = new("Change view", InputActionType.Button, "<Keyboard>/v");

        public float ModelHeight { set => modelHeight = value; }

        static readonly Vector3 Shoulder = new(0.5f, 0.12f, -2);
        // Where the hand holds the models.
        static readonly Vector3 GunGrip = new(-0.06f, 0.035f, 0), BladeGrip = new(-0.12f, 0.03f, 0);
        const float BodyHeight = 1.75f, AimSeconds = 1.2f, CameraRadius = 0.2f, FarAway = 80;

        static readonly Quaternion HomeTurn = Quaternion.Euler(0, 180, 0); // the model looks backward

        PlayerMovement movement;
        CharacterController controller;
        CyborgBody cyborg;
        PlayerWeapon weapon;
        MeshFilter bodyWeapon;
        Health health;
        float distance; // 0 = in your eyes, 1 = all the way back
        bool isBehind;

        public bool IsBehind
        {
            get => isBehind;
            set
            {
                isBehind = value;
                PlayerPrefs.SetInt("thirdPerson", value ? 1 : 0);
                if (body != null)
                {
                    body.SetActive(value || cyborg != null);
                    body.transform.SetLocalPositionAndRotation(Vector3.zero, HomeTurn);
                }
                if (cyborg != null) cyborg.ShowOnlyArms(!value);
                bodyWeapon.gameObject.SetActive(value);
                hand.GetComponent<MeshRenderer>().enabled = !value;
                if (value) return;
                camera.transform.localPosition = Vector3.zero;
                movement.Aim.localRotation = Quaternion.identity;
                distance = 0;
            }
        }

        void Start()
        {
            movement = GetComponent<PlayerMovement>();
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            bodyWeapon = new GameObject("Weapon In The Hand").AddComponent<MeshFilter>();
            bodyWeapon.transform.SetParent(transform, false);
            bodyWeapon.gameObject.AddComponent<MeshRenderer>().sharedMaterial = hand.GetComponent<MeshRenderer>().sharedMaterial;
            if (body != null)
            {
                cyborg = body.GetComponentInChildren<CyborgBody>();
                body.transform.localScale *= BodyHeight / modelHeight;
            }
            weapon = GetComponent<PlayerWeapon>();
            weapon.Fired += def =>
            {
                if (cyborg == null) return;
                if (!isBehind && def.mode == "melee")
                {
                    if (hand.sharedMesh == null) cyborg.Punch();
                    else cyborg.Slash();
                }
                else if (isBehind) cyborg.Attack(def.mode != "melee", hand.sharedMesh == null);
            };
            weapon.Muzzle = () => isBehind && bodyWeapon.sharedMesh != null
                ? bodyWeapon.transform.TransformPoint(new Vector3(bodyWeapon.sharedMesh.bounds.max.x, bodyWeapon.sharedMesh.bounds.center.y, 0)) : null;
            IsBehind = PlayerPrefs.GetInt("thirdPerson", 0) == 1;
        }

        void OnEnable() => switchKey.Enable();
        void OnDisable() => switchKey.Disable();

        // After every Update, so the player has already moved and turned.
        void LateUpdate()
        {
            if (Time.timeScale == 0) return;
            if (switchKey.WasPressedThisFrame() && !movement.MouseIsFree) IsBehind = !isBehind;
            if (!isBehind)
            {
                ShowArms();
                return;
            }
            MoveCamera();
            Animate();
            HoldWeapon();
        }

        void MoveCamera()
        {
            Transform eyes = movement.Eyes;
            Vector3 way = eyes.TransformVector(Shoulder);
            float free = 1;
            if (Physics.SphereCast(eyes.position, CameraRadius, way, out var wall, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && wall.collider != controller) free = wall.distance / way.magnitude;
            // Back at once when a wall comes, but slowly away again.
            distance = Mathf.Min(free, Mathf.MoveTowards(distance, 1, Time.deltaTime * 3));
            camera.transform.localPosition = Shoulder * distance;

            // The cross belongs to the camera. So first find what it points at, then let the eyes look there.
            Vector3 from = camera.transform.position + eyes.forward * (-Shoulder.z * distance + 0.4f);
            Vector3 goal = Physics.Raycast(from, eyes.forward, out var seen, FarAway, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? seen.point : from + eyes.forward * FarAway;
            movement.Aim.rotation = Quaternion.LookRotation(goal - eyes.position);
            // Pressed against a wall, the camera is inside your head: then you'd only see the inside of it.
            if (body != null && body.activeSelf != distance > 0.25f) body.SetActive(distance > 0.25f);
        }

        void Animate()
        {
            if (cyborg == null || !body.activeSelf) return;
            Vector3 speed = controller.velocity;
            float flat = new Vector2(speed.x, speed.z).magnitude;
            bool isBackward = Vector3.Dot(speed, transform.forward) < -0.1f;
            bool isFlying = !controller.isGrounded && (movement.IsFlying || Mathf.Abs(speed.y) > 2.5f);
            cyborg.Move(isBackward ? -flat : flat, isFlying, health.IsDead);
            if (health.IsDead) return;
            cyborg.Hold(hand.sharedMesh == null ? null : !HoldsBlade);
            float pitch = movement.Eyes.eulerAngles.x;
            cyborg.Lean((pitch > 180 ? pitch - 360 : pitch) * 0.75f, transform.right);
        }

        bool HoldsBlade => weapon.IsMelee;

        // Guns point where you aim. A blade follows the fist, so it swings with the arm.
        void HoldWeapon()
        {
            bodyWeapon.sharedMesh = (body == null || body.activeSelf) && !health.IsDead ? hand.sharedMesh : null;
            bodyWeapon.GetComponent<MeshRenderer>().sharedMaterial = hand.GetComponent<MeshRenderer>().sharedMaterial;
            if (bodyWeapon.sharedMesh == null) return;
            Vector3 palm = cyborg != null ? cyborg.Palm : transform.TransformPoint(0.4f, 1.2f, 0.4f);
            var turn = cyborg != null && HoldsBlade ? Quaternion.LookRotation(cyborg.FistUp, cyborg.FistForward) : movement.Aim.rotation;
            turn *= Quaternion.Euler(0, -90, 0); // the models point to the right
            bodyWeapon.transform.SetPositionAndRotation(palm - turn * (HoldsBlade ? BladeGrip : GunGrip), turn);
        }
    }
}
