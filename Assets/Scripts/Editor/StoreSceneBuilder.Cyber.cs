using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // The implant that slows down time, and the light around swords.
    public static partial class StoreSceneBuilder
    {
        // Swords, throwing stars and slow time, cut from recordings (see CREDITS.md).
        const string OwnSounds = "Assets/Sounds/";

        static AudioClip Own(string name) => Load<AudioClip>($"{OwnSounds}{name}.ogg");

        static void BuildCyberware(GameObject player, Camera camera, Hud hud)
        {
            var sounds = new GameObject("Cyberware Sounds").transform;
            sounds.SetParent(player.transform, false);
            var hum = Loudspeaker("Saber Hum", sounds);
            (hum.clip, hum.loop) = (Own("saber_hum"), true);
            var light = player.AddComponent<SwordLight>();
            Set(light, "glow", materials.Light);
            Set(light, "hum", hum);

            var volume = new GameObject("Slow Time Look").AddComponent<Volume>();
            (volume.priority, volume.weight, volume.sharedProfile) = (10, 0, SlowTimeLook());
            volume.transform.SetParent(player.transform, false);
            var implant = player.AddComponent<Sandevistan>();
            var loop = Loudspeaker("Slow Time", sounds);
            (loop.clip, loop.loop) = (Own("time_loop"), true);
            Set(implant, "look", volume);
            Set(implant, "eyes", camera);
            Set(implant, "sound", Loudspeaker("Implant", sounds));
            Set(implant, "loop", loop);
            Set(implant, "start", Own("time_slow"));
            Set(implant, "stop", Own("time_back"));
            Set(implant, "refuse", Real("empty", Clip("error_004")));
            Set(implant, "hud", hud);
            var ghosts = player.AddComponent<Afterimages>();
            var body = player.transform.Find("Character");
            if (body != null) Set(ghosts, "body", body.gameObject);
            Set(ghosts, "material", materials.Afterimage);
            Set(player.AddComponent<CameraFeel>(), "view", camera);
            BuildImplantClock(hud, implant);
        }

        // Cyan shadows, pink lights, colors that come apart at the edges.
        static VolumeProfile SlowTimeLook()
        {
            const string path = "Assets/Settings/SlowTimeLook.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;
            AssetDatabase.CreateAsset(profile = ScriptableObject.CreateInstance<VolumeProfile>(), path);
            T Add<T>() where T : VolumeComponent
            {
                var effect = profile.Add<T>(false);
                AssetDatabase.AddObjectToAsset(effect, profile);
                return effect;
            }
            Add<ChromaticAberration>().intensity.Override(0.75f);
            var bent = Add<LensDistortion>();
            bent.intensity.Override(-0.16f);
            bent.scale.Override(1.02f);
            var edge = Add<Vignette>();
            edge.color.Override(PartCatalog.ParseColor("#063a40"));
            edge.intensity.Override(0.42f);
            edge.smoothness.Override(0.6f);
            var colors = Add<ColorAdjustments>();
            colors.contrast.Override(18);
            colors.saturation.Override(22);
            colors.colorFilter.Override(PartCatalog.ParseColor("#c4fff2"));
            var split = Add<SplitToning>();
            split.shadows.Override(PartCatalog.ParseColor("#0f8f8a"));
            split.highlights.Override(PartCatalog.ParseColor("#ff5fc4"));
            split.balance.Override(-15);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        static void BuildImplantClock(Hud hud, Sandevistan implant)
        {
            var bars = hud.transform.Find("Bars") ?? hud.transform;
            var rush = Picture(hud.transform, "Rush", UiPictures.Edges, Faded("#19ffd6", 0), Vector2.zero, Vector2.zero);
            Stretch(rush.rectTransform, -60);
            rush.transform.SetAsFirstSibling();

            var box = new GameObject("Implant", typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(bars, false);
            (box.anchorMin, box.anchorMax, box.anchoredPosition, box.sizeDelta) = (Vector2.zero, Vector2.zero, new(560, 92), new(96, 96));
            Deep(Picture(box, "Shadow", UiPictures.Disc, new Color(0, 0, 0, 0.55f), new(5, -6), Vector2.one * 98), 10);
            Picture(box, "Back", UiPictures.Disc, Faded("#0a0a0a", 0.94f), Vector2.zero, Vector2.one * 92);
            Picture(box, "Track", UiPictures.Ring, Faded("#ffffff", 0.18f), Vector2.zero, Vector2.one * 84);
            var ring = Picture(box, "Ring", UiPictures.Ring, Color.white, Vector2.zero, Vector2.one * 84);
            (ring.type, ring.fillMethod, ring.fillOrigin) = (Image.Type.Filled, Image.FillMethod.Radial360, (int)Image.Origin360.Top);
            var symbol = Symbol(box, "Clock", "#ffffff", new(0, 2), 40);
            Deep(symbol, -20);
            KeyCap(box, "X", new(34, -34), 32);

            var screen = box.gameObject.AddComponent<SandevistanHud>();
            Set(screen, "implant", implant);
            Set(screen, "ring", ring);
            Set(screen, "symbol", symbol);
            Set(screen, "box", box);
            Set(screen, "rush", rush);
        }
    }
}
