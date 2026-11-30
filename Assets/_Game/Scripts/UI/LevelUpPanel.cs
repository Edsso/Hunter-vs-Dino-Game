using System.Collections.Generic;
using HunterVsDino.Core;
using HunterVsDino.Players;
using HunterVsDino.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterVsDino.UI
{
    /// <summary>
    /// Level-up screen for the local hunter: pauses the run, offers 3 upgrades from the pool and
    /// applies the one picked (click, keys 1-3, or gamepad/keyboard navigation + submit).
    /// Several pending level-ups are shown one after another.
    /// </summary>
    public class LevelUpPanel : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private UpgradePool pool;
        [SerializeField] private GameObject root;
        [SerializeField] private TMPro.TMP_Text titleLabel;
        [SerializeField] private UpgradeCard[] cards;
        [Tooltip("Ignore input for a moment so a held attack/submit key doesn't pick by accident.")]
        [SerializeField] private float inputDelay = 0.35f;

        [Header("Milestone moment")]
        [Tooltip("Full-screen flash in the XP accent color.")]
        [SerializeField] private UnityEngine.UI.Image flash;

        [Header("Reroll (DNA shop)")]
        [SerializeField] private MetaProgression meta;
        [SerializeField] private UnityEngine.UI.Button rerollButton;
        [SerializeField] private TMPro.TMP_Text rerollLabel;

        private Player player;
        private List<UpgradeChoice> choices = new();
        /// <summary>Cards currently on screen (empty when closed).</summary>
        public IReadOnlyList<UpgradeChoice> CurrentChoices => root.activeSelf ? choices : System.Array.Empty<UpgradeChoice>();
        private float acceptInputAt;

        private void Awake()
        {
            root.SetActive(false);
            if (rerollButton != null) rerollButton.onClick.AddListener(Reroll);
        }

        /// <summary>Swap the 3 cards for new ones (uses one of the run's rerolls).</summary>
        public void Reroll()
        {
            if (!root.activeSelf || Time.unscaledTime < acceptInputAt || meta == null || !meta.UseReroll()) return;
            HunterVsDino.Audio.AudioManager.Play(HunterVsDino.Audio.SfxId.UiSelect);
            ShowChoices(player.GetComponent<PlayerUpgrades>().RollChoices(pool, cards.Length));
            foreach (var c in cards)
            {
                if (!c.gameObject.activeSelf) continue;
                var tr = c.transform;
                StartCoroutine(Ease.Tween(0.2f, t => tr.localScale = Vector3.one * t, Ease.OutBack));
            }
            SetCardsInteractable(true);
        }

        private void ShowChoices(List<UpgradeChoice> list)
        {
            choices = list;
            for (int i = 0; i < cards.Length; i++)
            {
                if (i < choices.Count) cards[i].Show(choices[i], i, Pick);
                else cards[i].Hide();
            }
            RefreshReroll();
        }

        private void RefreshReroll()
        {
            if (rerollButton == null) return;
            int left = meta != null ? meta.RerollsLeft : 0;
            rerollButton.gameObject.SetActive(left > 0);
            if (rerollLabel != null) rerollLabel.text = $"Trocar cartas ({left})  ·  R / Y";
        }

        private void OnEnable() => gameManager.StateChanged += OnStateChanged;
        private void OnDisable() => gameManager.StateChanged -= OnStateChanged;

        // The run can end while the screen is open (e.g. the boss dies to a lingering projectile): close it.
        private void OnStateChanged(RunState state)
        {
            if ((state == RunState.GameOver || state == RunState.Victory) && root.activeSelf)
            {
                root.SetActive(false);
                foreach (var c in cards) c.Hide();
            }
        }

        private void Update()
        {
            if (player == null && PlayerRegistry.All.Count > 0) Bind(PlayerRegistry.All[0]);

            // A level-up that happened while another screen was open waits here.
            if (!root.activeSelf && player != null && player.Experience.PendingLevelUps > 0
                && gameManager.State == RunState.Playing)
                Open();

            if (root.activeSelf) HandleHotkeys();
        }

        private void Bind(Player p)
        {
            player = p;
            player.Experience.LeveledUp += OnLeveledUp;
        }

        private void OnDestroy()
        {
            if (player != null) player.Experience.LeveledUp -= OnLeveledUp;
        }

        private void OnLeveledUp(int level)
        {
            if (!root.activeSelf) Open();
        }

        private void Open()
        {
            if (player.IsDead || gameManager.State != RunState.Playing) return;
            if (!gameManager.EnterLevelUp()) return;

            choices = player.GetComponent<PlayerUpgrades>().RollChoices(pool, cards.Length);
            if (choices.Count == 0)
            {
                // Nothing to offer: spend the level and carry on.
                player.Experience.ConsumePendingLevelUp();
                gameManager.ExitLevelUp();
                return;
            }

            ShowChoices(choices);

            titleLabel.text = $"NÍVEL {player.Experience.Level - player.Experience.PendingLevelUps + 1}!";
            root.SetActive(true);
            acceptInputAt = Time.unscaledTime + inputDelay;
            SetCardsInteractable(false);
            StartCoroutine(PlayMoment());
            HunterVsDino.Audio.AudioManager.Play(HunterVsDino.Audio.SfxId.LevelUp);
            HunterVsDino.FX.ParticleFX.Confetti((Vector2)player.transform.position + Vector2.down * 0.5f);
        }

        /// <summary>Flash → banner pops in (OutBack) → cards pop in one after another. All unscaled.</summary>
        private System.Collections.IEnumerator PlayMoment()
        {
            if (flash != null)
            {
                flash.raycastTarget = false;
                StartCoroutine(Ease.Tween(0.12f, t => flash.color = Palette.AccentXP.WithAlpha(0.6f * (1f - t)), Ease.OutCubic));
            }

            var title = titleLabel.transform;
            title.localScale = Vector3.zero;
            foreach (var c in cards) c.transform.localScale = Vector3.zero;

            yield return new WaitForSecondsRealtime(0.05f);
            StartCoroutine(Ease.Tween(0.35f, t => title.localScale = Vector3.one * t, Ease.OutBack));

            foreach (var c in cards)
            {
                if (!c.gameObject.activeSelf) continue;
                var tr = c.transform;
                StartCoroutine(Ease.Tween(0.25f, t => tr.localScale = Vector3.one * t, Ease.OutBack));
                yield return new WaitForSecondsRealtime(0.06f);
            }
        }

        private void SetCardsInteractable(bool value)
        {
            foreach (var c in cards) c.Button.interactable = value;
            if (value && choices.Count > 0) cards[0].Button.Select();
        }

        private void HandleHotkeys()
        {
            if (Time.unscaledTime < acceptInputAt) return;
            if (!cards[0].Button.interactable) SetCardsInteractable(true);

            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.rKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame)) { Reroll(); return; }
            if (kb == null) return;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) PickIndex(0);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) PickIndex(1);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) PickIndex(2);
        }

        /// <summary>Pick a card by position (hotkeys 1-3, debug autopilot).</summary>
        public void PickIndex(int index)
        {
            if (index < choices.Count) Pick(choices[index]);
        }

        private void Pick(UpgradeChoice choice)
        {
            if (!root.activeSelf || Time.unscaledTime < acceptInputAt || choice == null) return;

            HunterVsDino.Audio.AudioManager.Play(choice.Kind == UpgradeKind.Evolution ? HunterVsDino.Audio.SfxId.Evolution : HunterVsDino.Audio.SfxId.UiSelect);
            player.GetComponent<PlayerUpgrades>().Apply(choice);
            player.Experience.ConsumePendingLevelUp();

            root.SetActive(false);
            foreach (var c in cards) c.Hide();
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            gameManager.ExitLevelUp();
            // If more level-ups are pending, Update() opens the screen again next frame.
        }
    }
}
