using Shade.Audio;
using Shade.Enemies;
using Shade.Level;
using Shade.Player;
using UnityEditor;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>
    /// Attaches the audio listeners to prefabs through <see cref="PrefabFactory.PrefabHooks"/>. Gameplay
    /// prefabs get components that only subscribe to events; the music, ambience and UI sounds are scene-level and
    /// created at runtime by <see cref="SceneAudio"/>, so no scene builder hook is needed.
    /// </summary>
    [InitializeOnLoad]
    public static class AudioHooks
    {
        static AudioHooks() => PrefabFactory.PrefabHooks.Add(OnPrefab);

        private static void OnPrefab(string name, GameObject root)
        {
            if (root.GetComponent<PlayerController>() != null) Ensure<PlayerAudio>(root);
            else if (root.GetComponent<BaseEnemy>() != null) Ensure<EnemyAudio>(root);
            else if (root.GetComponent<Checkpoint>() != null) Ensure<CheckpointAudio>(root);
            else if (root.GetComponent<TimedSpikeTrap>() != null) Ensure<TrapAudio>(root);
            else if (root.GetComponent<CrumblingPlatform>() != null) Ensure<CrumbleAudio>(root);
            else if (root.GetComponent<Saw>() != null)
            {
                var loop = Ensure<AudioLoop>(root);
                loop.id = SoundId.SawLoop;
                loop.spatial = true;
                loop.alwaysOn = true;
            }
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }
    }
}
