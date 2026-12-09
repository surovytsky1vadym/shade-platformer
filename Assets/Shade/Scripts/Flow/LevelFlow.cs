using System.Collections;
using Shade.Level;
using Shade.Player;
using Shade.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shade.Flow
{
    /// <summary>
    /// Per-level game loop: title card and HUD at the start, pause (Esc), restart (R), and the transition
    /// to the next scene when the goal gate is reached. Added to every level scene by the level builder.
    /// </summary>
    public class LevelFlow : MonoBehaviour
    {
        [Tooltip("Name shown after 'Рівень N —'.")]
        public string levelTitle = "";

        private GameSession _session;
        private ScreenFade _fade;
        private PauseMenu _pause;
        private DeathScreen _death;
        private RespawnSystem _respawn;
        private bool _transitioning;

        public bool IsPaused { get; private set; }
        /// <summary>True while the death screen is shown (pause and restart keys are ignored).</summary>
        public bool IsDeathScreenOpen => _death != null && _death.IsOpen;

        private void Awake()
        {
            _session = GameSession.Instance;
            Time.timeScale = 1f;

            string title = $"Рівень {Mathf.Max(1, _session.LevelNumber)} — {levelTitle}";
            Canvas canvas = UiFactory.CreateCanvas("FlowUi", 100, transform);
            LevelHud.Create(canvas.transform, title);
            CheckpointArrow.Create(canvas.transform);
            TitleCard card = TitleCard.Create(canvas.transform, title);
            _pause = PauseMenu.Create(canvas.transform);
            _death = DeathScreen.Create(canvas.transform);
            _fade = ScreenFade.Create(canvas.transform, 1f);

            _pause.ResumeChosen += Resume;
            _pause.RestartChosen += Restart;
            _pause.QuitChosen += QuitToMenu;
            _death.RetryChosen += Retry;
            _death.QuitChosen += QuitToMenu;
            _session.BeginLevel();
            StartCoroutine(Intro(card));
        }

        private void OnEnable() => LevelGoal.Reached += OnGoalReached;

        private void OnDisable() => LevelGoal.Reached -= OnGoalReached;

        private void Start()
        {
            _respawn = RespawnSystem.Instance;
            if (_respawn == null) return;
            _respawn.Respawned += _session.RegisterDeath;
            _respawn.DeathScreenRequested += ShowDeathScreen;
        }

        private void OnDestroy()
        {
            if (_respawn != null)
            {
                _respawn.Respawned -= _session.RegisterDeath;
                _respawn.DeathScreenRequested -= ShowDeathScreen;
            }
            if (IsPaused) Time.timeScale = 1f;
        }

        private IEnumerator Intro(TitleCard card)
        {
            StartCoroutine(_fade.FadeTo(0f, 0.5f));
            yield return card.Play();
        }

        private void Update()
        {
            if (_transitioning || IsDeathScreenOpen) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { if (IsPaused) Resume(); else Pause(); }
            else if (Input.GetKeyDown(KeyCode.R)) Restart();
        }

        private void ShowDeathScreen()
        {
            if (_transitioning) return;
            if (IsPaused) Resume();
            _session.TimerRunning = false;
            _death.Open();
        }

        /// <summary>Death screen "retry": respawn at the last checkpoint with full hearts (counts the death once).</summary>
        public void Retry()
        {
            if (_transitioning || !IsDeathScreenOpen) return;
            _death.Close();
            _session.TimerRunning = true;
            if (_respawn != null) _respawn.ConfirmRespawn();
            PlayerController p = PlayerController.Active;
            if (p != null && p.Input != null) { p.Input.ConsumeJump(); p.Input.ConsumeDash(); p.Input.ConsumeAction(); }
        }

        public void Pause()
        {
            if (IsDeathScreenOpen) return;
            IsPaused = true;
            Time.timeScale = 0f;
            _pause.Open();
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            _pause.Close();
            // A key pressed while paused must not become a buffered jump after resuming.
            PlayerController p = PlayerController.Active;
            if (p != null && p.Input != null) { p.Input.ConsumeJump(); p.Input.ConsumeDash(); p.Input.ConsumeAction(); }
        }

        /// <summary>Leaving the level: closes the pause overlay and stops the player counting deaths or reacting to input.</summary>
        private void BeginTransition()
        {
            _transitioning = true;
            IsPaused = false;
            _pause.Close();
            _death.Close();
            if (_respawn != null) _respawn.Respawned -= _session.RegisterDeath;
            PlayerController p = PlayerController.Active;
            if (p != null) p.InputEnabled = false;
        }

        public void Restart()
        {
            if (_transitioning) return;
            BeginTransition();
            StartCoroutine(SceneTransition.Load(_fade, SceneManager.GetActiveScene().buildIndex, 0.3f));
        }

        private void QuitToMenu()
        {
            if (_transitioning) return;
            BeginTransition();
            _session.TimerRunning = false;
            StartCoroutine(SceneTransition.Load(_fade, Mathf.Max(0, LevelCatalog.IndexOf(LevelCatalog.TitleScene)), 0.4f));
        }

        private void OnGoalReached(LevelGoal goal)
        {
            if (_transitioning) return;
            _transitioning = true;
            _session.TimerRunning = false;
            PlayerController p = PlayerController.Active;
            if (p != null) p.InputEnabled = false;
            int next = LevelCatalog.NextIndex(SceneManager.GetActiveScene().buildIndex);
            StartCoroutine(AfterGoal(next));
        }

        private IEnumerator AfterGoal(int next)
        {
            yield return new WaitForSeconds(0.5f); // let the player take in the gate before the fade
            yield return SceneTransition.Load(_fade, next, 0.8f);
        }
    }
}
