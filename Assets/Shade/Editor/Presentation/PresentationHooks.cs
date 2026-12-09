using Shade.Enemies;
using Shade.Level;
using Shade.Player;
using Shade.Presentation;
using UnityEditor;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>
    /// Registers the feedback / environment VFX into the prefab and level builders. Everything is built from
    /// code, so rebuilding prefabs and scenes reproduces the effects. Sorting: ambience -20..-60, glows -1..-4,
    /// after-images 9, flash 11, player FX 11..14.
    /// </summary>
    [InitializeOnLoad]
    public static class PresentationHooks
    {
        static PresentationHooks()
        {
            PrefabFactory.PrefabHooks.Add(OnPrefab);
            LevelBuilder.SceneHooks.Add(OnScene);
        }

        private static void OnPrefab(string name, GameObject root)
        {
            if (root.GetComponent<PlayerController>() != null) PlayerFxBuilder.Player(root);
            else if (root.GetComponent<BaseEnemy>() != null) PlayerFxBuilder.Enemy(root);
            else if (name == "Checkpoint") EnvironmentFxBuilder.Checkpoint(root);
            else if (name == "Goal") EnvironmentFxBuilder.Goal(root);
            else if (name == "Sign") EnvironmentFxBuilder.Sign(root);
            else if (name == "PaperLantern") EnvironmentFxBuilder.PaperLantern(root);
        }

        private static void OnScene(string levelName, LevelBuilder.LevelData data, Transform root)
        {
            GameObject cam = GameObject.Find("Main Camera");
            if (cam == null) return;
            if (cam.GetComponent<CameraShake>() == null) cam.AddComponent<CameraShake>();
            EnvironmentFxBuilder.Ambient(cam.transform);
        }
    }
}
