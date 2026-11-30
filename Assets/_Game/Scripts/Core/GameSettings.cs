using System;
using UnityEngine;

namespace HunterVsDino.Core
{
    /// <summary>Player options besides audio (see AudioVolume), saved in PlayerPrefs.</summary>
    public static class GameSettings
    {
        private const string ShakeKey = "opt_shake", NumbersKey = "opt_numbers";

        public static bool ScreenShake { get; private set; } = true;
        public static bool DamageNumbers { get; private set; } = true;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            ScreenShake = PlayerPrefs.GetInt(ShakeKey, 1) == 1;
            DamageNumbers = PlayerPrefs.GetInt(NumbersKey, 1) == 1;
            Changed = null;
        }

        public static void SetScreenShake(bool on) { ScreenShake = on; PlayerPrefs.SetInt(ShakeKey, on ? 1 : 0); Save(); }
        public static void SetDamageNumbers(bool on) { DamageNumbers = on; PlayerPrefs.SetInt(NumbersKey, on ? 1 : 0); Save(); }

        private static void Save()
        {
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
