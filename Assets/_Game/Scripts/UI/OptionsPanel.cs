using System;
using System.Collections.Generic;
using HunterVsDino.Audio;
using HunterVsDino.Core;
using UnityEngine;

namespace HunterVsDino.UI
{
    /// <summary>
    /// Options screen shared by the main menu and the pause menu: Master/Music/SFX volume, full screen,
    /// resolution, screen shake and damage numbers. Everything applies immediately and is saved.
    /// </summary>
    public class OptionsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private UnityEngine.UI.Slider master, music, sfx;
        [SerializeField] private UnityEngine.UI.Toggle fullscreen, screenShake, damageNumbers;
        [SerializeField] private TMPro.TMP_Dropdown resolution;
        [SerializeField] private UnityEngine.UI.Button back;

        private readonly List<Resolution> resolutions = new();
        private bool refreshing;

        public bool IsOpen => root.activeSelf || ClosedFrame == Time.frameCount;
        public int ClosedFrame { get; private set; } = -1;
        public event Action Closed;

        private void Awake()
        {
            root.SetActive(false);
            master.onValueChanged.AddListener(_ => ApplyAudio());
            music.onValueChanged.AddListener(_ => ApplyAudio());
            sfx.onValueChanged.AddListener(_ => { ApplyAudio(); if (!refreshing) AudioManager.Play(SfxId.UiSelect); });
            fullscreen.onValueChanged.AddListener(v => { if (!refreshing) Screen.fullScreenMode = v ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed; });
            screenShake.onValueChanged.AddListener(v => { if (!refreshing) GameSettings.SetScreenShake(v); });
            damageNumbers.onValueChanged.AddListener(v => { if (!refreshing) GameSettings.SetDamageNumbers(v); });
            resolution.onValueChanged.AddListener(ApplyResolution);
            back.onClick.AddListener(Close);
        }

        public void Open()
        {
            Refresh();
            root.SetActive(true);
            master.Select();
            AudioManager.Play(SfxId.UiClick);
        }

        public void Close()
        {
            if (!root.activeSelf) return;
            root.SetActive(false);
            ClosedFrame = Time.frameCount;
            AudioManager.Play(SfxId.UiClick);
            Closed?.Invoke();
        }

        private void Update()
        {
            if (!root.activeSelf) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) Close();
        }

        private void Refresh()
        {
            refreshing = true;
            master.value = AudioVolume.Master;
            music.value = AudioVolume.Music;
            sfx.value = AudioVolume.Sfx;
            fullscreen.isOn = Screen.fullScreenMode != FullScreenMode.Windowed;
            screenShake.isOn = GameSettings.ScreenShake;
            damageNumbers.isOn = GameSettings.DamageNumbers;

            resolutions.Clear();
            var labels = new List<string>();
            int current = 0;
            foreach (var r in Screen.resolutions)
            {
                // One entry per size (ignore refresh-rate duplicates).
                if (resolutions.Exists(x => x.width == r.width && x.height == r.height)) continue;
                resolutions.Add(r);
                labels.Add($"{r.width} × {r.height}");
                if (r.width == Screen.width && r.height == Screen.height) current = resolutions.Count - 1;
            }
            resolution.ClearOptions();
            resolution.AddOptions(labels);
            resolution.SetValueWithoutNotify(current);
            refreshing = false;
        }

        private void ApplyAudio()
        {
            if (refreshing) return;
            AudioVolume.Set(master.value, music.value, sfx.value);
        }

        private void ApplyResolution(int index)
        {
            if (refreshing || index < 0 || index >= resolutions.Count) return;
            var r = resolutions[index];
            Screen.SetResolution(r.width, r.height, Screen.fullScreenMode);
        }
    }
}
