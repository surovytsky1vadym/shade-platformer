using System.IO;
using UnityEditor;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>
    /// Creates the particle / glow materials as assets under Art/FX/Materials. They are referenced by the
    /// particle renderers, so their shaders are always included in builds (no Shader.Find at runtime).
    /// </summary>
    public static class FxMaterials
    {
        public const string Dir = "Assets/Shade/Art/FX/Materials/";

        /// <summary>Alpha-blended material with the given FX/World sprite texture (e.g. "FX/soft_dot").</summary>
        public static Material Alpha(string texture) => Get("FX_" + Path.GetFileName(texture), texture, "Sprites/Default", false);

        /// <summary>Additive material (glows): colour of the SpriteRenderer is added to the scene.</summary>
        public static Material Additive(string texture) => Get("FX_" + Path.GetFileName(texture) + "_Additive", texture, "Legacy Shaders/Particles/Additive", true);

        private static Material Get(string name, string texture, string shaderName, bool additive)
        {
            Directory.CreateDirectory(Dir);
            string path = Dir + name + ".mat";
            Shader shader = Shader.Find(shaderName) ?? Shader.Find("Sprites/Default");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(PrefabFactory.ArtDir + texture + ".png");
            if (additive && mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
