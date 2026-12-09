using Shade.Core;
using UnityEditor;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>Creates layers/tags and the 2D collision matrix the framework expects.</summary>
    public static class ProjectSetup
    {
        private static readonly (int index, string name)[] RequiredLayers =
        {
            (6, Layers.Solid), (7, Layers.Player), (8, Layers.Enemy), (9, Layers.Hazard)
        };

        [MenuItem("Shade/Setup Project")]
        public static void Run()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            foreach (var (index, name) in RequiredLayers)
                layers.GetArrayElementAtIndex(index).stringValue = name;
            tagManager.ApplyModifiedPropertiesWithoutUndo();

            int solid = 6, player = 7, enemy = 8, hazard = 9;
            for (int a = 0; a < 32; a++)
            for (int b = 0; b < 32; b++)
                Physics2D.IgnoreLayerCollision(a, b, false);
            // Player and enemies only physically collide with level geometry; contacts are overlap queries.
            Physics2D.IgnoreLayerCollision(player, enemy, true);
            Physics2D.IgnoreLayerCollision(enemy, enemy, true);
            Physics2D.IgnoreLayerCollision(player, hazard, true);
            Physics2D.IgnoreLayerCollision(enemy, hazard, true);
            Physics2D.IgnoreLayerCollision(hazard, hazard, true);
            Physics2D.IgnoreLayerCollision(solid, hazard, true);

            Object physics2D = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset")[0];
            EditorUtility.SetDirty(physics2D);

            PlayerSettings.companyName = "KSE Unity Product Lab";
            PlayerSettings.productName = "Shade";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            AssetDatabase.SaveAssets();
            Debug.Log("[Shade] Project setup done (layers, collision matrix, player settings).");
        }
    }
}
