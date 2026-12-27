using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    // The page KEYS: click a key, then press the new one
    public partial class SettingsPage
    {
        const int InColumn = 13;
        const float PauseAfterCatch = 0.3f;

        readonly List<(Keys.Entry entry, Text words)> keyRows = new();
        Keys.Entry waiting;
        int clickedFrame;
        float caughtAt;

        void AddKeys()
        {
            for (int i = 0; i < Keys.All.Length; i++)
            {
                var entry = Keys.All[i];
                int row = i % InColumn;
                var back = Color.Lerp(Paper, UiSkin.Now.ink, row % 2 == 0 ? 0.07f : 0.02f);
                var line = SkinPicker.Box(page.transform, entry.job, Vector2.one / 2, new(i < InColumn ? -395 : 395, 375 - row * (RowHeight + 3)), new(770, RowHeight), back).transform;
                Words(line, entry.job, 24, new(-135, 0), new(460, 40), TextAnchor.MiddleLeft);
                keyRows.Add((entry, Button(line, entry.label, new(245, 0), new(250, 44), () => Wait(entry))));
            }
            Words(page.transform, "Click a key, then press the new one. Esc: keep the old one. If the new key has a job already, both change places.", 20, new(0, -385), new(1500, 36), TextAnchor.MiddleCenter);
        }

        void Wait(Keys.Entry entry)
        {
            // The mouse button you just chose is let go over the same button: that is no new click.
            if (Time.unscaledTime - caughtAt < PauseAfterCatch) return;
            (waiting, IsListening, clickedFrame) = (entry, true, Time.frameCount);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); // or Space would press it again
            ShowKeys();
        }

        void Catch()
        {
            if (Time.frameCount == clickedFrame) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                StopWaiting();
                return;
            }
            if (Keys.Caught() is not { } path) return;
            Keys.Set(waiting, path);
            caughtAt = Time.unscaledTime;
            StopWaiting();
        }

        void StopWaiting()
        {
            (waiting, IsListening) = (null, false);
            ShowKeys();
        }

        void Forget()
        {
            (waiting, IsListening) = (null, false);
            rows.Clear();
            keyRows.Clear();
        }

        void ShowKeys()
        {
            foreach (var (entry, words) in keyRows) words.text = entry == waiting ? "PRESS A KEY" : entry.Name;
        }
    }
}
