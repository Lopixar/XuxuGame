using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The look of the main menu (font, colors, panels and buttons) for the rest of the game.
public static class UiStyle
{
    public static readonly Color Brown = new Color32(84, 26, 6, 255);
    private static readonly Color32 LetterTop = new Color32(255, 244, 176, 255);
    private static readonly Color32 LetterBottom = new Color32(255, 184, 70, 255);

    private static TMP_FontAsset font;
    private static Material outlined;

    public static Sprite Load(string name)
    {
        return Resources.Load<Sprite>("UI/" + name);
    }

    private static void CreateFont()
    {
        if (font != null && outlined != null)
        {
            return;
        }

        ShaderUtilities.GetShaderPropertyIDs();
        font = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("UI/LilitaOne"));
        // Same shader as the TextMeshPro default font, so it is always included in builds.
        font.material.shader = TMP_Settings.defaultFontAsset.material.shader;

        outlined = new Material(font.material);
        outlined.EnableKeyword(ShaderUtilities.Keyword_Outline);
        outlined.SetColor(ShaderUtilities.ID_OutlineColor, Brown);
        outlined.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
        outlined.SetFloat(ShaderUtilities.ID_FaceDilate, 0.2f);
        outlined.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        outlined.SetColor(ShaderUtilities.ID_UnderlayColor, Brown);
        outlined.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.5f);
        outlined.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.4f);
    }

    // Golden letters with a brown edge, like the logo. For buttons, titles and the HUD.
    public static void Title(TMP_Text text)
    {
        CreateFont();
        text.font = font;
        text.fontSharedMaterial = outlined;
        text.color = Color.white;
        text.enableVertexGradient = true;
        text.colorGradient = new VertexGradient(LetterTop, LetterTop, LetterBottom, LetterBottom);
        text.UpdateMeshPadding();
    }

    // Brown letters, for long texts on the cream panels.
    public static void Body(TMP_Text text)
    {
        CreateFont();
        text.font = font;
        text.fontSharedMaterial = font.material;
        text.enableVertexGradient = false;
        text.color = Brown;
        text.UpdateMeshPadding();
    }

    // Shrinks the text if it does not fit its box.
    public static void Fit(TMP_Text text, float maxSize)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = 14f;
        text.fontSizeMax = maxSize;
    }

    // "panel" (cream), "button" (gold), "wood" or "disabled". Bigger "thinness" = thinner frame.
    public static void Skin(Image image, string name, float thinness = 1.6f)
    {
        image.sprite = Load(name);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = thinness;
        image.color = Color.white;
    }
}
