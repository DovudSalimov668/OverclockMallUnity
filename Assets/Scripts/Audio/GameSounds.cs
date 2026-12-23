using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// Plays a sound when something happens. It only listens to the other scripts, and none of
    /// them know about it. So the game also works without sounds.
    /// </summary>
    public class GameSounds : MonoBehaviour
    {
        [Header("What it listens to")]
        [SerializeField] PlayerPickup player;
        [SerializeField] PlayerMovement movement;
        [SerializeField] Workbench bench;
        [SerializeField, Tooltip("Every button below this object clicks")] Transform screen;

        [Header("Loudspeakers")]
        [SerializeField, Tooltip("Always sounds the same")] AudioSource effects;
        [SerializeField, Tooltip("Sounds higher for rare things")] AudioSource tones;
        [SerializeField, Tooltip("Stands on the workbench and hums while it works")] AudioSource hum;

        [Header("Sounds")]
        [SerializeField] AudioClip[] drops;
        [SerializeField] AudioClip click, open, close, pickUp, tooHeavy, fusionStart, fusionDone, cancelled, takenApart;
        [SerializeField, Range(0, 1)] float volume = 0.5f, humVolume = 0.35f;

        bool windowWasOpen;

        void Start()
        {
            effects.ignoreListenerPause = true; // the buttons of the pause menu click too
            player.PickedUp += item => PlayTone(pickUp, item.Tier);
            player.Dropped += _ => Play(drops.Length == 0 ? null : drops[Random.Range(0, drops.Length)]);
            player.TooHeavy += _ => Play(tooHeavy);
            bench.Started += () => Play(fusionStart);
            bench.Finished += (item, _) => PlayTone(fusionDone, item.Tier);
            bench.Cancelled += _ => Play(cancelled);
            bench.TakenApart += (_, _, _) => Play(takenApart);
            bench.Rerolled += (item, _) => PlayTone(fusionDone, item.Tier);

            // "true" also finds buttons in windows that are closed right now.
            foreach (var button in screen.GetComponentsInChildren<Button>(true)) button.onClick.AddListener(() => Play(click));
            foreach (var list in screen.GetComponentsInChildren<ItemList>(true)) list.Clicked += _ => Play(click);
        }

        void Update()
        {
            bool windowIsOpen = movement.MouseIsFree;
            if (windowIsOpen != windowWasOpen) Play(windowIsOpen ? open : close);
            windowWasOpen = windowIsOpen;

            // The hum fades in and gets higher, the closer the fusion is to the end.
            float target = bench.IsFusing ? humVolume : 0;
            if (hum.volume == target && target == 0) return;
            hum.volume = Mathf.MoveTowards(hum.volume, target, 1.5f * Time.deltaTime);
            if (bench.IsFusing) hum.pitch = Mathf.Lerp(0.7f, 1.6f, bench.Progress);
            if (hum.volume > 0 && !hum.isPlaying && hum.clip != null) hum.Play();
            else if (hum.volume == 0) hum.Stop();
        }

        void Play(AudioClip clip)
        {
            if (clip != null) effects.PlayOneShot(clip, volume);
        }

        // Two half tones higher for every step of rarity.
        void PlayTone(AudioClip clip, int tier)
        {
            if (clip == null) return;
            tones.pitch = Mathf.Pow(2, (tier - 1) * 2 / 12f);
            tones.PlayOneShot(clip, volume);
        }
    }
}
