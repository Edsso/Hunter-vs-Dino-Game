using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HunterVsDino.Core
{
    /// <summary>Count per species, stored as a list because JsonUtility can't serialize dictionaries.</summary>
    [Serializable]
    public class SpeciesCount
    {
        public string speciesId;
        public int count;
    }

    /// <summary>Everything kept between runs. Etapa 3 adds unlocks and the DNA shop on top of this.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int dnaTotal;          // spendable DNA (all species)
        public int runsPlayed;
        public int victories;
        public float bestTimeSeconds;
        public List<SpeciesCount> dnaBySpecies = new();
        public List<SpeciesCount> killsBySpecies = new();
        public List<SpeciesCount> tamesBySpecies = new();
        /// <summary>Tier bought of each DNA-shop upgrade (id = MetaUpgradeData.id).</summary>
        public List<SpeciesCount> metaUpgrades = new();

        public static int Get(List<SpeciesCount> list, string id)
        {
            foreach (var e in list) if (e.speciesId == id) return e.count;
            return 0;
        }

        public static void Add(List<SpeciesCount> list, string id, int amount)
        {
            if (string.IsNullOrEmpty(id) || amount == 0) return;
            foreach (var e in list)
                if (e.speciesId == id) { e.count += amount; return; }
            list.Add(new SpeciesCount { speciesId = id, count = amount });
        }
    }

    /// <summary>
    /// Loads/saves <see cref="SaveData"/> as JSON in Application.persistentDataPath
    /// (on Windows: %USERPROFILE%\AppData\LocalLow\&lt;company&gt;\Hunter vs Dino\save.json).
    /// Writes to a temp file first so a crash mid-write can't corrupt the save.
    /// </summary>
    public static class SaveSystem
    {
        private static SaveData current;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        public static SaveData Data => current ??= Load();

        public static SaveData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) ?? new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Could not read {FilePath}: {e.Message}. Starting a new save.");
            }
            return new SaveData();
        }

        public static void Save()
        {
            if (current == null) return;
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(current, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Could not write {FilePath}: {e.Message}");
            }
        }

        /// <summary>Dev tool: wipe the save (DebugTools F9).</summary>
        public static void ResetSave()
        {
            current = new SaveData();
            Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;
    }
}
