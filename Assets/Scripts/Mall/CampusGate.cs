#pragma warning disable CS0618 // useOcclusionCulling: a later Unity will only have the GPU way, but that is slower here (see PERFORMANCE_PLAN.md)
using System.Collections;
using OverclockMall.Campus;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace OverclockMall
{
    /// <summary>
    /// The arch to the university campus. You keep everything: weapons, backpack and creative mode. The campus
    /// is a scene of its own, far away from the mall. It is loaded when you walk through, and the mall is hidden meanwhile.
    /// </summary>
    public class CampusGate : MonoBehaviour
    {
        public const string CampusScene = "Campus";
        const float Reach = 1.1f, FarthestView = 700, ShadowDistance = 110, Lowest = -15;

        [SerializeField] PlayerMovement player;
        [SerializeField] Hud hud;
        [SerializeField] RobotSpawner robots;
        [SerializeField] PartSpawner parts;
        [SerializeField, Tooltip("All of the mall that you can see or walk on")] GameObject mall;
        [SerializeField, Tooltip("Blue arrow = where you come out")] Transform arch;
        [SerializeField] AudioSource sound;

        CampusArea campus;
        bool isBusy;
        Camera view;
        CameraClearFlags clearBefore;
        float viewBefore, shadowsBefore, gravityBefore, gripBefore;

        public bool IsAway { get; private set; }
        public Transform Arch => arch;
        public CampusArea Campus => campus;

        static UniversalRenderPipelineAsset Settings => (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;

        void Update()
        {
            if (isBusy || Time.timeScale == 0) return;
            Vector3 here = player.transform.position;
            if (!IsAway)
            {
                if (IsNear(arch, here)) StartCoroutine(Leave());
            }
            else if (IsNear(campus.Exit, here)) StartCoroutine(Return());
            else if (here.y < Lowest) Arrive(campus.Arrival); // you fell off the edge of the world
        }

        static bool IsNear(Transform gate, Vector3 place) => (place - gate.position).sqrMagnitude < Reach * Reach;

        public void Enter()
        {
            if (!isBusy && !IsAway) StartCoroutine(Leave());
        }

        public void GoBack()
        {
            if (!isBusy && IsAway) StartCoroutine(Return());
        }

        IEnumerator Leave()
        {
            isBusy = true;
            hud.ShowMessage("On the way to the campus...");
            if (sound.clip != null) sound.Play();
            yield return SceneManager.LoadSceneAsync(CampusScene, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByName(CampusScene);
            campus = FindAnyObjectByType<CampusArea>();

            view = Camera.main;
            (clearBefore, viewBefore, shadowsBefore) = (view.clearFlags, view.farClipPlane, Settings.shadowDistance);
            (gravityBefore, gripBefore) = (player.GravityFactor, player.Grip);
            mall.SetActive(false);
            SceneManager.SetActiveScene(scene); // now its sky and its haze count
            (view.clearFlags, view.farClipPlane, Settings.shadowDistance) = (CameraClearFlags.Skybox, FarthestView, ShadowDistance);
            view.useOcclusionCulling = false; // what is visible was only calculated for the mall
            (player.GravityFactor, player.Grip) = (1, 1);
            Arrive(campus.Arrival);
            IsAway = true;
            parts.AddPlaces(campus.Places);
            StartCoroutine(robots.Visit(campus.Map));
            hud.ShowMessage("Welcome to the campus. The arch behind you takes you back.");
            isBusy = false;
        }

        void Arrive(Transform place)
        {
            player.JumpTo(place.position + Vector3.up * 0.1f);
            player.transform.rotation = Quaternion.Euler(0, place.eulerAngles.y, 0);
        }

        IEnumerator Return()
        {
            isBusy = true;
            robots.EndVisit();
            parts.ForgetPlaces(campus.Places);
            var scene = campus.gameObject.scene;
            mall.SetActive(true);
            SceneManager.SetActiveScene(gameObject.scene);
            Restore();
            (player.GravityFactor, player.Grip) = (gravityBefore, gripBefore);
            player.JumpTo(arch.position + arch.forward * 2.4f);
            player.transform.rotation = Quaternion.Euler(0, arch.eulerAngles.y, 0);
            IsAway = false;
            if (sound.clip != null) sound.Play();
            yield return SceneManager.UnloadSceneAsync(scene);
            hud.ShowMessage("You are back in the mall.");
            isBusy = false;
        }

        void Restore()
        {
            (view.clearFlags, view.farClipPlane, Settings.shadowDistance) = (clearBefore, viewBefore, shadowsBefore);
            view.useOcclusionCulling = true;
        }

        // The shadow distance belongs to the whole project, so it must not stay changed when you stop the game here.
        void OnDestroy()
        {
            if (IsAway && view != null) Restore();
            else if (IsAway) Settings.shadowDistance = shadowsBefore;
        }
    }
}
