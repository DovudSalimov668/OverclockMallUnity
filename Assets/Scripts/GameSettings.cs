using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// What the player can change in the pause menu. Unity's PlayerPrefs remembers it for the
    /// next start. The limits come from the browser game's settings.ts.
    /// </summary>
    public class GameSettings : MonoBehaviour
    {
        [SerializeField] PlayerMovement movement;
        [SerializeField] Camera eyes;
        [SerializeField] RobotSpawner robots;
        [SerializeField] CreativeMode creative;

        float volume, sensitivity, viewAngle;

        /// <summary>From 0 (silent) to 1.</summary>
        public float Volume
        {
            get => volume;
            set => PlayOptions.SetMaster(volume = Save("volume", Mathf.Clamp01(value)));
        }

        /// <summary>1 is normal, 2 turns twice as fast.</summary>
        public float Sensitivity
        {
            get => sensitivity;
            set => movement.SensitivityFactor = sensitivity = Save("sensitivity", Mathf.Clamp(value, 0.2f, 3));
        }

        /// <summary>How much you see at once, in degrees from top to bottom.</summary>
        public float ViewAngle
        {
            get => viewAngle;
            set => eyes.fieldOfView = viewAngle = Save("viewAngle", Mathf.Clamp(value, 60, 100));
        }

        public bool HasRobots => robots != null;
        public bool HasCreative => creative != null;

        /// <summary>Switch the robots off to look around and try things in peace.</summary>
        public bool RobotsOn
        {
            get => robots != null && robots.IsOn;
            set
            {
                if (robots == null) return; // the Backrooms have other monsters
                robots.IsOn = value;
                PlayerPrefs.SetInt("robots", value ? 1 : 0);
            }
        }

        /// <summary>Everything is free and nothing hurts.</summary>
        public bool CreativeOn
        {
            get => creative != null && creative.IsOn;
            set
            {
                if (creative == null) return;
                creative.IsOn = value;
                PlayerPrefs.SetInt("creative", value ? 1 : 0);
            }
        }

        void Awake()
        {
            // The second number is used on the very first start, when nothing is saved yet.
            Volume = PlayerPrefs.GetFloat("volume", 0.8f);
            Sensitivity = PlayerPrefs.GetFloat("sensitivity", 1);
            ViewAngle = PlayerPrefs.GetFloat("viewAngle", 75);
            RobotsOn = PlayerPrefs.GetInt("robots", 1) == 1;
        }

        // Start, because the player's own scripts must be ready first.
        void Start() => CreativeOn = PlayerPrefs.GetInt("creative", 0) == 1;

        static float Save(string name, float value)
        {
            PlayerPrefs.SetFloat(name, value);
            return value;
        }
    }
}
