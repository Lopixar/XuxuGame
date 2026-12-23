using UnityEditor;
using UnityEditor.SceneManagement;

// Pressing Play in the editor always starts in the main menu, whatever scene is open.
[InitializeOnLoad]
public static class StartInMainMenu
{
    static StartInMainMenu()
    {
        EditorApplication.delayCall += Apply;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                Apply();
            }
        };
    }

    private static void Apply()
    {
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");
    }
}
