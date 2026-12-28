using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace OverclockMall
{
    /// <summary>
    /// An implant in your spine. Press X: the world runs at a fifth of its speed, and you don't. It needs
    /// energy and then has to cool down.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerWeapon))]
    public class Sandevistan : MonoBehaviour
    {
        const float WorldSpeed = 0.2f, MySpeed = 1.35f, Seconds = 4.5f, CoolSeconds = 9, EnergyCost = 25, ExtraView = 14;

        [SerializeField] Volume look;
        [SerializeField] Camera eyes;
        [SerializeField] AudioSource sound, loop;
        [SerializeField] AudioClip start, stop, refuse;
        [SerializeField] Hud hud;
        [SerializeField] InputAction key = new("Sandevistan", InputActionType.Button, "<Keyboard>/x");

        PlayerMovement movement;
        PlayerWeapon weapon;
        Health health;
        float left, cooling, view;

        public bool IsOn => left > 0;
        /// <summary>While it runs: how much is left. While it cools: how far it is. 1 = ready.</summary>
        public float Charge => IsOn ? left / Seconds : 1 - cooling / CoolSeconds;
        public bool IsReady => !IsOn && cooling <= 0;
        public event Action<bool> Switched;

        void Awake() => (movement, weapon, health) = (GetComponent<PlayerMovement>(), GetComponent<PlayerWeapon>(), GetComponent<Health>());
        void OnEnable() => Keys.Follow(key).Enable();

        void OnDisable()
        {
            key.Disable();
            if (IsOn) Switch(false);
            look.weight = view = 0;
            eyes.ResetProjectionMatrix();
        }

        void Update()
        {
            if (Time.timeScale == 0)
            {
                if (IsOn) loop.volume = 0;
                return;
            }
            // Real seconds: the world is slow, but your own clock isn't.
            float time = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (key.WasPressedThisFrame() && !movement.MouseIsFree && !health.IsDead) Press();
            if (IsOn)
            {
                left -= time;
                if (left <= 0 || health.IsDead) Switch(false);
                else Time.timeScale = WorldSpeed; // the pause menu sets it back to 1
            }
            else cooling = Mathf.Max(0, cooling - time);

            look.weight = Mathf.MoveTowards(look.weight, IsOn ? Mathf.Clamp01(left * 3) : 0, time * 6);
            view = Mathf.Lerp(view, IsOn ? 1 : 0, 1 - Mathf.Exp(-9 * time));
            loop.volume = look.weight * 0.45f;
        }

        // The field of view belongs to the settings, so this only adds to it for the picture of this frame.
        void LateUpdate()
        {
            if (view < 0.01f) return;
            var matrix = Matrix4x4.Perspective(eyes.fieldOfView + ExtraView * view, eyes.aspect, eyes.nearClipPlane, eyes.farClipPlane);
            eyes.projectionMatrix = matrix;
            if (IsOn || view > 0.02f) return;
            view = 0;
            eyes.ResetProjectionMatrix();
        }

        public void Press()
        {
            if (IsOn) Switch(false);
            else if (cooling > 0 || !weapon.UseEnergy(EnergyCost))
            {
                sound.PlayOneShot(refuse, 0.4f);
                hud.ShowMessage(cooling > 0 ? $"Sandevistan cools down: {Mathf.CeilToInt(cooling)} s" : $"Sandevistan needs {EnergyCost} energy.");
            }
            else Switch(true);
        }

        void Switch(bool on)
        {
            // The part you didn't use makes the break shorter.
            if (on) left = Seconds;
            else (cooling, left) = (CoolSeconds * (1 - Mathf.Max(0, left) / Seconds * 0.7f), 0);
            Time.timeScale = on ? WorldSpeed : 1;
            movement.Hurry = on ? MySpeed / WorldSpeed : 1;
            if (on) loop.Play();
            else loop.Stop();
            sound.PlayOneShot(on ? start : stop, 0.7f);
            Switched?.Invoke(on);
        }
    }
}
