using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shade.Flow
{
    /// <summary>
    /// Persistent run state: total time and deaths across levels. Created lazily the first time anything
    /// asks for <see cref="Instance"/>, so any scene can be played directly from the Editor.
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        private static GameSession _instance;

        public static GameSession Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<GameSession>();
                    if (_instance == null)
                    {
                        var go = new GameObject("GameSession");
                        _instance = go.AddComponent<GameSession>();
                    }
                    if (Application.isPlaying) DontDestroyOnLoad(_instance.gameObject);
                }
                return _instance;
            }
        }

        public float TotalTime { get; private set; }
        public int Deaths { get; private set; }
        /// <summary>Deaths since the current level was (re)started.</summary>
        public int LevelDeaths { get; private set; }
        public bool TimerRunning { get; set; }

        /// <summary>Build-order level number of the active scene (0 when it is not a level).</summary>
        public int LevelNumber => LevelCatalog.LevelNumber(SceneManager.GetActiveScene().buildIndex);

        public event Action DeathRegistered;

        private void Update()
        {
            if (TimerRunning) TotalTime += Time.deltaTime;
        }

        /// <summary>Forgets the previous run (called when a new game starts).</summary>
        public void ResetRun()
        {
            TotalTime = 0f;
            Deaths = 0;
            LevelDeaths = 0;
            TimerRunning = false;
        }

        public void BeginLevel()
        {
            LevelDeaths = 0;
            TimerRunning = true;
        }

        public void RegisterDeath()
        {
            Deaths++;
            LevelDeaths++;
            DeathRegistered?.Invoke();
        }
    }
}
