using UnityEditor;
using UnityEditor.SceneManagement;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// The Play button always starts the game with its start menu, no matter which scene is open. To start in the open
    /// scene instead, click "Overclock Mall > Play Starts With The Menu", so that the tick goes away.
    /// </summary>
    [InitializeOnLoad]
    static class MenuFirst
    {
        const string Item = "Overclock Mall/Play Starts With The Menu", Key = "OverclockMall.MenuFirst";

        static MenuFirst() => EditorApplication.delayCall += Apply; // at once would be too early: Unity still loads the files

        static bool IsOn
        {
            get => EditorPrefs.GetBool(Key, true);
            set => EditorPrefs.SetBool(Key, value);
        }

        static void Apply() => EditorSceneManager.playModeStartScene =
            IsOn ? AssetDatabase.LoadAssetAtPath<SceneAsset>($"Assets/Scenes/{Backrooms.GameChoice.StartScene}.unity") : null;

        [MenuItem(Item)]
        static void Switch()
        {
            IsOn = !IsOn;
            Apply();
        }

        [MenuItem(Item, true)]
        static bool Tick()
        {
            Menu.SetChecked(Item, IsOn);
            return true;
        }
    }
}
