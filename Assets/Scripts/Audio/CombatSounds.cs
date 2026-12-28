using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>The sounds of the fights. Like GameSounds, it only listens.</summary>
    public class CombatSounds : MonoBehaviour
    {
        /// <summary>A name from combat.json, "laser" for example, and how it sounds.</summary>
        [Serializable]
        public class WeaponSound
        {
            public string name;
            [Tooltip("One of them is picked for every shot")] public AudioClip[] clips;
            public float pitch = 1, volume = 0.4f;
        }

        [SerializeField] PlayerWeapon weapon;
        [SerializeField] PlayerHealth player;
        [SerializeField] PlayerGadget gadget;
        [SerializeField] RobotSpawner robots;
        [SerializeField, Tooltip("Shots can sound at the same time, so there are a few loudspeakers")] List<AudioSource> speakers;
        [SerializeField] List<WeaponSound> weapons;
        [SerializeField] AudioClip hurt, knockedOut, back, overheated, empty, alarm, attack, windup, crash, useGadget, eat, eaten, made, jingle, bossPhase, bossDown;
        [SerializeField] AudioClip[] hits, robotHits, breaks;
        [SerializeField, Tooltip("What the big robots say")] AudioClip[] found, lost, hurtVoice;
        [SerializeField] PlayerFood food;
        [SerializeField] PlayerMakers makers;
        [SerializeField] PlayerEffects special;

        int next;

        void Start()
        {
            weapon.Fired += def =>
            {
                var sound = weapons.Find(w => w.name == def.sound);
                if (sound != null) Play(Any(sound.clips), transform.position, sound.pitch, sound.volume, false);
            };
            var body = weapon.GetComponentInChildren<CyborgBody>(true);
            var draw = Resources.Load<AudioClip>("Sounds/katana_draw");
            if (body != null) body.Drawn += () => { if (weapon.Item.Def.model.shape == "katana") Play(draw, transform.position, 1, 0.6f, false); };
            weapon.HitTarget += last => Play(Any(hits), transform.position, last ? 0.8f : 1.15f, last ? 0.4f : 0.22f, false);
            weapon.Overheated += () => Play(overheated, transform.position, 1, 0.5f, false);
            weapon.Empty += () => Play(empty, transform.position, 1, 0.3f, false);
            player.Hurt += (amount, _) => { if (amount > 1) Play(hurt, transform.position, 0.95f, 0.5f, false); }; // not for every bit of fire
            player.KnockedOut += () => Play(knockedOut, transform.position, 1, 0.7f, false);
            player.CameBack += () => Play(back, transform.position, 0.8f, 0.5f, false);
            gadget.Used += _ => Play(useGadget, transform.position, 1, 0.45f, false);

            gadget.Exploded += place => Play(bossDown, place, 1.1f, 0.9f, true); // the recorded explosion

            food.Started += _ => Play(eat, transform.position, 1, 0.5f, false);
            food.Finished += _ => Play(eaten, transform.position, 1, 0.35f, false);
            makers.Made += _ => Play(made, transform.position, 1, 0.3f, false);
            special.Jingle += () => Play(jingle, transform.position, 1, 0.6f, false);

            // These come from the place where they happen.
            robots.BossPhase += boss =>
            {
                Play(bossPhase, boss.transform.position, 0.8f, 0.7f, false);
                Say(hurtVoice, boss);
            };
            robots.Broken += robot => { if (robot is Boss) Play(bossDown, transform.position, 1, 0.7f, false); };
            robots.Alarmed += robot => Say(found, robot);
            robots.Calmed += robot => Say(lost, robot);
            robots.Broken += robot => Play(Any(breaks), robot.transform.position, robot is Mech ? 0.7f : 1, 0.9f, true);
            robots.Alarmed += robot => Play(alarm, robot.transform.position, robot is Mech ? 0.5f : robot is Drone ? 1.3f : 1, 0.5f, true);
            robots.AttackedPlayer += robot => Play(robot is Drone ? attack : Any(robotHits), robot.transform.position, robot is Mech ? 0.7f : 1, 0.7f, true);
            robots.Fired += robot => Play(attack, robot.transform.position, robot is Boss ? 0.75f : 0.95f, 0.5f, true);
            robots.Exploded += place => Play(crash, place, 1.25f, 0.7f, true);
            robots.MechWindup += mech => Play(windup, mech.transform.position, 1, 0.8f, true);
            robots.MechCrash += mech => Play(crash, mech.transform.position, 1, 0.8f, true);
        }

        // Only machines with a voice: Terminators and vacuums don't talk.
        void Say(AudioClip[] words, Robot robot)
        {
            if (words.Length == 0 || robot is not (Mech or Drone)) return;
            Play(words[UnityEngine.Random.Range(0, words.Length)], robot.transform.position + Vector3.up * 2, robot is Drone ? 1.35f : robot is Boss ? 0.7f : 0.85f, 0.8f, true);
        }

        static AudioClip Any(AudioClip[] clips) => clips.Length == 0 ? null : clips[UnityEngine.Random.Range(0, clips.Length)];

        // Uses the loudspeakers one after the other.
        void Play(AudioClip clip, Vector3 place, float pitch, float volume, bool inTheWorld)
        {
            if (clip == null || speakers.Count == 0) return;
            var speaker = speakers[next++ % speakers.Count];
            speaker.transform.position = place;
            speaker.spatialBlend = inTheWorld ? 1 : 0;
            speaker.clip = clip;
            speaker.volume = volume;
            speaker.pitch = pitch * UnityEngine.Random.Range(0.95f, 1.05f); // never quite the same
            speaker.Play();
        }
    }
}
