using System.Linq;
using OverclockMall.Backrooms;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The parts of the Backrooms that you can't see before you press Play.
    public static partial class StoreSceneBuilder
    {
        static LevelMaker BuildLevelMaker()
        {
            var level = new GameObject("Level Maker").AddComponent<LevelMaker>();
            Set(level, "metal", materials.Metal);
            Set(level, "dark", materials.PlasticDark);
            Set(level, "wood", materials.WoodDark);
            Set(level, "cardboard", materials.Cardboard);
            Set(level, "fabric", materials.Fabric);
            Set(level, "plastic", materials.Plastic);
            Set(level, "warning", materials.Warning);
            Set(level, "screen", materials.Glowing("Screen", "#6fffd0", 1.4f));
            Set(level, "lampOn", materials.Glowing("Lamp on", "#ffffff", 1));
            Set(level, "lampOff", materials.ForLevel("Lamp off", "Plastic", 0.4f, "#6b6c66"));
            Set(level, "blood", materials.ForLevel("Stain", "Powder", 0.8f, "#2a0d0a", 0.7f));
            Set(level, "water", materials.LevelWater());
            return level;
        }

        static Finds BuildFinds()
        {
            var finds = new GameObject("Finds").AddComponent<Finds>();
            Set(finds, "metal", materials.Metal);
            Set(finds, "dark", materials.PlasticDark);
            Set(finds, "fuseGlow", materials.Glowing("Fuse", "#ffb52e", 2.2f));
            Set(finds, "batteryGlow", materials.Glowing("Battery", "#4dabff", 1.8f));
            Set(finds, "tapeGlow", materials.Glowing("Tape label", "#ff5a4a", 1.6f));
            Set(finds, "exitClosed", materials.Glowing("Exit closed", "#ff2a20", 2));
            Set(finds, "exitOpen", materials.Glowing("Exit open", "#3dff7a", 2.4f));
            return finds;
        }

        static BackroomsSound BuildBackroomsSound()
        {
            var sound = new GameObject("Sound").AddComponent<BackroomsSound>();
            foreach (string field in new[] { "music", "hum", "dread", "heart", "chase", "once" })
            {
                var source = sound.gameObject.AddComponent<AudioSource>();
                (source.playOnAwake, source.loop, source.volume) = (false, field != "once", field == "once" ? 1 : 0);
                Set(sound, field, source);
            }
            Set(sound, "songs", new[] { "HorrorMenu.ogg", "Creepy.ogg", "TheCreep.mp3", "HorrorAtmosphere.ogg", "HorrorSong.mp3" }
                .Select(f => (Object)UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(HorrorImporter.Folder + "Music/" + f)).Where(c => c != null).ToArray());
            Set(sound, "find", Real("tape_click", Clip("confirmation_002")));
            Set(sound, "win", Real("heavy_door", Clip("forceField_000")));
            foreach (var (field, name) in new[] { ("lampHum", "lamp_loop"), ("deepAir", "basement_air"), ("heartbeat", "heart_loop"), ("growl", "growl_loop"), ("knock", "knock"), ("whisper", "breath") })
                Set(sound, field, Real(name, null));
            Set(sound, "screams", Reals("scream_", new AudioClip[0]));
            Set(sound, "groans", Reals("groan_", new AudioClip[0]));
            return sound;
        }

        // Switched off: the game makes a copy of it for every monster.
        static Monster BuildMonster()
        {
            var holder = new GameObject("Monster");
            holder.SetActive(false);
            var body = holder.AddComponent<MonsterBody>();
            Set(body, "skin", materials.ForLevel("Monster skin", "Concrete", 0.9f, "#2a1f1b", 0.3f));
            Set(body, "pale", materials.ForLevel("Monster pale", "Concrete", 0.8f, "#6a6258", 0.1f));
            Set(body, "glow", materials.Glowing("Monster eyes", "#fff6e0", 3));
            Set(body, "hole", materials.ForLevel("Monster hole", "Powder", 0.5f, "#020101", 0.05f));
            Set(body, "tooth", materials.ForLevel("Monster teeth", "Plastic", 0.5f, "#a8966f", 0.5f));
            var guest = BuildGuest(holder.transform);
            var flayed = BuildFlayed(holder.transform);
            if (flayed != null) Set(body, "flayed", flayed);
            if (guest != null) Set(body, "guest", guest);
            var monster = holder.AddComponent<Monster>();
            foreach (string field in new[] { "voice", "steps" })
            {
                var source = holder.AddComponent<AudioSource>();
                (source.playOnAwake, source.spatialBlend, source.minDistance, source.maxDistance, source.rolloffMode) = (false, 1, 1.5f, 26, AudioRolloffMode.Linear);
                Set(monster, field, source);
            }
            Set(monster, "screams", Reals("scream_", new AudioClip[0]));
            Set(monster, "footsteps", Reals("monster_step_", new AudioClip[0]) is { Length: > 0 } heavy ? heavy : new[] { "impactMetal_000", "impactMetal_002", "impactMetal_003" }.Select(Clip).Where(c => c != null).ToArray<Object>());
            return monster;
        }
    }
}
