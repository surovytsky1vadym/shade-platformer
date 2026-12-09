using Shade.Flow;
using Shade.Level;
using Shade.UI;
using UnityEngine;

namespace Shade.Audio
{
    /// <summary>
    /// Per-scene audio: chooses music and ambience by scene (Title, Level*, End; other scenes are left alone) and
    /// spawns a <see cref="SceneAudioWatcher"/> that listens to the UI and the level goal.
    /// Created at runtime by <see cref="AudioService"/> on scene load, so no scene builder has to know about it.
    /// </summary>
    public static class SceneAudio
    {
        public static void Apply(string sceneName)
        {
            if (sceneName == LevelCatalog.TitleScene)
            {
                AudioService.SetMusic(SoundId.MusicTheme, 1f, 2.5f);
                AudioService.SetAmbience(2.5f, SoundId.AmbCrickets);
            }
            else if (sceneName == LevelCatalog.EndScene)
            {
                AudioService.SetMusic(SoundId.MusicTheme, 1f, 2.5f);
                AudioService.SetAmbience(2.5f, SoundId.AmbCrickets, SoundId.AmbWind);
            }
            else if (sceneName.StartsWith("Level"))
            {
                AudioService.SetMusic(SoundId.MusicTheme, 0.45f, 2.5f);
                AudioService.SetAmbience(2.5f, SoundId.AmbWind, SoundId.AmbCrickets);
            }
            else return;

            new GameObject("SceneAudioWatcher").AddComponent<SceneAudioWatcher>();
        }
    }

    /// <summary>
    /// Listens for the goal gate, every <see cref="MenuList"/> in the scene (pause, death, end: move / confirm /
    /// open / close sounds from its events) and the title start key. Lives in the scene, so it disappears with it.
    /// </summary>
    public class SceneAudioWatcher : MonoBehaviour
    {
        private MenuList[] _lists = new MenuList[0];
        private int _confirmFrame = -1;
        private bool _titleStarted;
        private bool _isTitle;

        private void OnEnable() => LevelGoal.Reached += OnGoal;

        private void OnDisable()
        {
            LevelGoal.Reached -= OnGoal;
            foreach (MenuList l in _lists)
            {
                if (l == null) continue;
                l.Moved -= OnMoved;
                l.Confirmed -= OnConfirmed;
                l.Opened -= OnOpened;
                l.Closed -= OnClosed;
            }
            AudioService.MusicDuck = 1f;
        }

        private void Start()
        {
            _isTitle = FindFirstObjectByType<TitleScreen>() != null;
            _lists = FindObjectsByType<MenuList>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (MenuList l in _lists)
            {
                l.Moved += OnMoved;
                l.Confirmed += OnConfirmed;
                l.Opened += OnOpened;
                l.Closed += OnClosed;
            }
        }

        private void OnGoal(LevelGoal goal) => AudioService.Play(SoundId.GoalReached);
        private static void OnMoved() => AudioService.Play(SoundId.UiSelect);

        private void OnConfirmed()
        {
            _confirmFrame = Time.frameCount;
            AudioService.Play(SoundId.UiConfirm);
        }

        private static void OnOpened()
        {
            AudioService.Play(SoundId.UiOpen);
            AudioService.MusicDuck = 0.4f;
        }

        private void OnClosed()
        {
            if (_confirmFrame != Time.frameCount) AudioService.Play(SoundId.UiClose); // a confirm already made its sound
            AudioService.MusicDuck = 1f;
        }

        private void Update()
        {
            if (_isTitle && !_titleStarted &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)))
            {
                _titleStarted = true;
                AudioService.Play(SoundId.TitleStart);
            }
        }
    }
}
