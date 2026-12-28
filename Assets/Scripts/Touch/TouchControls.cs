using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace OverclockMall
{
    /// <summary>
    /// The controls on the screen of a phone. They press the same keys as on a PC, with a keyboard, a mouse and a gamepad
    /// that only exist in the program. So the rest of the game doesn't have to know about fingers.
    /// On a PC you can try them: start the game with -touch.
    /// </summary>
    public partial class TouchControls : MonoBehaviour
    {
        const float StickReach = 130, RunFrom = 0.92f; // in pixels of a 1920 x 1080 screen
        const float LookSpeed = 1.5f;

        class Finger
        {
            public int id;
            public Button button; // or null
            public Key slot; // the number of the quick slot it taps
            public bool isStick;
            public Vector2 start, last;
        }

        /// <summary>True on a phone.</summary>
        public static bool IsOn { get; private set; }
        /// <summary>How far the finger moved in this frame, like the mouse.</summary>
        public static Vector2 Look { get; private set; }

        readonly List<Finger> fingers = new();
        readonly HashSet<Key> keys = new();
        Keyboard keyboard;
        Mouse mouse;
        Gamepad pad;
        PlayerMovement player;
        CreativeBar quickBar;
        Vector2 stick;
        bool attacks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            (IsOn, Look) = (false, Vector2.zero);
            if (Application.isMobilePlatform || Array.IndexOf(Environment.GetCommandLineArgs(), "-touch") >= 0) SwitchOn();
        }

        public static TouchControls SwitchOn()
        {
            IsOn = true;
            var all = new GameObject("Touch Controls").AddComponent<TouchControls>();
            DontDestroyOnLoad(all.gameObject);
            return all;
        }

        void Awake()
        {
            keyboard = InputSystem.AddDevice<Keyboard>("Touch Keyboard");
            mouse = InputSystem.AddDevice<Mouse>("Touch Mouse");
            pad = InputSystem.AddDevice<Gamepad>("Touch Gamepad");
            // Without this, every touch would also look around and attack.
            foreach (var action in InputSystem.actions.FindActionMap("Player", true).actions)
                for (int i = 0; i < action.bindings.Count; i++)
                    if (action.bindings[i].path is "<Pointer>/delta" or "<Touchscreen>/primaryTouch/tap") action.ApplyBindingOverride(i, "");
            BuildButtons();
            gameObject.AddComponent<FingerFit>();
        }

        void OnDestroy()
        {
            IsOn = false;
            SeeThrough.Changed -= Paint;
            foreach (var device in new InputDevice[] { keyboard, mouse, pad }) InputSystem.RemoveDevice(device);
        }

        void Update()
        {
            if (player == null) (player, quickBar) = (FindAnyObjectByType<PlayerMovement>(), FindAnyObjectByType<CreativeBar>());
            bool plays = player != null && !player.MouseIsFree && Time.timeScale > 0;
            ShowButtons(plays);
            Look = Vector2.zero;
            Vector2 pointer = new(-100, -100); // away from everything, so an attack doesn't click on the UI
            var screen = Touchscreen.current;
            if (screen != null)
                foreach (var touch in screen.touches) Follow(touch, plays, ref pointer);
            if (!plays) stick = Vector2.zero;
            Send(plays, pointer);
        }

        void Follow(TouchControl touch, bool plays, ref Vector2 pointer)
        {
            int id = touch.touchId.ReadValue();
            Vector2 place = touch.position.ReadValue();
            var finger = fingers.Find(f => f.id == id);
            if (touch.press.wasPressedThisFrame && finger == null)
            {
                finger = new() { id = id, start = place, last = place, button = ButtonAt(place) };
                int slot = plays && finger.button == null && quickBar != null ? quickBar.SlotAt(place) : -1;
                if (slot >= 0) keys.Add(finger.slot = Key.Digit1 + slot);
                finger.isStick = plays && finger.button == null && slot < 0 && place.x < Screen.width * 0.4f;
                fingers.Add(finger);
                if (finger.button != null) Press(finger.button, true);
            }
            if (finger == null) return;
            if (!touch.press.isPressed)
            {
                if (finger.button != null) Press(finger.button, false);
                if (finger.isStick) stick = Vector2.zero;
                if (finger.slot != Key.None) keys.Remove(finger.slot);
                fingers.Remove(finger);
                return;
            }
            if (!plays) pointer = place;
            else if (finger.isStick) stick = Vector2.ClampMagnitude((place - finger.start) / (StickReach * Size), 1);
            else if (finger.slot == Key.None && (finger.button == null || finger.button.looks)) Look += (place - finger.last) / Size * LookSpeed; // you can attack and turn with one finger
            finger.last = place;
            if (finger.isStick) ShowStick(finger.start, stick);
        }

        // One pixel of the design, in pixels of this screen
        static float Size => Screen.height / 1080f;

        void Send(bool plays, Vector2 pointer)
        {
            // In a car the keys drive. On foot the stick may also be pushed only a little.
            bool drives = plays && player.Stance != null && player.Stance.Now == Stance.Drive;
            Set(Key.W, drives && stick.y > 0.35f);
            Set(Key.S, drives && stick.y < -0.35f);
            Set(Key.A, drives && stick.x < -0.3f);
            Set(Key.D, drives && stick.x > 0.3f);
            Set(Key.LeftShift, plays && !drives && stick.magnitude > RunFrom && stick.y > 0.5f);
            var state = new KeyboardState();
            foreach (var key in keys) state.Press(key);
            InputSystem.QueueStateEvent(keyboard, state);
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = drives ? Vector2.zero : stick });
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, delta = Look }.WithButton(MouseButton.Left, plays && attacks));

            void Set(Key key, bool on)
            {
                if (on) keys.Add(key);
                else if (!IsHeld(key)) keys.Remove(key);
            }
        }
    }
}
