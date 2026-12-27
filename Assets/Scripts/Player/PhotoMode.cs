using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    /// <summary>
    /// Press P: the world stands still and you fly around with the camera. In the other half, F, the camera turns
    /// around your character, so close that you can see every texture. The pause menu adds this at the start.
    /// </summary>
    [DefaultExecutionOrder(300)] // after everything that moves the camera
    public partial class PhotoMode : MonoBehaviour
    {
        const float FlySpeed = 4, FastFactor = 4, TurnSpeed = 0.09f, Nearest = 0.12f, Farthest = 7, SetUpSeconds = 0.3f;

        // Where the keys 1 to 6 look.
        static readonly (string name, string bone, float distance)[] Spots =
        {
            ("WHOLE BODY", "spine_01", 2.6f), ("FACE", "Head", 0.55f), ("CHEST", "spine_03", 0.8f), ("RIGHT HAND", "hand_r", 0.4f), ("LEFT HAND", "hand_l", 0.4f), ("BOOTS", "ball_r", 0.7f)
        };

        PlayerMovement movement;
        ThirdPerson view;
        Camera eyes;
        Light lamp;
        CameraView oldView;
        int oldSavedView, oldSavedSide;
        float oldAngle, oldNear, oldTime, startedAt = -1, yaw, pitch, distance = 2.6f;
        bool isOpen, isOnBody, hadOcclusion;
        int spot;
        (Vector3 place, Quaternion turn) home;

        public bool IsOpen => isOpen || startedAt >= 0;

        public static PhotoMode AddTo(PlayerMovement movement, ThirdPerson view)
        {
            var mode = view.gameObject.AddComponent<PhotoMode>();
            (mode.movement, mode.view) = (movement, view);
            return mode;
        }

        public void Open()
        {
            if (IsOpen) return;
            movement.MouseIsFree = true; // the other windows and keys rest now
            oldView = view.View;
            (oldSavedView, oldSavedSide) = (PlayerPrefs.GetInt("cameraView", 1), PlayerPrefs.GetInt("thirdPerson", 0));
            // Through your own eyes there are only two arms. The whole body needs a moment to take its pose.
            if (oldView == CameraView.Eyes) view.View = CameraView.Far;
            startedAt = Time.realtimeSinceStartup;
        }

        void Freeze()
        {
            startedAt = -1;
            isOpen = true;
            oldTime = Time.timeScale;
            Time.timeScale = 0;
            AudioListener.pause = true;
            eyes = view.Camera;
            home = (eyes.transform.localPosition, eyes.transform.localRotation);
            (oldAngle, oldNear, hadOcclusion) = (eyes.fieldOfView, eyes.nearClipPlane, eyes.useOcclusionCulling);
            // The list of what walls hide only fits the places where you can walk.
            (eyes.nearClipPlane, eyes.useOcclusionCulling) = (0.02f, false);
            lamp = new GameObject("Photo Lamp").AddComponent<Light>();
            lamp.transform.SetParent(eyes.transform, false);
            (lamp.type, lamp.range, lamp.color, lamp.enabled) = (LightType.Point, 8, new Color(1, 0.96f, 0.9f), false);
            HideScreen();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            LookAt(0);
        }

        public void Close()
        {
            if (!isOpen) return;
            isOpen = false;
            CloseList();
            Destroy(lamp.gameObject);
            ShowScreen();
            eyes.transform.SetLocalPositionAndRotation(home.place, home.turn);
            (eyes.fieldOfView, eyes.nearClipPlane, eyes.useOcclusionCulling) = (oldAngle, oldNear, hadOcclusion);
            if (oldView == CameraView.Eyes) view.View = CameraView.Eyes;
            PlayerPrefs.SetInt("cameraView", oldSavedView);
            PlayerPrefs.SetInt("thirdPerson", oldSavedSide);
            Time.timeScale = oldTime;
            AudioListener.pause = false;
            movement.MouseIsFree = false;
        }

        // The pause menu looks for Esc in Update. This is later, so one press can't do both.
        void LateUpdate()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (startedAt >= 0)
            {
                if (Time.realtimeSinceStartup - startedAt > SetUpSeconds) Freeze();
                return;
            }
            if (!isOpen)
            {
                if (keys.pKey.wasPressedThisFrame && !movement.MouseIsFree && !movement.IsTyping && !movement.IsFrozen && Time.timeScale > 0) Open();
                return;
            }
            if (keys.tKey.wasPressedThisFrame || IsListing && keys.escapeKey.wasPressedThisFrame)
            {
                if (IsListing) CloseList();
                else OpenList();
                ShowHelp();
                return;
            }
            if (keys.escapeKey.wasPressedThisFrame || keys.pKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            if (IsListing)
            {
                SteerList(keys);
                return;
            }
            Choose(keys);
            Steer(keys);
        }

        void Choose(Keyboard keys)
        {
            for (int i = 0; i < Spots.Length; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame) LookAt(i);
            if (keys.fKey.wasPressedThisFrame)
            {
                if (isOnBody) isOnBody = false;
                else LookAt(spot);
                ShowHelp();
            }
            if (keys.lKey.wasPressedThisFrame) lamp.enabled = !lamp.enabled;
            if (keys.hKey.wasPressedThisFrame) ToggleHelp();
            if (keys.enterKey.wasPressedThisFrame || Mouse.current?.leftButton.wasPressedThisFrame == true) TakePicture();
        }
    }
}
