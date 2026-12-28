using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    // What you see on the screen in the photo mode, and the pictures it saves.
    public partial class PhotoMode
    {
        readonly List<Canvas> hidden = new();
        GameObject help;
        Text title, keysText, message;
        bool isHelpOff;

        static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Overclock Mall");

        void HideScreen()
        {
            foreach (var canvas in FindObjectsByType<Canvas>())
                if (canvas.isRootCanvas && canvas.enabled && canvas.renderMode != RenderMode.WorldSpace)
                {
                    canvas.enabled = false;
                    hidden.Add(canvas);
                }
            help = new GameObject("Photo Mode", typeof(Canvas), typeof(CanvasScaler));
            var mine = help.GetComponent<Canvas>();
            (mine.renderMode, mine.sortingOrder) = (RenderMode.ScreenSpaceOverlay, 500);
            var scaler = help.GetComponent<CanvasScaler>();
            (scaler.uiScaleMode, scaler.referenceResolution, scaler.matchWidthOrHeight) = (CanvasScaler.ScaleMode.ScaleWithScreenSize, new(1920, 1080), 1);
            var bar = new GameObject("Bar", typeof(RectTransform)).AddComponent<Image>();
            bar.transform.SetParent(help.transform, false);
            var area = bar.rectTransform;
            (area.anchorMin, area.anchorMax, area.pivot, area.sizeDelta) = (Vector2.zero, new(1, 0), new(0.5f, 0), new(0, 84));
            bar.color = new Color(0, 0, 0, 0.62f);
            title = Write(area, new(0, 60), 24, Color.white);
            keysText = Write(area, new(0, 24), 19, Color.white);
            message = Write(help.transform, new(0, 112), 22, Color.white);
        }

        static Text Write(Transform parent, Vector2 place, int size, Color color)
        {
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(parent, false);
            var area = text.rectTransform;
            (area.anchorMin, area.anchorMax, area.anchoredPosition, area.sizeDelta) = (new(0.5f, 0), new(0.5f, 0), place, new(1880, 34));
            (text.font, text.fontSize, text.alignment, text.color, text.raycastTarget) = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), size, TextAnchor.MiddleCenter, color, false);
            return text;
        }

        void ShowScreen()
        {
            StopAllCoroutines();
            foreach (var canvas in hidden)
                if (canvas != null) canvas.enabled = true;
            hidden.Clear();
            Destroy(help);
        }

        void ShowHelp()
        {
            title.transform.parent.gameObject.SetActive(!isHelpOff);
            title.text = IsListing ? "TEXTURES OF YOUR CHARACTER" : isOnBody ? "PHOTO MODE:  " + Spots[spot].name : "PHOTO MODE:  FREE FLIGHT";
            keysText.text = IsListing ? "A, D  other texture     Wheel, W, S  zoom     Mouse  move     Click  save picture     H  hide this     T, Esc  back" : (isOnBody ? "Mouse  turn     Wheel, W, S  closer     A, D, Space, Ctrl  move     F  fly freely"
                    : "Mouse  look     W, A, S, D, Space, Ctrl  fly     Shift  fast     Wheel  zoom     F  your character")
                + "     1 to 6  body parts     T  textures     L  lamp     Click  save picture     H  hide this     Esc  back";
        }

        void ToggleHelp()
        {
            isHelpOff = !isHelpOff;
            ShowHelp();
        }

        void TakePicture() => StartCoroutine(SavePicture());

        IEnumerator SavePicture()
        {
            var parts = new[] { title.transform.parent.gameObject, message.gameObject };
            foreach (var part in parts) part.SetActive(false); // not in the picture
            yield return new WaitForEndOfFrame();
            var picture = ScreenCapture.CaptureScreenshotAsTexture();
            string text;
            try
            {
                Directory.CreateDirectory(Folder);
                string file = Path.Combine(Folder, $"Photo {DateTime.Now:yyyy-MM-dd HH.mm.ss.fff}.png");
                File.WriteAllBytes(file, picture.EncodeToPNG());
                LastPicture = file;
                text = "Saved in your pictures, folder Overclock Mall";
            }
            catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
            {
                text = "The picture could not be saved: " + wrong.Message;
            }
            Destroy(picture);
            message.gameObject.SetActive(true);
            ShowHelp();
            yield return Tell(text);
        }

        IEnumerator Tell(string text)
        {
            message.text = text;
            yield return new WaitForSecondsRealtime(2.5f);
            message.text = "";
        }

        public string LastPicture { get; private set; }

        void OnDestroy()
        {
            CloseList();
            if (help != null) Destroy(help);
        }
    }
}
