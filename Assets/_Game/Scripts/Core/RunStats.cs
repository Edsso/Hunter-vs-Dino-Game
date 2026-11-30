using System;
using System.Collections.Generic;
using HunterVsDino.Enemies;
using HunterVsDino.Players;
using HunterVsDino.Progression;
using UnityEngine;

namespace HunterVsDino.Core
{
    /// <summary>
    /// What happened in this run: kills, tames and DNA per species. DNA is shared by the whole party
    /// (co-op friendly). When the run ends (death or victory) the totals are written to the save.
    /// </summary>
    public class RunStats : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;

        private readonly Dictionary<EnemyData, int> kills = new();
        private readonly Dictionary<EnemyData, int> tames = new();
        private readonly Dictionary<EnemyData, int> dna = new();
        private bool committed;

        public int TotalKills { get; private set; }
        public int TotalTames { get; private set; }
        public int TotalDNA { get; private set; }
        public IReadOnlyDictionary<EnemyData, int> DnaBySpecies => dna;
        public bool IsCommitted => committed;

        public event Action<RunStats> Changed;

        private void OnEnable()
        {
            EnemyRegistry.EnemyDied += OnEnemyDied;
            AllyRegistry.AllyTamed += OnTamed;
            DNAPickup.Collected += OnDnaCollected;
            gameManager.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            EnemyRegistry.EnemyDied -= OnEnemyDied;
            AllyRegistry.AllyTamed -= OnTamed;
            DNAPickup.Collected -= OnDnaCollected;
            gameManager.StateChanged -= OnStateChanged;
        }

        private static void Add(Dictionary<EnemyData, int> d, EnemyData key, int amount)
        {
            d.TryGetValue(key, out int v);
            d[key] = v + amount;
        }

        private void OnEnemyDied(EnemyController e)
        {
            if (e.Data == null) return;
            Add(kills, e.Data, 1);
            TotalKills++;
            Changed?.Invoke(this);
        }

        private void OnTamed(EnemyController e)
        {
            if (e.Data == null) return;
            Add(tames, e.Data, 1);
            TotalTames++;
            if (e.Data.tameDnaReward > 0) AddDNA(e.Data, e.Data.tameDnaReward);
            else Changed?.Invoke(this);
        }

        private void OnDnaCollected(EnemyData species, int amount, Player who) => AddDNA(species, amount);

        private void AddDNA(EnemyData species, int amount)
        {
            if (species == null || amount <= 0) return;
            Add(dna, species, amount);
            TotalDNA += amount;
            Changed?.Invoke(this);
        }

        private void OnStateChanged(RunState state)
        {
            if (state == RunState.GameOver || state == RunState.Victory) Commit(state == RunState.Victory);
        }

        /// <summary>Write this run into the save. Runs once per run.</summary>
        private void Commit(bool victory)
        {
            if (committed) return;
            committed = true;

            var save = SaveSystem.Data;
            save.runsPlayed++;
            if (victory) save.victories++;
            save.bestTimeSeconds = Mathf.Max(save.bestTimeSeconds, gameManager.Timer.Elapsed);
            save.dnaTotal += TotalDNA;
            foreach (var kv in dna) SaveData.Add(save.dnaBySpecies, kv.Key.speciesId, kv.Value);
            foreach (var kv in kills) SaveData.Add(save.killsBySpecies, kv.Key.speciesId, kv.Value);
            foreach (var kv in tames) SaveData.Add(save.tamesBySpecies, kv.Key.speciesId, kv.Value);
            SaveSystem.Save();
            Debug.Log($"[Save] Run saved: +{TotalDNA} DNA (total {save.dnaTotal}), {TotalKills} kills, {TotalTames} tames.");
        }
    }
}
