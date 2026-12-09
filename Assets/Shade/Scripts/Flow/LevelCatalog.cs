using UnityEngine.SceneManagement;

namespace Shade.Flow
{
    /// <summary>
    /// Reads the scene order from Build Settings: Title, Level scenes, End. Nothing is hard-coded to a
    /// number of levels, so adding a level is just adding a scene to the build.
    /// </summary>
    public static class LevelCatalog
    {
        public const string TitleScene = "Title";
        public const string EndScene = "End";

        public static int SceneCount => SceneManager.sceneCountInBuildSettings;

        public static string NameAt(int buildIndex) =>
            buildIndex >= 0 && buildIndex < SceneCount
                ? System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(buildIndex))
                : "";

        public static bool IsLevel(int buildIndex) => NameAt(buildIndex).StartsWith("Level");

        public static int IndexOf(string sceneName)
        {
            for (int i = 0; i < SceneCount; i++)
                if (NameAt(i) == sceneName) return i;
            return -1;
        }

        /// <summary>First scene that is a level (where "start game" goes).</summary>
        public static int FirstLevelIndex()
        {
            for (int i = 0; i < SceneCount; i++)
                if (IsLevel(i)) return i;
            return 0;
        }

        /// <summary>1-based level number counted by build order (0 if the scene is not a level in the build).</summary>
        public static int LevelNumber(int buildIndex)
        {
            if (!IsLevel(buildIndex)) return 0;
            int n = 0;
            for (int i = 0; i <= buildIndex; i++)
                if (IsLevel(i)) n++;
            return n;
        }

        /// <summary>Scene to load after the level: the next one in the build, wrapping to the title.</summary>
        public static int NextIndex(int buildIndex)
        {
            int next = buildIndex + 1;
            if (next >= SceneCount) next = IndexOf(TitleScene);
            return next < 0 ? 0 : next;
        }
    }
}
