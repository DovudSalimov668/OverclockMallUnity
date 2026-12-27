using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// To try everything out: nothing hurts you, energy and gadgets never run out, you can carry
    /// anything, and you can fly. The window with all items is CreativePanel.cs.
    /// </summary>
    [RequireComponent(typeof(PlayerHealth), typeof(PlayerWeapon), typeof(PlayerGadget))]
    public class CreativeMode : MonoBehaviour
    {
        [SerializeField, Tooltip("Shown while the mode is on")] GameObject sign;

        const float SignSeconds = 9;
        bool isOn;
        float hideSignAt;

        public bool IsOn
        {
            get => isOn;
            set
            {
                isOn = value;
                GetComponent<PlayerHealth>().CantBeHurt = value;
                GetComponent<PlayerMovement>().CanFly = value;
                GetComponent<PlayerPickup>().Backpack.HasNoLimit = value;
                GetComponent<PlayerGadget>().IsAlwaysReady = value;
                sign.SetActive(value);
                hideSignAt = Time.time + SignSeconds;
            }
        }

        void Update()
        {
            if (!isOn) return;
            // By then you know the keys. They are in the pause menu too.
            if (sign.activeSelf && (Time.time > hideSignAt || GetComponent<PlayerMovement>().MouseIsFree)) sign.SetActive(false); // not across an open window
            var weapon = GetComponent<PlayerWeapon>();
            weapon.AddEnergy(weapon.MaxEnergy);
            weapon.ClearHeat();
        }
    }
}
