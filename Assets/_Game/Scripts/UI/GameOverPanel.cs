using HunterVsDino.Audio;
using HunterVsDino.Core;
using HunterVsDino.Players;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterVsDino.UI
{
    /// <summary>
    /// End-of-run screen for both outcomes: death ("devorado") and victory (T-Rex down).
    /// The banner pops in as a moment; then the run's numbers (time, level, kills, tames, DNA, record).
    /// Jogar de novo (button, R, gamepad Start) reloads a clean run; Menu goes back to the title.
    /// </summary>
    public class GameOverPanel : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameObject root;
        [SerializeField] private TMPro.TMP_Text titleLabel;
        [SerializeField] private TMPro.TMP_Text timeLabel;
        [SerializeField] private UnityEngine.UI.Button restartButton;
        [SerializeField] private UnityEngine.UI.Button menuButton;
        [SerializeField] private RunStats runStats;
        [SerializeField] private TMPro.TMP_Text summaryLabel;

        [Header("Texts")]
        [SerializeField] private string defeatTitle = "VOCÊ FOI DEVORADO";
        [SerializeField] private string victoryTitle = "O T-REX CAIU!";

        private float bestBefore;

        private void Awake()
        {
            root.SetActive(false);
            if (restartButton != null) restartButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); gameManager.Restart(); });
            if (menuButton != null) menuButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); gameManager.QuitToMenu(); });
            bestBefore = SaveSystem.Data.bestTimeSeconds; // read before this run is saved
        }

        private void OnEnable() => gameManager.StateChanged += OnStateChanged;
        private void OnDisable() => gameManager.StateChanged -= OnStateChanged;

        private void OnStateChanged(RunState state)
        {
            bool victory = state == RunState.Victory;
            bool show = victory || state == RunState.GameOver;
            if (!show) { root.SetActive(false); return; }
            root.SetActive(true);

            if (titleLabel != null)
            {
                titleLabel.text = victory ? victoryTitle : defeatTitle;
                titleLabel.color = victory ? Palette.Ally : Palette.Gold;
                var tr = titleLabel.transform;
                tr.localScale = Vector3.zero;
                StartCoroutine(Ease.Tween(0.45f, t => tr.localScale = Vector3.one * t, Ease.OutBack));
            }

            float t = gameManager.Timer.Elapsed;
            string time = $"{Mathf.FloorToInt(t / 60f):00}:{Mathf.FloorToInt(t % 60f):00}";
            int level = PlayerRegistry.All.Count > 0 ? PlayerRegistry.All[0].Experience.Level : FindAnyObjectByType<Player>()?.Experience.Level ?? 1;
            bool record = t > bestBefore + 0.5f;
            timeLabel.text = (victory ? $"Caçada completa em {time}" : $"Você sobreviveu {time}") +
                             $"   ·   Nível {level}" +
                             (record ? $"   <color=#{ColorUtility.ToHtmlStringRGB(Palette.Gold)}>NOVO RECORDE!</color>" : "");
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
                sb.Append($"\n<size=80%><color=#{ColorUtility.ToHtmlStringRGB(Palette.DNA)}>");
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
