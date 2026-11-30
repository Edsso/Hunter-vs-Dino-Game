using System;
using System.Collections.Generic;
using UnityEngine;

namespace HunterVsDino.Audio
{
    /// <summary>Every sound effect in the game. Append new ids at the end (assets store them as numbers).</summary>
    public enum SfxId
    {
        None,
        ShootRifle, ShootShotgun, ShootHarpoon, Slash, Throw, Explosion, TrapSnap, TrapDrop,
        Hit, EnemyDeath, PlayerHurt,
        PickupXP, PickupDNA, PickupMeat,
        LevelUp, Evolution, Tame, Roar, BossSpawn,
        UiClick, UiSelect, Victory, GameOver
    }

    public enum MusicId { None, Menu, Game, Boss }

    /// <summary>
    /// Clips and mix settings for every sound. Tuning (volume, pitch spread, how often a sound may
    /// repeat) lives here so it can be balanced without touching code.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "Hunter vs Dino/Sound Library")]
    public class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public class SfxEntry
        {
            public SfxId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.7f;
            [Tooltip("Random pitch ± this (0.08 = ±8%) so repeats don't grate.")]
            [Range(0f, 0.5f)] public float pitchVariance = 0.08f;
            [Tooltip("Minimum seconds between two plays of this sound (stops machine-gun hit spam).")]
            [Min(0f)] public float minInterval = 0.03f;
        }

        [Serializable]
        public class MusicEntry
        {
            public MusicId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.5f;
        }

        public List<SfxEntry> sfx = new();
        public List<MusicEntry> music = new();

        public SfxEntry Get(SfxId id)
        {
            foreach (var e in sfx) if (e.id == id) return e;
            return null;
        }

        public MusicEntry Get(MusicId id)
        {
            foreach (var e in music) if (e.id == id) return e;
            return null;
        }
    }
}
