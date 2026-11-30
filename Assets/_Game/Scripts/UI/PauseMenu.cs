using HunterVsDino.Audio;
using HunterVsDino.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterVsDino.UI
{
    /// <summary>
    /// Esc / gamepad Start pauses the run: dimmed overlay with Continuar, Opções, Recomeçar, Menu.
    /// Music is turned down while paused.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameObject root;
        [SerializeField] private UnityEngine.UI.Button resume, options, restart, menu;
        [SerializeField] private OptionsPanel optionsPanel;

        private void Awake()
        {
            root.SetActive(false);
            resume.onClick.AddListener(Resume);
            options.onClick.AddListener(() => { root.SetActive(false); optionsPanel.Open(); });
            restart.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); AudioManager.SetMusicDuck(false); gameManager.Restart(); });
            menu.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); AudioManager.SetMusicDuck(false); gameManager.QuitToMenu(); });
            optionsPanel.Closed += () => { if (gameManager.State == RunState.Paused) { root.SetActive(true); options.Select(); } };
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool toggle = (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) ||
                          (pad != null && pad.startButton.wasPressedThisFrame);
            if (!toggle || optionsPanel.IsOpen) return;

            if (gameManager.State == RunState.Playing) Open();
            else if (gameManager.State == RunState.Paused) Resume();
        }

        private void Open()
        {
            if (!gameManager.Pause()) return;
            root.SetActive(true);
            resume.Select();
            AudioManager.Play(SfxId.UiClick);
            AudioManager.SetMusicDuck(true);
        }

        private void Resume()
        {
            root.SetActive(false);
            gameManager.Resume();
            AudioManager.Play(SfxId.UiClick);
            AudioManager.SetMusicDuck(false);
        }
    }
}
