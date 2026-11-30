using System.Collections.Generic;
using UnityEngine;

namespace HunterVsDino.Audio
{
    /// <summary>
    /// Plays sound effects from a fixed pool of voices and music with crossfades. Lives across scene
    /// loads (menu → game) so music doesn't restart. All game code calls the static
    /// <see cref="Play(SfxId,float)"/> / <see cref="PlayMusic"/>; calls before it exists are ignored.
    /// Sounds are 2D (top-down game: everything on screen is "near"), unaffected by Time.timeScale.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private SoundLibrary library;
        [SerializeField, Min(4)] private int voices = 24;
        [SerializeField] private float musicFade = 1.2f;

        private static AudioManager instance;
        private readonly List<AudioSource> pool = new();
        private readonly Dictionary<SfxId, float> lastPlayed = new();
        private AudioSource musicA, musicB;
        private MusicId currentMusic;
        private float musicTargetVolume;
        private float duck = 1f;
        private const float DuckAmount = 0.5f; // about -6 dB while paused

        private float MusicLevel => musicTargetVolume * AudioVolume.EffectiveMusic * duck;

        /// <summary>Turn the music down (pause menu) or back up.</summary>
        public static void SetMusicDuck(bool on)
        {
            if (instance == null) return;
            instance.duck = on ? DuckAmount : 1f;
            instance.OnVolumeChanged();
        }
        private int next;

        public static AudioManager Instance => instance;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject); // keep the one already playing (music continues)
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            for (int i = 0; i < voices; i++) pool.Add(NewSource("Sfx " + i));
            musicA = NewSource("Music A");
            musicB = NewSource("Music B");
            musicA.loop = musicB.loop = true;
            AudioVolume.Changed += OnVolumeChanged;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
                AudioVolume.Changed -= OnVolumeChanged;
            }
        }

        private AudioSource NewSource(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.ignoreListenerPause = true;
            return s;
        }

        // ---------------------------------------------------------------- SFX

        public static void Play(SfxId id, float volumeScale = 1f)
        {
            if (instance != null) instance.PlayInternal(id, volumeScale);
        }

        private void PlayInternal(SfxId id, float volumeScale)
        {
            if (id == SfxId.None || library == null) return;
            var e = library.Get(id);
            if (e == null || e.clip == null) return;

            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float last) && now - last < e.minInterval) return;
            lastPlayed[id] = now;

            // Round-robin through the voices; steal the oldest if all are busy.
            var src = pool[next];
            next = (next + 1) % pool.Count;
            src.clip = e.clip;
            src.volume = e.volume * volumeScale * AudioVolume.EffectiveSfx;
            src.pitch = 1f + Random.Range(-e.pitchVariance, e.pitchVariance);
            src.Play();
        }

        // ---------------------------------------------------------------- Music

        public static void PlayMusic(MusicId id)
        {
            if (instance != null) instance.PlayMusicInternal(id);
        }

        private void PlayMusicInternal(MusicId id)
        {
            if (id == currentMusic) return;
            currentMusic = id;
            var e = id == MusicId.None ? null : library.Get(id);

            // Swap: the old track fades out on A, the new one fades in on B.
            (musicA, musicB) = (musicB, musicA);
            StopAllCoroutines();
            StartCoroutine(Fade(musicB, musicB.volume, 0f, stopAtEnd: true));
            if (e != null && e.clip != null)
            {
                musicA.clip = e.clip;
                musicA.volume = 0f;
                musicA.Play();
                musicTargetVolume = e.volume;
                StartCoroutine(Fade(musicA, 0f, MusicLevel, stopAtEnd: false));
            }
        }

        private System.Collections.IEnumerator Fade(AudioSource s, float from, float to, bool stopAtEnd)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / musicFade)
            {
                s.volume = Mathf.Lerp(from, to, t);
                yield return null;
            }
            s.volume = to;
            if (stopAtEnd) s.Stop();
        }

        private void OnVolumeChanged()
        {
            if (musicA != null && musicA.isPlaying) musicA.volume = MusicLevel;
        }

        public MusicId CurrentMusic => currentMusic;
    }
}
