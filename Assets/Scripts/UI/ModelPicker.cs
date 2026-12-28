using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>On the page with the outfits: wear your own 3D model instead of the cyborg.</summary>
    public class ModelPicker : MonoBehaviour
    {
        const float Width = 330;

        Font font;
        CyborgBody body;
        Action changed;
        Text worn, message;
        Image man, woman;

        public static ModelPicker AddTo(Transform panel, Font font, CyborgBody body, Action changed)
        {
            var all = new GameObject("My Model", typeof(RectTransform));
            all.transform.SetParent(panel, false);
            ((RectTransform)all.transform).anchoredPosition = new(0, 200);
            var picker = all.AddComponent<ModelPicker>();
            (picker.font, picker.body, picker.changed) = (font, body, changed);
            picker.Build();
            return picker;
        }

        void Build()
        {
            man = MakeButton("MAN", new(-84, 148), 162, () => Become(false));
            woman = MakeButton("WOMAN", new(84, 148), 162, () => Become(true));
            Mark();
            Words("YOUR OWN 3D MODEL", 24, new(0, 100), new(Width, 32), TextAnchor.MiddleLeft, transform);
            MakeButton("CHOOSE A FILE", new(0, 58), 330, AskForFile);
            MakeButton("<", new(-147, 14), 36, () => Step(-1));
            MakeButton(">", new(147, 14), 36, () => Step(1));
            worn = Words("", 18, new(0, 14), new(250, 36), TextAnchor.MiddleCenter, transform);
            message = Words("", 15, new(0, -40), new(Width, 60), TextAnchor.UpperLeft, transform);
            message.color = new Color(0.75f, 0.78f, 0.84f);
            body.ModelReady += Ready;
        }

        void OnDestroy()
        {
            if (body != null) body.ModelReady -= Ready;
        }

        void OnEnable()
        {
            if (worn == null) return;
            ShowName(Hint);
            Mark();
        }

        const string Hint = "GLB or VRM, with a human skeleton. In first person you still see the cyborg's arms.";

        void Start() => ShowName(Hint);

        void ShowName(string text)
        {
            string name = MyModels.Current;
            worn.text = name == "" ? "CYBORG" : Path.GetFileNameWithoutExtension(name);
            message.text = text;
        }

        void AskForFile()
        {
            string file = FilePicker.Ask("Choose your 3D model", "3D models (GLB, VRM)", "*.glb;*.vrm");
            if (file == null) return;
            try
            {
                Wear(MyModels.Add(file));
            }
            catch (Exception wrong) when (wrong is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                message.text = wrong.Message;
            }
        }

        // The cyborg comes first, then your files.
        void Step(int way)
        {
            var names = MyModels.Names;
            int now = Array.IndexOf(names, MyModels.Current) + 1, count = names.Length + 1;
            if (count == 1)
            {
                message.text = "You have no model yet. Choose a file first.";
                return;
            }
            now = (now + way + count) % count;
            Wear(now == 0 ? "" : names[now - 1]);
        }

        void Wear(string name)
        {
            MyModels.Current = name;
            PlayerPrefs.Save();
            ShowName(name == "" ? Hint : "Loading ...");
            changed();
        }

        void Ready(string problem)
        {
            if (problem != null)
            {
                MyModels.Current = "";
                PlayerPrefs.Save();
            }
            ShowName(problem ?? (body.ModelHasBones ? "It moves like the cyborg." : "No human skeleton found, so it can't move its arms and legs."));
        }

        void Become(bool isWoman)
        {
            CharacterLook.IsWoman = isWoman;
            PlayerPrefs.Save();
            Mark();
            changed();
        }

        // The chosen one has the color of the menus.
        void Mark()
        {
            var usual = new Color(0.2f, 0.21f, 0.26f);
            (man.color, woman.color) = CharacterLook.IsWoman ? (usual, Accent.Now) : (Accent.Now, usual);
        }

        Image MakeButton(string text, Vector2 place, float width, Action click)
        {
            var back = new GameObject(text, typeof(RectTransform)).AddComponent<Image>();
            back.transform.SetParent(transform, false);
            (back.rectTransform.anchoredPosition, back.rectTransform.sizeDelta, back.color) = (place, new(width, 36), new Color(0.2f, 0.21f, 0.26f));
            back.gameObject.AddComponent<Button>().onClick.AddListener(() => click());
            Words(text, 18, Vector2.zero, new(width, 36), TextAnchor.MiddleCenter, back.transform);
            return back;
        }

        Text Words(string text, int size, Vector2 place, Vector2 space, TextAnchor side, Transform parent)
        {
            var words = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            words.transform.SetParent(parent, false);
            (words.rectTransform.anchoredPosition, words.rectTransform.sizeDelta) = (place, space);
            (words.text, words.font, words.fontSize, words.alignment, words.color, words.raycastTarget) = (text, font, size, side, Color.white, false);
            return words;
        }
    }
}
