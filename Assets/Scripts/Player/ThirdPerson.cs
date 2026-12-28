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
        public Camera Camera => camera;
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
        SwordLight light;
        PlayerWeapon weapon;
        MeshFilter bodyWeapon;
        Health health;
        float distance; // 0 = in your eyes, 1 = all the way back
        bool isBehind, wasGrounded = true;
        float fell, lastYaw, poseHeight, airTime;
        Quaternion rollTurn = Quaternion.identity;

        public bool IsBehind
        {
            get => isBehind;
            set => View = value ? LastView : CameraView.Eyes;
        }

        void Switch(bool value)
        {
            isBehind = value;
            BaseTurn = Quaternion.identity;
            PlayerPrefs.SetInt("thirdPerson", value ? 1 : 0);
            if (body != null)
            {
                body.SetActive(value || cyborg != null);
                body.transform.SetLocalPositionAndRotation(Vector3.zero, HomeTurn);
            }
            if (cyborg != null)
            {
                cyborg.ShowOnlyArms(!value);
                cyborg.Straighten();
            }
            bodyWeapon.gameObject.SetActive(value);
            hand.GetComponent<MeshRenderer>().enabled = !value;
            if (value) return;
            camera.transform.localPosition = Vector3.zero;
            movement.Aim.localRotation = Quaternion.identity;
            distance = 0;
        }

        void Start()
        {
            movement = GetComponent<PlayerMovement>();
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            light = GetComponent<SwordLight>();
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
                bool isEmpty = hand.sharedMesh == null;
                if (def.mode == "melee" && !isEmpty) cyborg.Slice(weapon.SecondsPerAttack, isBehind, weapon.IsHeavy);
                else if (isEmpty) cyborg.Punch(isBehind);
                else if (isBehind) cyborg.Attack(def.mode != "melee");
            };
            health.Hurt += (amount, from) =>
            {
                if (cyborg == null || !isBehind || amount <= 0) return;
                cyborg.TakeHit(from, amount, transform);
                cyborg.Play(amount > 15 ? "Hit_Head" : "Hit_Chest", 0.35f);
            };
            GetComponent<PlayerPickup>().PickedUp += _ => { if (cyborg != null && isBehind) cyborg.Play("PickUp_Table", 0.55f); };
            GetComponent<PlayerGadget>().Used += _ => { if (cyborg != null && isBehind) cyborg.Play("Spell_Simple_Shoot", 0.45f); };
            weapon.Cooled += () => { if (cyborg != null && isBehind && !HoldsBlade) cyborg.Play("Pistol_Reload", 1.1f); };
            movement.Rolled += way =>
            {
                if (cyborg == null || !isBehind) return;
                rollTurn = Quaternion.Inverse(transform.rotation) * Quaternion.LookRotation(way);
                cyborg.Play("Roll", 0.66f, 0.06f);
            };
            weapon.HitTarget += _ => { if (cyborg != null && HoldsBlade) cyborg.StopBlade(0.05f); };
            weapon.Muzzle = () => isBehind && bodyWeapon.sharedMesh != null
                ? bodyWeapon.transform.TransformPoint(new Vector3(bodyWeapon.sharedMesh.bounds.max.x, bodyWeapon.sharedMesh.bounds.center.y, 0)) : null;
            IsBehind = PlayerPrefs.GetInt("thirdPerson", 0) == 1;
        }

        void OnEnable() => Keys.Follow(switchKey).Enable();
        void OnDisable() => switchKey.Disable();

        // After every Update, so the player has already moved and turned.
        void LateUpdate()
        {
            if (Time.timeScale == 0) return;
            if (cyborg != null) (cyborg.Hurry, cyborg.IsSamurai) = (movement.Hurry, weapon.IsMelee && weapon.Item.Def.model.shape is "katana" or "saber");
            if (switchKey.WasPressedThisFrame() && !movement.MouseIsFree) NextView(Keyboard.current?.shiftKey.isPressed == true ? -1 : 1);
            if (!isBehind)
            {
                ShowArms();
                return;
            }
            if (HasCross) MoveCamera();
            else MoveFreeCamera();
            Animate();
            HoldWeapon();
        }

        void MoveCamera()
        {
            Transform eyes = movement.Eyes;
            Vector3 shoulder = ShoulderOf, way = eyes.TransformVector(shoulder);
            float free = 1;
            if (Physics.SphereCast(eyes.position, CameraRadius, way, out var wall, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && wall.collider != controller) free = wall.distance / way.magnitude;
            // Back at once when a wall comes, but slowly away again.
            distance = Mathf.Min(free, Mathf.MoveTowards(distance, 1, Time.deltaTime * 3));
            camera.transform.localPosition = shoulder * distance;

            // The cross belongs to the camera. So first find what it points at, then let the eyes look there.
            Vector3 from = camera.transform.position + eyes.forward * (-shoulder.z * distance + 0.4f);
            Vector3 goal = Physics.Raycast(from, eyes.forward, out var seen, FarAway, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? seen.point : from + eyes.forward * FarAway;
            movement.Aim.rotation = Quaternion.LookRotation(goal - eyes.position);
            // Pressed against a wall, the camera is inside your head: then you'd only see the inside of it.
            if (body != null && body.activeSelf != ShowsBody(0.25f)) body.SetActive(ShowsBody(0.25f));
        }

        void Animate()
        {
            if (cyborg == null || !body.activeSelf) return;
            Vector3 speed = controller.velocity / movement.Hurry;
            float flat = new Vector2(speed.x, speed.z).magnitude;
            bool isBackward = Vector3.Dot(speed, transform.forward) < -0.1f;
            var stance = movement.Stance;
            float lift = 0;
            if (stance.Now != Stance.Stand && !health.IsDead && !movement.IsRolling)
            {
                bool isCrouching = stance.Now == Stance.Crouch;
                float pace = isCrouching ? cyborg.TurnHips(transform.InverseTransformDirection(speed), transform.eulerAngles.y) : isBackward ? -flat : flat;
                lift = cyborg.Show(stance.Now, pace, stance.SeatHeight);
                poseHeight = Mathf.MoveTowards(poseHeight, lift, Time.deltaTime * 3);
                body.transform.SetLocalPositionAndRotation(Vector3.up * poseHeight, HomeTurn);
                if (Vehicle != null) body.transform.rotation = Vehicle.transform.rotation * HomeTurn;
                cyborg.Straighten();
                if (!isCrouching)
                {
                    cyborg.ForgetHips();
                    return;
                }
                body.transform.localRotation = HomeTurn * Quaternion.Euler(0, cyborg.HipTurn, 0);
                cyborg.TurnChest(transform.up, 0.55f);
                cyborg.ShowJolt(transform);
                cyborg.PlantFeet(transform.position.y - controller.skinWidth, controller.isGrounded);
                return;
            }
            poseHeight = Mathf.MoveTowards(poseHeight, 0, Time.deltaTime * 3);
            body.transform.localPosition = Vector3.up * poseHeight;
            bool grounded = controller.isGrounded;
            if (wasGrounded && !grounded && speed.y > 2) cyborg.Play("Jump_Start", 0.4f, 0.3f);
            bool lands = !wasGrounded && grounded, isRecorded = fell > 4 && flat < 3;
            if (lands && fell > 2.5f) cyborg.TakeLanding(fell, isRecorded);
            if (lands && isRecorded) cyborg.Play("Jump_Land", 0.55f, 0.1f);
            else if (grounded && flat > 3 && !movement.IsRolling) cyborg.StopWhole(); // you run on, so no landing pose
            (wasGrounded, fell) = (grounded, grounded ? 0 : -speed.y);
            // A step down is not a jump, but in a real jump the legs must not start to run at the highest point.
            airTime = grounded ? 0 : airTime + Time.deltaTime * movement.Hurry;
            bool isFlying = !grounded && (movement.IsFlying || airTime > 0.15f || speed.y > 2.5f);
            float legs = cyborg.TurnHips(transform.InverseTransformDirection(speed), transform.eulerAngles.y);
            cyborg.Move(legs, isFlying, health.IsDead);
            body.transform.localRotation = HomeTurn * (movement.IsRolling ? rollTurn : Quaternion.Euler(0, cyborg.HipTurn, 0));
            if (health.IsDead || movement.IsRolling || cyborg.IsBusy && grounded)
            {
                cyborg.Hold(null);
                cyborg.Straighten();
                if (health.IsDead || movement.IsRolling) return;
                cyborg.ShowJolt(transform); // a landing: the weight also goes into the back and the knees
                cyborg.PlantFeet(transform.position.y - controller.skinWidth, true);
                return;
            }
            float yaw = transform.eulerAngles.y;
            cyborg.Sway(new Vector3(speed.x, 0, speed.z), Mathf.DeltaAngle(lastYaw, yaw) / Mathf.Max(1e-4f, Time.deltaTime * movement.Hurry), transform);
            lastYaw = yaw;
            bool isFencing = hand.sharedMesh != null && HoldsBlade;
            cyborg.Hold(hand.sharedMesh == null || isFencing ? null : true);
            cyborg.TurnChest(transform.up, hand.sharedMesh == null ? 0.55f : 1);
            float pitch = movement.Eyes.eulerAngles.x;
            cyborg.AimBlow(transform.up);
            cyborg.Lean((pitch > 180 ? pitch - 360 : pitch) * 0.75f, transform.right);
            cyborg.ShowJolt(transform);
            cyborg.Footwork(transform, flat, grounded);
            cyborg.PlantFeet(transform.position.y - controller.skinWidth, grounded);
            if (!isFencing) return;
            cyborg.FenceBehind(movement.Eyes, controller.isGrounded ? flat : 0, weapon.NeedsBothHands, transform.up);
        }

        bool HoldsBlade => weapon.IsMelee;

        // Where the right hand holds a blade. On a short handle it goes up a little, so the left hand below it also has room.
        Vector3 HandlePoint(Mesh mesh) => weapon.NeedsBothHands && !cyborg.IsSamurai
            ? new(Mathf.Max(BladeGrip.x, mesh.bounds.min.x + 0.14f), BladeGrip.y, 0) : BladeGrip;

        // Guns point where you aim. A blade follows the fist, so it swings with the arm.
        void HoldWeapon()
        {
            bodyWeapon.sharedMesh = (body == null || body.activeSelf) && !health.IsDead ? hand.sharedMesh : null;
            bodyWeapon.GetComponent<MeshRenderer>().sharedMaterial = hand.GetComponent<MeshRenderer>().sharedMaterial;
            if (light != null && (bodyWeapon.sharedMesh == null || !HoldsBlade || cyborg == null)) light.Hide();
            if (bodyWeapon.sharedMesh == null) return;
            Vector3 palm = cyborg != null ? cyborg.Palm : transform.TransformPoint(0.4f, 1.2f, 0.4f);
            var turn = cyborg != null && HoldsBlade ? Quaternion.LookRotation(cyborg.FistUp, cyborg.FistForward) : movement.Aim.rotation;
            turn *= Quaternion.Euler(0, -90, 0); // the models point to the right
            bodyWeapon.transform.SetPositionAndRotation(palm - turn * (HoldsBlade ? HandlePoint(bodyWeapon.sharedMesh) : GunGrip), turn);
            if (light != null && HoldsBlade && cyborg != null) light.Show(bodyWeapon.transform, bodyWeapon.sharedMesh, cyborg.IsCutting, movement.Hurry);
        }
    }
}
