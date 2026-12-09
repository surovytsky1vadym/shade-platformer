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
    /// Listens for the goal gate and the pause menu (its public events plus IsOpen) and the title start key.
    /// Lives in the scene, so it disappears with it.
    /// </summary>
    public class SceneAudioWatcher : MonoBehaviour
    {
        private PauseMenu _pause;
        private bool _pauseWasOpen;
        private bool _titleStarted;
        private bool _isTitle;

        private void OnEnable() => LevelGoal.Reached += OnGoal;

        private void OnDisable()
        {
            LevelGoal.Reached -= OnGoal;
            if (_pause != null) _pause.RestartChosen -= OnConfirm;
            if (_pause != null) _pause.QuitChosen -= OnConfirm;
            AudioService.MusicDuck = 1f;
        }

        private void Start()
        {
            _isTitle = FindFirstObjectByType<TitleScreen>() != null;
            _pause = FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
            if (_pause != null)
            {
                _pause.RestartChosen += OnConfirm;
                _pause.QuitChosen += OnConfirm;
            }
        }

        private void OnGoal(LevelGoal goal) => AudioService.Play(SoundId.GoalReached);
        private void OnConfirm() => AudioService.Play(SoundId.UiConfirm);

        private void Update()
        {
            if (_pause != null)
            {
                bool open = _pause.IsOpen;
                if (open != _pauseWasOpen)
                {
                    _pauseWasOpen = open;
                    AudioService.Play(open ? SoundId.UiOpen : SoundId.UiClose);
                    AudioService.MusicDuck = open ? 0.4f : 1f;
                }
                else if (open && (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.UpArrow) ||
                                  Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.W)))
                    AudioService.Play(SoundId.UiSelect);
            }

            if (_isTitle && !_titleStarted &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)))
            {
                _titleStarted = true;
                AudioService.Play(SoundId.TitleStart);
            }
        }
    }
}
