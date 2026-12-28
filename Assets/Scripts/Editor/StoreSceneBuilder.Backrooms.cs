#pragma warning disable CS0618 // useOcclusionCulling: a later Unity will only have the GPU way, but that is slower here (see PERFORMANCE_PLAN.md)
using OverclockMall.Backrooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // The start screen and the Backrooms. The levels themselves are built when you play.
    public static partial class StoreSceneBuilder
    {
        const string BackroomsScenePath = "Assets/Scenes/Backrooms.unity";

        [MenuItem("Overclock Mall/Rebuild Backrooms Scene")]
        public static void BuildBackroomsScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            plan = null;
            materials = new StoreMaterials();
            // Switched on here too, or Unity leaves the code for fog out of the finished program.
            (RenderSettings.skybox, RenderSettings.ambientMode) = (null, AmbientMode.Flat);
            (RenderSettings.fog, RenderSettings.fogMode) = (true, FogMode.ExponentialSquared);
            RenderSettings.reflectionIntensity = 0.15f;
            BuildTapeLook();
            boxes.Clear();

            var player = BuildVisitor(out var movement, out var camera);
            var level = BuildLevelMaker();
            var lights = new GameObject("Level Lights").AddComponent<LevelLights>();
            Set(lights, "level", level);
            var finds = BuildFinds();
            var sound = BuildBackroomsSound();
            var monster = BuildMonster();

            var canvas = Canvas("HUD", RenderMode.ScreenSpaceOverlay);
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            (scaler.uiScaleMode, scaler.referenceResolution, scaler.screenMatchMode) = (CanvasScaler.ScaleMode.ScaleWithScreenSize, new(1920, 1080), CanvasScaler.ScreenMatchMode.Expand);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            new GameObject("Event System", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            canvas.gameObject.AddComponent<AccentPaint>();
            var hud = BuildBackroomsHud(canvas.transform, player);
            var vhs = BuildVhs(canvas.transform);

            var game = new GameObject("Backrooms Game").AddComponent<BackroomsGame>();
            Set(game, "maker", level);
            Set(game, "lights", lights);
            Set(game, "player", player);
            Set(game, "finds", finds);
            Set(game, "vhs", vhs);
            Set(game, "hud", hud);
            Set(game, "sound", sound);
            Set(game, "voice", BuildStoryVoice(canvas.transform));
            Set(game, "monsterModel", monster);
            game.Levels = BackroomsLevels.All(materials);
            var scares = game.gameObject.AddComponent<Scares>();
            Set(scares, "game", game);
            Set(scares, "lights", lights);
            Set(scares, "player", player);
            Set(scares, "vhs", vhs);
            Set(scares, "sound", sound);
            Set(scares, "figureModel", monster.GetComponent<MonsterBody>());

            BuildStartMenu(canvas.transform, game, movement, vhs, BuildMenuStage(camera, sound));
            BuildBackroomsPause(canvas.gameObject, movement, camera);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, BackroomsScenePath);
            AddToBuild();
            Debug.Log("Backrooms built.");
        }

        // An old camera: grain, colors that don't fit together at the edges, a bent picture.
        static void BuildTapeLook()
        {
            var volume = new GameObject("Tape Look").AddComponent<Volume>();
            const string path = "Assets/Settings/BackroomsLook.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                T Add<T>() where T : VolumeComponent
                {
                    var effect = profile.Add<T>(true);
                    AssetDatabase.AddObjectToAsset(effect, profile);
                    return effect;
                }
                var grain = Add<FilmGrain>();
                grain.type.value = FilmGrainLookup.Medium4;
                grain.intensity.value = 0.6f;
                Add<ChromaticAberration>().intensity.value = 0.35f;
                var bent = Add<LensDistortion>();
                bent.intensity.value = -0.22f;
                bent.scale.value = 1.04f;
                var glow = Add<Bloom>();
                (glow.threshold.value, glow.intensity.value, glow.scatter.value) = (0.9f, 0.7f, 0.65f);
                var colors = Add<ColorAdjustments>();
                (colors.contrast.value, colors.saturation.value, colors.postExposure.value) = (12, -14, 0.1f);
                Add<Tonemapping>().mode.value = TonemappingMode.Neutral;
                EditorUtility.SetDirty(profile);
            }
            volume.sharedProfile = profile;
        }

        static PlayerBody BuildVisitor(out PlayerMovement movement, out Camera camera)
        {
            var player = new GameObject("Player") { tag = "Player", layer = LayerMask.NameToLayer("Ignore Raycast") };
            var body = player.AddComponent<CharacterController>();
            (body.height, body.radius, body.center, body.stepOffset, body.skinWidth, body.minMoveDistance) = (1.75f, 0.3f, Vector3.up * 0.875f, 0.3f, 0.03f, 0);
            var eyes = new GameObject("Eyes").transform;
            eyes.SetParent(player.transform, false);
            eyes.localPosition = Vector3.up * 1.62f;
            camera = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
            camera.transform.SetParent(eyes, false);
            (camera.nearClipPlane, camera.farClipPlane, camera.clearFlags, camera.backgroundColor) = (0.05f, 90, CameraClearFlags.SolidColor, Color.black);
            camera.useOcclusionCulling = false; // what is visible was only calculated for the mall
            var urp = camera.GetUniversalAdditionalCameraData();
            (urp.renderPostProcessing, urp.antialiasing) = (true, AntialiasingMode.FastApproximateAntialiasing);

            var flashlight = new GameObject("Flashlight").AddComponent<Light>();
            flashlight.transform.SetParent(eyes, false);
            flashlight.transform.localPosition = new Vector3(0.22f, -0.26f, 0.62f); // at the glass in your hand
            (flashlight.type, flashlight.range, flashlight.spotAngle, flashlight.innerSpotAngle, flashlight.intensity) = (LightType.Spot, 26, 66, 22, 60);
            (flashlight.color, flashlight.shadows) = (new Color(1, 0.95f, 0.82f), LightShadows.Soft);

            movement = player.AddComponent<PlayerMovement>();
            Set(movement, "eyes", eyes);
            var visitor = player.AddComponent<PlayerBody>();
            Set(visitor, "flashlight", flashlight);
            Set(visitor, "sounds", player.AddComponent<AudioSource>());
            Set(visitor, "click", Real("lamp_switch", Clip("click_001")));
            Set(visitor, "footsteps", Reals("shoe_", Clips("footstep")));
            var human = player.AddComponent<HumanBody>();
            Set(human, "player", visitor);
            Set(human, "body", body);
            Set(human, "jacket", materials.ForLevel("Mika jacket", "Fabric", 0.35f, "#5a3b2a", 0.1f));
            Set(human, "jeans", materials.ForLevel("Mika jeans", "Fabric", 0.2f, "#33425e", 0.1f));
            Set(human, "skin", materials.ForLevel("Mika skin", "Wall", 0.6f, "#c08f72", 0.3f));
            Set(human, "shoes", materials.ForLevel("Mika shoes", "Rubber", 0.4f, "#2c2a2b", 0.2f));
            Set(human, "metal", materials.ForLevel("Mika flashlight", "Rubber", 0.2f, "#26282c", 0.5f));
            Set(human, "lamp", materials.Glowing("Mika lamp", "#fff1cf", 1.6f));
            return visitor;
        }
    }
}
