using HunterVsDino.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterVsDino.UI
{
    /// <summary>
    /// End-of-run screen for both outcomes: death ("devorado") and victory (T-Rex down).
    /// Shows the time and restarts the run (button, R on keyboard, or Start on gamepad).
    /// </summary>
    public class GameOverPanel : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameObject root;
        [SerializeField] private TMPro.TMP_Text titleLabel;
        [SerializeField] private TMPro.TMP_Text timeLabel;
        [SerializeField] private UnityEngine.UI.Button restartButton;
        [SerializeField] private RunStats runStats;
        [SerializeField] private TMPro.TMP_Text summaryLabel;

        [Header("Texts")]
        [SerializeField] private string defeatTitle = "VOCÊ FOI DEVORADO";
        [SerializeField] private Color defeatColor = new(0.95f, 0.75f, 0.35f);
        [SerializeField] private string victoryTitle = "O T-REX CAIU!";
        [SerializeField] private Color victoryColor = new(0.55f, 0.95f, 0.45f);

        private void Awake()
        {
            root.SetActive(false);
            if (restartButton != null) restartButton.onClick.AddListener(() => { HunterVsDino.Audio.AudioManager.Play(HunterVsDino.Audio.SfxId.UiClick); gameManager.Restart(); });
        }

        private void OnEnable() => gameManager.StateChanged += OnStateChanged;
        private void OnDisable() => gameManager.StateChanged -= OnStateChanged;

        private void OnStateChanged(RunState state)
        {
            bool victory = state == RunState.Victory;
            bool show = victory || state == RunState.GameOver;
            root.SetActive(show);
            if (!show) return;

            if (titleLabel != null)
            {
                titleLabel.text = victory ? victoryTitle : defeatTitle;
                titleLabel.color = victory ? victoryColor : defeatColor;
            }

            float t = gameManager.Timer.Elapsed;
            string time = $"{Mathf.FloorToInt(t / 60f):00}:{Mathf.FloorToInt(t % 60f):00}";
            timeLabel.text = victory ? $"Caçada completa em {time}" : $"Você sobreviveu {time}";
            if (summaryLabel != null && runStats != null) summaryLabel.text = BuildSummary();
            if (restartButton != null) restartButton.Select();
        }

        private string BuildSummary()
        {
            // The save may be written just before or after this handler runs; count this run once.
            int savedTotal = SaveSystem.Data.dnaTotal + (runStats.IsCommitted ? 0 : runStats.TotalDNA);
            var sb = new System.Text.StringBuilder();
            sb.Append($"Abates {runStats.TotalKills}   ·   Domados {runStats.TotalTames}   ·   DNA +{runStats.TotalDNA} (total {savedTotal})");

            if (runStats.DnaBySpecies.Count > 0)
            {
                sb.Append("\n<size=80%><color=#E8A8FF>");
                bool first = true;
                foreach (var kv in runStats.DnaBySpecies)
                {
                    if (!first) sb.Append("   ");
                    sb.Append($"{kv.Key.displayName} ×{kv.Value}");
                    first = false;
                }
                sb.Append("</color></size>");
            }
            return sb.ToString();
        }

        private void Update()
        {
            if (!root.activeSelf) return;

            // Device input still works while Time.timeScale is 0.
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.rKey.wasPressedThisFrame) ||
                (pad != null && pad.startButton.wasPressedThisFrame))
                gameManager.Restart();
        }
    }
}
