using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall.Backrooms
{
    /// <summary>You, in the Backrooms: a flashlight, breath for running, and feet that make noise.</summary>
    [RequireComponent(typeof(PlayerMovement), typeof(CharacterController))]
    public class PlayerBody : MonoBehaviour
    {
        const float BreathSeconds = 7, RestSeconds = 9, FullBattery = 150;

        [SerializeField] Light flashlight;
        [SerializeField] AudioSource sounds;
        [SerializeField] AudioClip click;
        [SerializeField] AudioClip[] footsteps;
        [SerializeField] InputAction lightKey = new("Flashlight", InputActionType.Button, "<Keyboard>/f");

        PlayerMovement movement;
        CharacterController body;
        float walked, brightness, safeUntil, adrenalineUntil;
        bool isTired, isFromMall;
        PlayerHealth health;
        RobotSpawner robots;
        Vector3 lastPlace;
        float lastTurn;

        public Transform Eyes => movement.Eyes;
        public bool IsMoving { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsFromMall => isFromMall;
        public bool IsCaught { get; set; }
        public bool LightIsOn { get; private set; }
        public bool IsSafe => Time.time < safeUntil || health != null && health.IsDead || robots != null && !robots.IsOn; // "Robots attack: OFF" counts here too
        /// <summary>Your health from the mall. Null for Mika.</summary>
        public PlayerHealth Health => health;
        /// <summary>From 0 to 1.</summary>
        public float Breath { get; private set; } = 1;
        public float Battery { get; private set; } = 1;
        /// <summary>How far away the nearest monster is. Close by the light gets weak, or you would only see a white shape.</summary>
        public float Nearest { get; set; } = 100;
        /// <summary>1 is normal. In the blackout mode the battery is empty sooner.</summary>
        public float BatteryUse { get; set; } = 1;

        /// <summary>Less in the chase, or nobody could run that far.</summary>
        public float BreathUse { get; set; } = 1;

        /// <summary>You tore yourself loose: for a moment you run faster and never get tired.</summary>
        public void Panic(float seconds) => adrenalineUntil = Time.time + seconds;

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            body = GetComponent<CharacterController>();
            if (flashlight != null) FindLight(); // else you come from the mall, see Bring
        }

        void FindLight()
        {
            brightness = flashlight.intensity;
            flashlight.enabled = false;
        }

        /// <summary>You come from the mall with your own body and all your things. Mika only lends you the flashlight.</summary>
        public static PlayerBody Bring(PlayerMovement you, PlayerBody mika)
        {
            var mine = you.gameObject.AddComponent<PlayerBody>();
            (mine.isFromMall, mine.flashlight, mine.click) = (true, mika.flashlight, mika.click);
            mine.flashlight.transform.SetParent(you.Eyes, false);
            mine.sounds = mine.flashlight.gameObject.AddComponent<AudioSource>();
            mine.sounds.playOnAwake = false;
            mine.FindLight();
            mika.gameObject.SetActive(false);
            mine.robots = FindAnyObjectByType<RobotSpawner>(FindObjectsInactive.Include); // they sleep now
            if (you.TryGetComponent<PlayerHealth>(out mine.health)) mine.health.CameBack += mine.StandUp;
            return mine;
        }

        // Knocked out down here you wake up down here, not in the mall.
        void StandUp() => Begin(lastPlace, lastTurn, 5);

        void OnDestroy()
        {
            if (!isFromMall) return;
            if (health != null) health.CameBack -= StandUp;
            if (flashlight != null) Destroy(flashlight.gameObject);
        }

        void OnEnable() => Keys.Follow(lightKey).Enable();
        void OnDisable() => lightKey.Disable();

        public void Begin(Vector3 place, float turn, float safeSeconds)
        {
            (lastPlace, lastTurn) = (place, turn);
            movement.enabled = true;
            movement.JumpTo(place);
            transform.rotation = Quaternion.Euler(0, turn, 0);
            safeUntil = Time.time + safeSeconds;
            (IsCaught, Breath, isTired) = (false, 1, false);
            movement.IsFrozen = false;
        }

        /// <summary>You lie on the floor and get up.</summary>
        public void WakeUp() => StartCoroutine(GetUp());

        System.Collections.IEnumerator GetUp()
        {
            movement.IsFrozen = true;
            yield return new WaitForSeconds(1.6f);
            movement.IsFrozen = false;
        }

        /// <summary>You can only watch.</summary>
        public void Freeze() => movement.enabled = false;

        public void Charge() => Battery = 1;

        /// <summary>Is this point on your screen?</summary>
        public bool CanSee(Vector3 place) => Vector3.Angle(Eyes.forward, place - Eyes.position) < 48;

        public void SetLight(bool on)
        {
            if (on && Battery <= 0) on = false;
            if (LightIsOn != on) sounds.PlayOneShot(click);
            flashlight.enabled = LightIsOn = on;
        }

        void Update()
        {
            if (Time.timeScale == 0 || movement.IsFrozen) return;
            if (lightKey.WasPressedThisFrame() && !movement.MouseIsFree) SetLight(!LightIsOn);
            UseBattery();

            Vector3 speed = body.velocity;
            speed.y = 0;
            float pace = speed.magnitude;
            IsMoving = pace > 0.5f;
            IsRunning = pace > 5 && movement.SprintFactor >= 1;
            if (isFromMall) return; // your own body has its own steps and gets tired in its own way
            Breathe();
            Step(pace);
        }

        void UseBattery()
        {
            if (!LightIsOn) return;
            Battery = Mathf.Max(0, Battery - Time.deltaTime * BatteryUse / FullBattery);
            if (Battery == 0) SetLight(false);
            // Right in front of a wall you would only see a white spot.
            float wall = Physics.Raycast(Eyes.position, Eyes.forward, out var hit, 5) ? Mathf.Lerp(0.12f, 1, (hit.distance - 0.6f) / 4.4f) : 1;
            // The last bit of the battery flickers.
            float weak = Battery < 0.15f && Mathf.PerlinNoise(Time.time * 14, 0) < 0.42f ? 0.15f : 1;
            flashlight.intensity = brightness * weak * Mathf.Lerp(0.55f, 1, Battery * 2) * Mathf.Min(wall, Mathf.Clamp(Nearest * Nearest / 36, 0.03f, 1));
        }

        void Breathe()
        {
            Breath = Mathf.Clamp01(Breath + Time.deltaTime * (IsRunning ? -BreathUse / BreathSeconds : 1 / RestSeconds));
            if (Breath == 0) isTired = true;
            else if (Breath > 0.35f) isTired = false;
            if (Time.time < adrenalineUntil) (isTired, Breath) = (false, Mathf.Max(Breath, 0.5f));
            movement.SprintFactor = isTired ? 0.64f : Time.time < adrenalineUntil ? 1.15f : 1; // tired: running is as slow as walking
        }

        void Step(float pace)
        {
            if (!body.isGrounded || pace < 0.5f) return;
            walked += pace * Time.deltaTime;
            if (walked < (IsRunning ? 2.3f : 1.8f)) return;
            walked = 0;
            sounds.pitch = Random.Range(0.85f, 1.1f);
            sounds.PlayOneShot(footsteps[Random.Range(0, footsteps.Length)], IsRunning ? 0.7f : 0.4f);
        }
    }
}
