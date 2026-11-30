using HunterVsDino.Core;
using UnityEngine;

namespace HunterVsDino.UI
{
    /// <summary>"DNA 7" on the HUD: DNA collected in this run.</summary>
    public class DNACounter : MonoBehaviour
    {
        [SerializeField] private RunStats runStats;
        [SerializeField] private TMPro.TMP_Text label;

        private void OnEnable()
        {
            runStats.Changed += Refresh;
            Refresh(runStats);
        }

        private void OnDisable() => runStats.Changed -= Refresh;

        private void Refresh(RunStats stats) => label.text = $"DNA {stats.TotalDNA}";
    }
}
