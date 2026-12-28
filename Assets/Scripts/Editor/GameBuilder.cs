using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>Makes a program that also runs on a computer without Unity.</summary>
    public static class GameBuilder
    {
        // Git ignores this folder: a build is big, and you can always make it again.
        const string Program = "Builds/Windows/Overclock Mall.exe", Phone = "Builds/Android/Overclock Mall.apk", PhoneProject = "Builds/Android/Project";

        [MenuItem("Overclock Mall/Build for Windows")]
        public static void Build()
        {
            Make(Program, BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, BuildOptions.None);
        }

        /// <summary>One file for Android phones. Copy it to the phone and open it there.</summary>
        [MenuItem("Overclock Mall/Build for Android (APK)")]
        public static void BuildForAndroid() => Android(false);

        /// <summary>
        /// Does all the long work of the APK (textures, shaders, code), but stops before Gradle, the tool of Google that packs the file.
        /// Unity keeps the results, so the APK afterwards is quick.
        /// </summary>
        [MenuItem("Overclock Mall/Prepare the Android build")]
        public static void PrepareAndroid() => Android(true);

        static void Android(bool onlyPrepare)
        {
            PhoneTextures.SetOthers();
            PhoneShaders.Make();
            var phone = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(phone, "com.overclockmall.game"); // the name Android knows the game by: never change it, or saved games are lost
            PlayerSettings.SetScriptingBackend(phone, ScriptingImplementation.IL2CPP); // turns the C# into C++. 64 bit phones need that
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // OpenGL runs on every phone with Android 8. Vulkan is newer, but old phones often draw with it badly or not at all.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            (PlayerSettings.allowedAutorotateToPortrait, PlayerSettings.allowedAutorotateToPortraitUpsideDown) = (false, false); // always wide
            (PlayerSettings.allowedAutorotateToLandscapeLeft, PlayerSettings.allowedAutorotateToLandscapeRight) = (true, true);
            EditorUserBuildSettings.buildAppBundle = false; // an .aab is only for the Play Store
            EditorUserBuildSettings.exportAsGoogleAndroidProject = onlyPrepare;
            bool before = PlayerSettings.stripUnusedMeshComponents;
            PlayerSettings.stripUnusedMeshComponents = true; // models without the data that no material reads: less memory
            try
            {
                Make(onlyPrepare ? PhoneProject : Phone, BuildTarget.Android, BuildTargetGroup.Android, BuildOptions.CompressWithLz4HC);
            }
            finally
            {
                PlayerSettings.stripUnusedMeshComponents = before;
            }
        }

        static void Make(string file, BuildTarget target, BuildTargetGroup group, BuildOptions options)
        {
            // Unity can also switch in the middle of a build, but then it throws away the light of all materials.
            if (EditorUserBuildSettings.activeBuildTarget != target && !EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
            {
                Debug.LogError($"Unity could not switch to {target}. Are its parts installed? See Unity Hub, Installs.");
                return;
            }
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), // the start menu first, then the mall
                locationPathName = file,
                target = target,
                targetGroup = group,
                options = options
            });

            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
                Debug.Log($"Built {file}: {summary.totalSize / 1048576f:0} MB in {summary.totalTime.TotalSeconds:0} s.");
            else
                Debug.LogError("The build failed: " + string.Join("\n", report.steps.SelectMany(s => s.messages)
                    .Where(m => m.type is LogType.Error or LogType.Exception).Select(m => m.content)));
        }
    }
}
