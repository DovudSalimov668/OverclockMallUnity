using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Recordings of real things (CC0), mixed for this game. Without them the older sounds by Kenney play, and without those the game is silent.
    public static partial class StoreSceneBuilder
    {
        const string SoundFolder = "Assets/ThirdParty/Kenney/Sounds";

        static void BuildSounds(PlayerPickup player, PlayerMovement movement, Workbench bench, Hud hud)
        {
            var steps = player.gameObject.AddComponent<Footsteps>();
            Set(steps, "source", Loudspeaker("Feet", player.transform));
            Set(steps, "clips", Reals("step_", Clips("footstep")));

            var sounds = new GameObject("Sounds").AddComponent<GameSounds>();
            Set(sounds, "player", player);
            Set(sounds, "movement", movement);
            Set(sounds, "bench", bench);
            Set(sounds, "screen", hud.transform);
            Set(sounds, "effects", Loudspeaker("Effects", sounds.transform));
            Set(sounds, "tones", Loudspeaker("Tones", sounds.transform));

            var hum = Loudspeaker("Hum", bench.transform);
            hum.transform.position = bench.transform.position + Vector3.up;
            hum.clip = Real("bench_loop", Clip("engineCircular_002"));
            hum.loop = true;
            hum.volume = 0;
            hum.spatialBlend = 1; // you hear where it comes from, and less of it when you walk away
            hum.minDistance = 1.5f;
            hum.maxDistance = 15;
            Set(sounds, "hum", hum);

            Set(sounds, "drops", Reals("drop_", Clips("drop")));
            Set(sounds, "click", Real("ui_click", Clip("click_001")));
            Set(sounds, "open", Real("ui_open", Clip("open_002")));
            Set(sounds, "close", Real("ui_close", Clip("close_002")));
            Set(sounds, "pickUp", Real("pick_up", Clip("confirmation_001")));
            Set(sounds, "tooHeavy", Real("too_heavy", Clip("error_004")));
            Set(sounds, "fusionStart", Real("power_up", Clip("forceField_000")));
            Set(sounds, "fusionDone", Real("bench_done", Clip("confirmation_002")));
            Set(sounds, "cancelled", Real("power_down", Clip("error_006")));
            Set(sounds, "takenApart", Real("take_apart", Clip("impactMetal_003")));
        }

        static void BuildCombatSounds(GameObject player, RobotSpawner robots)
        {
            var sounds = new GameObject("Combat Sounds").AddComponent<CombatSounds>();
            Set(sounds, "weapon", player.GetComponent<PlayerWeapon>());
            Set(sounds, "player", player.GetComponent<PlayerHealth>());
            Set(sounds, "gadget", player.GetComponent<PlayerGadget>());
            Set(sounds, "robots", robots);

            var speakers = new List<AudioSource>();
            for (int i = 0; i < 10; i++)
            {
                var speaker = Loudspeaker("Speaker " + i, sounds.transform);
                speaker.minDistance = 3;
                speaker.maxDistance = 40;
                speakers.Add(speaker);
            }
            Set(sounds, "speakers", speakers.ToArray());

            // The names are from combat.json.
            var list = new SerializedObject(sounds);
            var weapons = list.FindProperty("weapons");
            void Weapon(string name, string clip, float pitch, float volume)
            {
                var entry = weapons.GetArrayElementAtIndex(weapons.arraySize++);
                entry.FindPropertyRelative("name").stringValue = name;
                var real = System.IO.File.Exists($"{OwnSounds}{name}_0.ogg") ? Enumerable.Range(0, 3).Select(n => Own($"{name}_{n}")).ToArray() : Reals($"weapon_{name}_", new AudioClip[0]);
                bool isReal = real.Length > 0;
                var clips = entry.FindPropertyRelative("clips");
                var chosen = isReal ? real : Clips(clip);
                clips.arraySize = chosen.Length;
                for (int i = 0; i < chosen.Length; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = chosen[i];
                // The recordings already have the right pitch.
                entry.FindPropertyRelative("pitch").floatValue = isReal ? 1 : pitch;
                entry.FindPropertyRelative("volume").floatValue = isReal ? Mathf.Min(0.75f, volume * 1.5f) : volume;
            }
            Weapon("laser", "laserSmall_000", 1, 0.35f);
            Weapon("pistol", "laserSmall_000", 1.2f, 0.5f);
            Weapon("tick", "laserSmall_002", 1.4f, 0.45f);
            Weapon("slash", "laserRetro_004", 1, 0.45f);
            Weapon("saber", "laserLarge_003", 1, 0.45f);
            Weapon("star", "thrusterFire_001", 1, 0.4f);
            Weapon("zap", "laserRetro_001", 1.1f, 0.5f);
            Weapon("rail", "laserLarge_000", 0.9f, 0.5f);
            Weapon("hum", "laserLarge_003", 1.1f, 0.4f);
            Weapon("boom", "explosionCrunch_002", 1.5f, 0.5f);
            Weapon("thump", "explosionCrunch_002", 2, 0.4f);
            Weapon("clack", "impactMetal_002", 1.3f, 0.4f);
            Weapon("twang", "laserRetro_004", 1.6f, 0.35f);
            Weapon("whip", "laserRetro_004", 0.9f, 0.5f);
            Weapon("whoosh", "thrusterFire_001", 2.2f, 0.35f);
            Weapon("thud", "thrusterFire_001", 2.8f, 0.3f);
            list.ApplyModifiedPropertiesWithoutUndo();

            Set(sounds, "hits", Reals("metal_hit_", Clips("impactMetal_000")));
            Set(sounds, "robotHits", Reals("body_hit_", Clips("impactMetal_002")));
            Set(sounds, "breaks", Reals("robot_breaks_", Clips("explosionCrunch_000")));
            Set(sounds, "hurt", Real("hurt", Clip("impactMetal_002")));
            Set(sounds, "knockedOut", Real("knocked_out", Clip("lowFrequency_explosion_000")));
            Set(sounds, "back", Real("power_up", Clip("forceField_000")));
            Set(sounds, "overheated", Real("overheated", Clip("error_006")));
            Set(sounds, "empty", Real("empty", Clip("error_004")));
            Set(sounds, "alarm", Real("robot_alarm", Clip("laserRetro_004")));
            Set(sounds, "attack", Real("robot_shot", Clip("laserSmall_002")));
            Set(sounds, "windup", Real("mech_windup", Clip("thrusterFire_001")));
            Set(sounds, "crash", Real("crash", Clip("explosionCrunch_000")));
            Set(sounds, "useGadget", Real("gadget", Clip("forceField_000")));
            Set(sounds, "food", player.GetComponent<PlayerFood>());
            Set(sounds, "makers", player.GetComponent<PlayerMakers>());
            Set(sounds, "special", player.GetComponent<PlayerEffects>());
            Set(sounds, "eat", Real("eat", File("Workshop/metal_open_01.ogg")));
            Set(sounds, "eaten", Real("eaten", Clip("confirmation_001")));
            Set(sounds, "made", Real("bench_done", Clip("jingles_PIZZA10")));
            Set(sounds, "jingle", Clip("jingles_NES03"));
            Set(sounds, "bossPhase", Real("boss_phase", Clip("jingles_HIT12")));
            Set(sounds, "bossDown", Real("explosion", Clip("jingles_STEEL07")));
            Set(sounds, "found", Voices("TargetAcquired", "TargetFound", "GetOverHere"));
            Set(sounds, "lost", Voices("TargetLost", "WhereDidYouGo"));
            Set(sounds, "hurtVoice", Voices("ThatHurt", "BackupRequested"));
        }

        // Steps, rotors and motors of the robots around you.
        static void BuildRobotNoise(Transform player, RobotSpawner robots)
        {
            var noise = new GameObject("Robot Noise").AddComponent<RobotNoise>();
            Set(noise, "robots", robots);
            Set(noise, "player", player);
            var speakers = new List<AudioSource>();
            for (int i = 0; i < 6; i++)
            {
                var speaker = Loudspeaker("Robot " + i, noise.transform);
                (speaker.spatialBlend, speaker.minDistance, speaker.maxDistance, speaker.rolloffMode) = (1, 2, 24, AudioRolloffMode.Linear);
                (speaker.dopplerLevel, speaker.priority) = (0.3f, 160);
                speakers.Add(speaker);
            }
            Set(noise, "speakers", speakers.ToArray());
            Set(noise, "rotor", Real("drone_loop", null));
            Set(noise, "motor", Real("vacuum_loop", null));
            Set(noise, "steps", Reals("robot_step_", new AudioClip[0]));
            Set(noise, "heavySteps", Reals("mech_step_", new AudioClip[0]));
        }

        static void BuildMusic(Transform player, RobotSpawner robots)
        {
            var music = new GameObject("Music").AddComponent<MallMusic>();
            void Piece(string field, string file)
            {
                var source = Loudspeaker(field, music.transform);
                source.clip = File(file);
                (source.loop, source.volume, source.priority) = (true, 0, 0);
                Set(music, field, source);
            }
            Piece("mall", "Music/space_city_bpm115.ogg");
            Piece("basement", "Music/lost_in_the_snow_wave.ogg");
            Piece("fight", "Music/synthwavehouse.ogg");
            Piece("mallAir", "Recorded/mall_air.ogg");
            Piece("basementAir", "Recorded/basement_air.ogg");
            Set(music, "player", player);
            Set(music, "robots", robots);
        }

        static AudioClip File(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ThirdParty/" + path);

        /// <summary>A recording, or the older sound when the recordings are not there.</summary>
        static AudioClip Real(string name, AudioClip old)
        {
            var clip = File($"Recorded/{name}.ogg");
            return clip != null ? clip : old;
        }

        // robot_step_0, robot_step_1 and so on.
        static AudioClip[] Reals(string start, AudioClip[] old)
        {
            var clips = new List<AudioClip>();
            while (File($"Recorded/{start}{clips.Count}.ogg") is { } clip) clips.Add(clip);
            return clips.Count > 0 ? clips.ToArray() : old;
        }

        static AudioClip[] Voices(params string[] names) => names.Select(n => File($"Voices/{n}.wav")).Where(c => c != null).ToArray();

        static AudioSource Loudspeaker(string name, Transform parent)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.playOnAwake = false;
            return source;
        }

        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundFolder}/{name}.ogg");

        // All sounds whose name starts with this.
        static AudioClip[] Clips(string start)
        {
            if (!AssetDatabase.IsValidFolder(SoundFolder)) return new AudioClip[0];
            return AssetDatabase.FindAssets("t:AudioClip", new[] { SoundFolder })
                .Select(id => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(id)))
                .Where(clip => clip.name.StartsWith(start)).OrderBy(clip => clip.name).ToArray();
        }
    }
}
