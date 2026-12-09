using Shade.UI;
using UnityEditor;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>Creates Resources/UiTheme.asset: the pixel font and the UI ornament sprites used by UiFactory.</summary>
    public static class UiThemeBuilder
    {
        private const string FontPath = "Assets/Shade/Fonts/PressStart2P.ttf";
        private const string ThemePath = "Assets/Shade/Resources/UiTheme.asset";

        public static void Build()
        {
            System.IO.Directory.CreateDirectory("Assets/Shade/Resources");
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<UiTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            theme.font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            theme.panel = Load("panel");
            theme.keycap = Load("keycap");
            theme.brush = Load("brush");
            theme.hanko = Load("hanko");
            theme.arrow = Load("arrow");
            theme.lanternIcon = Load("lantern_icon");
            theme.marker = Load("marker");
            theme.keyArrow = Load("keyarrow");
            if (theme.font == null) Debug.LogError("[Shade] UI font missing: " + FontPath);
            EditorUtility.SetDirty(theme);
        }

        private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Shade/Art/UI/{name}.png");
    }
}
