using System;
using HunterVsDino.Players;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HunterVsDino.Core
{
    public enum RunState
    {
        Playing,
        LevelUp,
        GameOver,
        Victory,
        Paused
    }

    /// <summary>
    /// Owns the run state machine (playing, level up, game over, victory) and pausing.
    /// It watches the players through <see cref="PlayerRegistry"/>: the run ends when no hunter is left alive.
    /// Only this class writes Time.timeScale, so pauses never fight each other.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private RunTimer runTimer;

        public RunState State { get; private set; } = RunState.Playing;
        public RunTimer Timer => runTimer;

        /// <summary>Game speed while playing (debug x10 sets this).</summary>
        public float PlaySpeed
        {
            get => playSpeed;
            set
            {
                playSpeed = Mathf.Max(0f, value);
                if (State == RunState.Playing) Time.timeScale = playSpeed;
            }
        }

        public event Action<RunState> StateChanged;

        private float playSpeed = 1f;
        private bool sawPlayers;
        private float hitStopUntil;

        [Tooltip("Game speed during a hit-stop (fraction of normal).")]
        [SerializeField, Range(0f, 1f)] private float hitStopSpeed = 0.05f;

        private void OnEnable() => Feel.HitStopRequested += OnHitStop;
        private void OnDisable() => Feel.HitStopRequested -= OnHitStop;

        private void Start()
        {
            SetState(RunState.Playing);
            SceneFader.FadeIn();
        }

        private void OnHitStop(float seconds)
        {
            if (State != RunState.Playing) return;
            hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + seconds);
        }

        private void Update()
        {
            if (State != RunState.Playing) return;

            // Hit-stop: near-freeze for a few real-time milliseconds, then back to play speed.
            Time.timeScale = Time.unscaledTime < hitStopUntil ? playSpeed * hitStopSpeed : playSpeed;

            int alive = PlayerRegistry.All.Count;
            if (alive > 0) sawPlayers = true;
            else if (sawPlayers) GameOver();
        }

        /// <summary>Pause for the upgrade choice. Returns false if the run can't pause now.</summary>
        public bool EnterLevelUp()
        {
            if (State != RunState.Playing) return false;
            SetState(RunState.LevelUp);
            return true;
        }

        public void ExitLevelUp()
        {
            if (State == RunState.LevelUp) SetState(RunState.Playing);
        }

        public void GameOver()
        {
            if (State == RunState.GameOver) return;
            runTimer.Pause();
            SetState(RunState.GameOver);
        }

        public void Victory()
        {
            if (State == RunState.GameOver || State == RunState.Victory) return;
            runTimer.Pause();
            SetState(RunState.Victory);
        }

        /// <summary>Pause menu (only from normal play).</summary>
        public bool Pause()
        {
            if (State != RunState.Playing) return false;
            SetState(RunState.Paused);
            return true;
        }

        public void Resume()
        {
            if (State == RunState.Paused) SetState(RunState.Playing);
        }

        /// <summary>Fresh run: reload the game scene (no leftover state), with a fade.</summary>
        public void Restart() => SceneFader.Load(SceneManager.GetActiveScene().name);

        public void QuitToMenu() => SceneFader.Load(SceneFader.MenuScene);

        private void SetState(RunState state)
        {
            State = state;
            Time.timeScale = state == RunState.Playing ? playSpeed : 0f;
            StateChanged?.Invoke(state);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}
