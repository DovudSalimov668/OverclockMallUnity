#pragma warning disable CS0618 // upscalingFilter: its new name wants the name of the upscaler as text
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace OverclockMall
{
    // Gives the chosen values to Unity
    public static partial class VideoSettings
    {
        // What the project is set up with. In the Editor the files would keep our changes, so it is put back at the end.
        struct Original
        {
            public float scale, shadows, detail;
            public int cascades, sunMap, lampMap, textures;
            public UpscalingFilterSelection filter;
        }

        static readonly string[] WindowNames = { "FULL SCREEN", "WINDOW" };
        static readonly FullScreenMode[] WindowModes = { FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
        static readonly Dictionary<Camera, AntialiasingMode> usualEdges = new();

        static Original original;
        static UniversalRenderPipelineAsset urp;
        static ScriptableRendererFeature corners;
        static Volume look;
        static LiftGammaGain light;
        static float placeShadows;
        static bool isRunning;

        /// <summary>A place with wide views asks for shadows this far away, in meters. 0 is the usual distance.</summary>
        public static float PlaceShadows
        {
            set
            {
                placeShadows = value;
                if (isRunning) ApplyShadows();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            original = new Original
            {
                scale = urp.renderScale, filter = urp.upscalingFilter, shadows = urp.shadowDistance, cascades = urp.shadowCascadeCount,
                sunMap = urp.mainLightShadowmapResolution, lampMap = urp.additionalLightsShadowmapResolution,
                detail = QualitySettings.lodBias, textures = QualitySettings.globalTextureMipmapLimit
            };
            wasHdr = urp.supportsHDR;
            corners = null;
            foreach (var data in urp.rendererDataList)
                if (data != null) corners ??= data.rendererFeatures.FirstOrDefault(f => f is ScreenSpaceAmbientOcclusion);
            usualEdges.Clear();
            placeShadows = 0;
            isRunning = true;
            if (IsWeak) ShrinkScreen();
            BuildLook();
            Application.quitting += End;
            SceneManager.sceneLoaded += OnScene;
            Apply();
        }

        static void End()
        {
            Application.quitting -= End;
            SceneManager.sceneLoaded -= OnScene;
            isRunning = false;
            urp.supportsHDR = wasHdr;
            SimpleMaterials.IsOn = false;
            (urp.renderScale, urp.upscalingFilter, urp.shadowDistance, urp.shadowCascadeCount) = (original.scale, original.filter, original.shadows, original.cascades);
            (urp.mainLightShadowmapResolution, urp.additionalLightsShadowmapResolution) = (original.sunMap, original.lampMap);
            (QualitySettings.lodBias, QualitySettings.globalTextureMipmapLimit) = (original.detail, original.textures);
            if (corners != null) corners.SetActive(true);
        }

        // The whole picture, also the buttons, gets fewer pixels. The screen of the phone enlarges it for free.
        static void ShrinkScreen()
        {
            const int Lines = 720;
            var (width, height) = (Mathf.Max(Screen.width, Screen.height), Mathf.Min(Screen.width, Screen.height));
            if (height > Lines) Screen.SetResolution(width * Lines / height, Lines, FullScreenMode.FullScreenWindow);
        }

        static void OnScene(Scene scene, LoadSceneMode mode)
        {
            ApplyEdges();
            ApplyPhone();
        }

        // One volume over all others. It only holds what is switched off, and the brightness.
        static void BuildLook()
        {
            look = new GameObject("Video Settings").AddComponent<Volume>();
            UnityEngine.Object.DontDestroyOnLoad(look.gameObject);
            (look.isGlobal, look.priority) = (true, 500);
            look.profile.Add<Bloom>().intensity.Override(0);
            look.profile.Add<FilmGrain>().intensity.Override(0);
            look.profile.Add<LensDistortion>().intensity.Override(0);
            look.profile.Add<ChromaticAberration>().intensity.Override(0);
            light = look.profile.Add<LiftGammaGain>();
        }

        static void Apply()
        {
            if (!isRunning) return;
            int scale = Scales[Get("scale")];
            urp.renderScale = original.scale * scale / 100f;
            urp.upscalingFilter = scale >= 100 ? original.filter : IsWeak ? UpscalingFilterSelection.Linear : UpscalingFilterSelection.FSR; // a weak phone has no time for FSR. FSR sharpens the smaller picture
            ApplyShadows();
            ApplyLamps();
            QualitySettings.globalTextureMipmapLimit = 2 - Get("textures") + original.textures;
            QualitySettings.lodBias = original.detail * Get("detail") switch { 0 => 0.5f, 1 => 0.75f, 2 => 1, _ => 2 };
            if (corners != null) corners.SetActive(Get("corners") == 1);
            foreach (var part in look.profile.components)
                part.active = part == light ? Get("brightness") != 5 : Get(part is Bloom ? "bloom" : "lens") == 0;
            light.gamma.Override(new Vector4(1, 1, 1, (Get("brightness") - 5) * 0.08f));
            ApplyEdges();
            ApplyPhone();
        }

        static void ApplyShadows()
        {
            int step = Get("shadows");
            float far = placeShadows > 0 ? placeShadows : original.shadows;
            urp.shadowDistance = far * step switch { 0 => 0, 1 => 0.5f, 2 => 0.75f, 3 => 1, _ => 1.4f };
            float size = step switch { 0 or 1 => 0.5f, 2 or 3 => 1, _ => 2 };
            urp.mainLightShadowmapResolution = (int)(original.sunMap * size);
            urp.additionalLightsShadowmapResolution = (int)(original.lampMap * size);
            urp.shadowCascadeCount = step < 2 ? Mathf.Min(2, original.cascades) : original.cascades;
        }

        // Every camera with effects gets the chosen way. AUTO is what it was built with.
        static void ApplyEdges()
        {
            foreach (var gone in usualEdges.Keys.Where(c => c == null).ToList()) usualEdges.Remove(gone);
            foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (!camera.TryGetComponent(out UniversalAdditionalCameraData data) || !data.renderPostProcessing) continue;
                if (!usualEdges.TryGetValue(camera, out var usual)) usualEdges[camera] = usual = data.antialiasing;
                data.antialiasing = Get("smooth") switch
                {
                    1 => AntialiasingMode.None, 2 => AntialiasingMode.FastApproximateAntialiasing, 3 => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
                    4 => AntialiasingMode.TemporalAntiAliasing, _ => usual
                };
            }
        }

        // --- Resolution and window. Unity remembers these two itself. ---

        static (int width, int height)[] Sizes()
        {
            var all = Screen.resolutions.Select(r => (r.width, r.height)).Append((Screen.width, Screen.height));
            return all.Distinct().OrderBy(s => s.Item1).ThenBy(s => s.Item2).ToArray();
        }

        static string[] SizeNames() => Array.ConvertAll(Sizes(), s => $"{s.width} x {s.height}");

        static int SizeNow
        {
            get => Array.IndexOf(Sizes(), (Screen.width, Screen.height));
            set
            {
                var (width, height) = Sizes()[value];
                Screen.SetResolution(width, height, Screen.fullScreenMode);
            }
        }

        static int WindowNow
        {
            get => Mathf.Max(0, Array.IndexOf(WindowModes, Screen.fullScreenMode));
            set
            {
                var mode = WindowModes[value];
                var (width, height) = (Screen.width, Screen.height);
                // A window as big as the screen would hide its own border
                if (mode == FullScreenMode.Windowed && width >= Display.main.systemWidth) (width, height) = (width * 3 / 4, height * 3 / 4);
                else if (Screen.fullScreenMode == FullScreenMode.Windowed) (width, height) = (Display.main.systemWidth, Display.main.systemHeight);
                Screen.SetResolution(width, height, mode);
            }
        }
    }
}
