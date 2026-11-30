using System;
using UnityEngine;

namespace HunterVsDino.Audio
{
    /// <summary>
    /// Volume layer (0..1) for Master, Music and SFX, saved in PlayerPrefs. Every source the
    /// AudioManager plays multiplies through it, so the Options sliders work without an AudioMixer.
    /// (Unity has no scripting API to create mixers; a mixer can replace this later in the Editor.)
    /// </summary>
    public static class AudioVolume
    {
        private const string MasterKey = "vol_master", MusicKey = "vol_music", SfxKey = "vol_sfx";

        public static float Master { get; private set; } = 1f;
        public static float Music { get; private set; } = 0.7f;
        public static float Sfx { get; private set; } = 0.8f;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            Master = PlayerPrefs.GetFloat(MasterKey, 1f);
            Music = PlayerPrefs.GetFloat(MusicKey, 0.7f);
            Sfx = PlayerPrefs.GetFloat(SfxKey, 0.8f);
            Changed = null;
        }

        public static void Set(float master, float music, float sfx)
        {
            Master = Mathf.Clamp01(master);
            Music = Mathf.Clamp01(music);
            Sfx = Mathf.Clamp01(sfx);
            PlayerPrefs.SetFloat(MasterKey, Master);
            PlayerPrefs.SetFloat(MusicKey, Music);
            PlayerPrefs.SetFloat(SfxKey, Sfx);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static float EffectiveMusic => Master * Music;
        public static float EffectiveSfx => Master * Sfx;
    }
}
