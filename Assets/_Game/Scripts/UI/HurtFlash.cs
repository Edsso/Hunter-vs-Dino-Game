using HunterVsDino.Core;
using HunterVsDino.Players;
using UnityEngine;

namespace HunterVsDino.UI
{
    /// <summary>Full-screen red flash when the local hunter takes damage, plus a camera shake sized by the hit.</summary>
    public class HurtFlash : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image overlay;
        [SerializeField] private float maxAlpha = 0.28f;
        [SerializeField] private float duration = 0.25f;
        [Tooltip("Damage that gives a full-strength flash and shake.")]
        [SerializeField] private float bigHit = 25f;

        private Player player;
        private float timer;
        private float strength;

        private void Awake()
        {
            overlay.color = Palette.Damage.WithAlpha(0f);
            overlay.raycastTarget = false;
        }

        private void Update()
        {
            if (player == null && PlayerRegistry.All.Count > 0)
            {
                player = PlayerRegistry.All[0];
                player.Health.Damaged += OnDamaged;
            }

            if (timer > 0f)
            {
                timer -= Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(timer / duration) * maxAlpha * strength;
                overlay.color = Palette.Damage.WithAlpha(a);
            }
        }

        private void OnDestroy()
        {
            if (player != null) player.Health.Damaged -= OnDamaged;
        }

        private void OnDamaged(float amount)
        {
            strength = Mathf.Clamp(amount / bigHit, 0.35f, 1f);
            timer = duration;
            Feel.Shake(0.15f + 0.35f * strength);
            HunterVsDino.Audio.AudioManager.Play(HunterVsDino.Audio.SfxId.PlayerHurt);
            if (amount >= bigHit) Feel.HitStop(0.06f); // only the big ones (trike, T-Rex) stop time
        }
    }
}
