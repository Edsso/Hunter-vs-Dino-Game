using HunterVsDino.Enemies;
using HunterVsDino.Players;
using UnityEngine;

namespace HunterVsDino.UI
{
    /// <summary>"Aliados 2/3" under the health bar, shown while the local hunter has tamed dinos.</summary>
    public class AllyCounter : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text label;

        private int lastCount = -1, lastMax = -1;
        private Player cachedPlayer;
        private PlayerStats stats;

        private void Update()
        {
            if (PlayerRegistry.All.Count == 0) { Show(0, 0); return; }
            var player = PlayerRegistry.All[0];
            if (cachedPlayer != player) { cachedPlayer = player; stats = player.GetComponent<PlayerStats>(); }
            Show(AllyRegistry.CountFor(player), stats != null ? stats.MaxAllies : 0);
        }

        private void Show(int count, int max)
        {
            if (count == lastCount && max == lastMax) return;
            lastCount = count; lastMax = max;
            label.enabled = count > 0;
            label.text = $"Aliados {count}/{max}";
        }
    }
}
