using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Applies the menu style to the interface that is already placed in GameScene.
public static class HudSkin
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Apply;
        SceneManager.sceneLoaded += Apply;
    }

    private static void Apply(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != "GameUI")
            {
                continue;
            }

            foreach (string panel in new[] { "ShopPanel", "CoinsPanel", "HealthPanel" })
            {
                Transform found = root.transform.Find(panel);
                if (found != null)
                {
                    UiStyle.Skin(found.GetComponent<Image>(), "wood");
                }
            }

            foreach (string path in new[] { "CoinsPanel/CoinsText", "HealthPanel/HealthText", "MessageText" })
            {
                Transform found = root.transform.Find(path);
                if (found != null)
                {
                    TMP_Text text = found.GetComponent<TMP_Text>();
                    UiStyle.Title(text);
                    UiStyle.Fit(text, path == "MessageText" ? 44f : 56f);
                    if (path != "MessageText")
                    {
                        // Keep the letters inside the wooden frame.
                        text.margin = new Vector4(20f, 20f, 20f, 20f);
                    }
                }
            }
        }
    }
}
