using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>Opens boxes and doors: stand in front of one and hold E until the bar is full. It is loud.</summary>
    [RequireComponent(typeof(PlayerPickup), typeof(PlayerWeapon))]
    public class PlayerHands : MonoBehaviour
    {
        const float Range = 1.5f, SearchSeconds = 0.12f, OtherFloor = 1.6f, ViewAngle = 65;

        [SerializeField] PartSpawner parts;
        [SerializeField, Tooltip("Text and bar on the screen")] GameObject box;
        [SerializeField] RectTransform bar;
        [SerializeField] Text text;

        HoldTarget[] all;
        PlayerPickup player;
        PlayerMovement movement;
        PlayerHealth health;
        PlayerWeapon weapon;
        InputAction interact;
        HoldTarget near;
        float progress, nextSearch;
        bool canOpen;

        public event Action<HoldTarget> Opened;

        void Awake()
        {
            player = GetComponent<PlayerPickup>();
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<PlayerHealth>();
            weapon = GetComponent<PlayerWeapon>();
            interact = InputSystem.actions.FindAction("Player/Interact", true);
            box.SetActive(false);
        }

        void Start() => all = FindObjectsByType<HoldTarget>();

        void Update()
        {
            if (Time.deltaTime == 0) return; // the pause menu is open
            if (Time.time >= nextSearch) Search();

            // Things you can pick up come first, but not when you have already started.
            bool show = near != null && !near.IsOpen && !health.IsDead && !movement.MouseIsFree && (progress > 0 || parts.Target == null);
            if (box.activeSelf != show) box.SetActive(show);
            progress = show && canOpen && interact.IsPressed() ? progress + Time.deltaTime / near.Seconds : 0;
            if (!show) return;
            bar.localScale = new Vector3(Mathf.Clamp01(progress), 1, 1);
            if (progress >= 1) Open();
        }

        void Search()
        {
            nextSearch = Time.time + SearchSeconds;
            HoldTarget found = null;
            float best = Range;
            foreach (var target in all)
            {
                if (target.IsOpen || !target.gameObject.activeInHierarchy || Mathf.Abs(target.transform.position.y - transform.position.y - 1) > OtherFloor) continue;
                Vector3 way = target.Closest(transform.position + Vector3.up) - transform.position;
                way.y = 0;
                if (way.magnitude >= best || Vector3.Angle(transform.forward, way) > ViewAngle) continue;
                (found, best) = (target, way.magnitude);
            }
            if (found != near) progress = 0;
            near = found;
            if (near == null) return;
            canOpen = near.CanOpen(player.Backpack);
            string prompt = near.Prompt(player.Backpack);
            if (text.text != prompt) text.text = prompt;
        }

        void Open()
        {
            progress = 0;
            near.Open(player.Backpack);
            if (near.Sound != null) AudioSource.PlayClipAtPoint(near.Sound, near.transform.position, 0.8f);
            weapon.MakeNoise(near.transform.position, near.Noise);
            Opened?.Invoke(near);
            near = null;
        }
    }
}
