using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace OverclockMall
{
    // What only the quality PHONE on a real phone switches off: as little to draw as possible.
    public static partial class VideoSettings
    {
        static readonly HashSet<Camera> withoutEffects = new();
        static bool wasHdr;

        /// <summary>A phone with the quality PHONE.</summary>
        public static bool IsLeast => IsPhone && Quality == 0;

        static void ApplyPhone()
        {
            if (!IsPhone) return;
            bool least = IsLeast;
            urp.supportsHDR = wasHdr && !least; // smaller numbers for every pixel
            QualitySettings.anisotropicFiltering = least ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
            QualitySettings.skinWeights = least ? SkinWeights.TwoBones : SkinWeights.FourBones;
            if (least) QualitySettings.lodBias = original.detail * 0.35f;
            SimpleMaterials.IsOn = Get("light") == 0;
            ApplyEffects(least && Get("brightness") == 5); // the brightness is one of the effects
        }

        // The last step over the whole picture: tones, dark edges, glow. It costs time for every pixel.
        static void ApplyEffects(bool off)
        {
            withoutEffects.RemoveWhere(c => c == null);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (!camera.TryGetComponent(out UniversalAdditionalCameraData data)) continue;
                if (off && data.renderPostProcessing) withoutEffects.Add(camera);
                else if (off || !withoutEffects.Remove(camera)) continue;
                data.renderPostProcessing = !off;
            }
        }
    }
}
