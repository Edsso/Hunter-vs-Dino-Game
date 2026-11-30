using HunterVsDino.Players;
using HunterVsDino.Progression;
using UnityEngine;

namespace HunterVsDino.UI
{
    /// <summary>XP bar across the top of the screen plus the level label. Binds to the local player.</summary>
    public class XPBar : MonoBehaviour
    {
        [SerializeField] private PlayerExperience target;
        [SerializeField] private RectTransform fill;
        [SerializeField] private TMPro.TMP_Text levelLabel;
        [SerializeField] private float smoothing = 10f;

        private float shown, wanted;

        private void Update()
        {
            if (target == null && PlayerRegistry.All.Count > 0)
                Bind(PlayerRegistry.All[0].Experience);

            if (Mathf.Abs(shown - wanted) < 0.0005f) return; // settled: don't dirty the canvas every frame
            shown = Mathf.Lerp(shown, wanted, 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime));
            if (Mathf.Abs(shown - wanted) < 0.0005f) shown = wanted;
            if (fill != null) fill.localScale = new Vector3(shown, 1f, 1f);
        }

        public void Bind(PlayerExperience experience)
        {
            if (target != null) target.XPChanged -= Refresh;
            target = experience;
            if (target != null)
            {
                target.XPChanged += Refresh;
                Refresh(target);
            }
        }

        private void OnDestroy()
        {
            if (target != null) target.XPChanged -= Refresh;
        }

        private void Refresh(PlayerExperience xp)
        {
            wanted = Mathf.Clamp01(xp.Normalized);
            if (levelLabel != null) levelLabel.text = $"Nv {xp.Level}";
        }
    }
}
