using HunterVsDino.Audio;
using HunterVsDino.Core;
using UnityEngine;

namespace HunterVsDino.UI
{
    /// <summary>
    /// Title screen over a live jungle backdrop: game name, DNA total and the main buttons
    /// (Jogar, Loja de DNA, Opções, Sair). Gamepad/keyboard navigation starts on "Jogar".
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform title;
        [SerializeField] private TMPro.TMP_Text dnaLabel;
        [SerializeField] private TMPro.TMP_Text recordLabel;
        [SerializeField] private UnityEngine.UI.Button play, shop, options, quit;
        [SerializeField] private OptionsPanel optionsPanel;
        [Tooltip("The DNA shop screen (step 3.6). Empty = button disabled.")]
        [SerializeField] private GameObject shopPanel;

        private void Start()
        {
            AudioManager.PlayMusic(MusicId.Menu);
            SceneFader.FadeIn();

            play.onClick.AddListener(() => { AudioManager.Play(SfxId.UiSelect); SceneFader.Load(SceneFader.GameScene); });
            options.onClick.AddListener(() => { root.SetActive(false); optionsPanel.Open(); });
            quit.onClick.AddListener(Quit);
            shop.interactable = shopPanel != null;
            if (shopPanel != null) shop.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); shopPanel.SetActive(true); root.SetActive(false); });

            optionsPanel.Closed += () => { root.SetActive(true); options.Select(); };
            RefreshStats();
            play.Select();
            StartCoroutine(Ease.Tween(0.6f, t => title.localScale = Vector3.one * t, Ease.OutBack));
        }

        /// <summary>Back from a sub-screen (shop) to the main buttons.</summary>
        public void ShowMain()
        {
            root.SetActive(true);
            RefreshStats();
            play.Select();
        }

        private void RefreshStats()
        {
            var save = SaveSystem.Data;
            dnaLabel.text = $"DNA  {save.dnaTotal}";
            float best = save.bestTimeSeconds;
            recordLabel.text = save.runsPlayed == 0
                ? "Primeira expedição"
                : $"Recorde {Mathf.FloorToInt(best / 60f):00}:{Mathf.FloorToInt(best % 60f):00}   ·   Vitórias {save.victories}   ·   Expedições {save.runsPlayed}";
        }

        private void Update()
        {
            // Title "breathes" slowly so the screen never looks frozen.
            if (title != null && title.localScale.x > 0.99f)
                title.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 0.8f) * 1.2f);
        }

        private static void Quit()
        {
            AudioManager.Play(SfxId.UiClick);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
