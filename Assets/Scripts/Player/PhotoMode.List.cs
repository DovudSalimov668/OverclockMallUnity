using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    // T in the photo mode: every texture of your character, flat on the screen.
    public partial class PhotoMode
    {
        const float PictureSize = 880, MostZoom = 24;

        GameObject wall;
        RawImage sheet;
        Material unpack;
        Text pictureTitle, pictureText;
        int shown;
        float zoom = 1;
        Vector2 middle = Vector2.one / 2;

        bool IsListing => wall != null;

        /// <summary>Only while the photo mode is open.</summary>
        public void OpenList()
        {
            FindPictures();
            if (pictures.Count == 0)
            {
                StartCoroutine(Tell("Your character has no textures"));
                return;
            }
            wall = new GameObject("Textures", typeof(RectTransform));
            var back = wall.AddComponent<Image>();
            wall.transform.SetParent(help.transform, false);
            wall.transform.SetAsFirstSibling(); // behind the help
            (back.color, back.rectTransform.anchorMin, back.rectTransform.anchorMax, back.rectTransform.sizeDelta) = (new Color(0.05f, 0.05f, 0.06f, 0.96f), Vector2.zero, Vector2.one, Vector2.zero);
            sheet = new GameObject("Texture", typeof(RectTransform)).AddComponent<RawImage>();
            sheet.transform.SetParent(wall.transform, false);
            sheet.rectTransform.anchoredPosition = new(0, 14);
            unpack = new Material(Resources.Load<Shader>("PhotoTexture"));
            sheet.material = unpack;
            pictureTitle = Write(wall.transform, new(0, 1050), 26, Color.white);
            pictureText = Write(wall.transform, new(0, 1018), 19, new Color(0.75f, 0.75f, 0.78f));
            ShowPicture(Mathf.Min(shown, pictures.Count - 1));
            ShowHelp();
        }

        void CloseList()
        {
            if (!IsListing) return;
            Destroy(wall);
            Destroy(unpack);
            wall = null;
            ForgetPictures();
        }

        void ShowPicture(int which)
        {
            shown = (which + pictures.Count) % pictures.Count;
            var picture = pictures[shown];
            var texture = picture.texture;
            sheet.texture = texture;
            unpack.SetFloat("_Kind", picture.kind);
            float longest = Mathf.Max(texture.width, texture.height);
            sheet.rectTransform.sizeDelta = new Vector2(texture.width, texture.height) / longest * PictureSize;
            (zoom, middle) = (1, Vector2.one / 2);
            pictureTitle.text = $"{shown + 1} / {pictures.Count}     {picture.name.Replace('_', ' ')}     {picture.what}";
            pictureText.text = $"{texture.width} x {texture.height} dots     on: {string.Join(", ", picture.parts)}";
            MovePicture(Vector2.zero, 0);
        }

        void MovePicture(Vector2 mouse, float wheel)
        {
            zoom = Mathf.Clamp(zoom * (1 + wheel * 0.15f), 1, MostZoom);
            float half = 0.5f / zoom;
            middle -= mouse / (PictureSize * zoom);
            middle = new(Mathf.Clamp(middle.x, half, 1 - half), Mathf.Clamp(middle.y, half, 1 - half));
            sheet.uvRect = new(middle.x - half, middle.y - half, 2 * half, 2 * half);
        }

        void SteerList(Keyboard keys)
        {
            if (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) ShowPicture(shown + 1);
            if (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame) ShowPicture(shown - 1);
            float wheel = Mathf.Clamp(Mouse.current?.scroll.ReadValue().y ?? 0, -1, 1);
            if (keys.wKey.isPressed) wheel += 6 * Time.unscaledDeltaTime;
            if (keys.sKey.isPressed) wheel -= 6 * Time.unscaledDeltaTime;
            MovePicture(Mouse.current?.delta.ReadValue() ?? Vector2.zero, wheel);
            if (keys.hKey.wasPressedThisFrame) ToggleHelp();
            if (keys.enterKey.wasPressedThisFrame || Mouse.current?.leftButton.wasPressedThisFrame == true) TakePicture();
        }
    }
}
