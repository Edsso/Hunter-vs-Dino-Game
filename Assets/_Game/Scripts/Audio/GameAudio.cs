using HunterVsDino.Core;
using HunterVsDino.Enemies;
using HunterVsDino.Progression;
using UnityEngine;

namespace HunterVsDino.Audio
{
    /// <summary>
    /// Scene glue: listens to game events and asks the AudioManager for the matching sound or track.
    /// Keeps gameplay code free of most audio calls (enemies, run state, boss, pickups).
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private BossDirector bossDirector;

        private void Start() => AudioManager.PlayMusic(MusicId.Game);

        private void OnEnable()
        {
            EnemyRegistry.EnemyDamaged += OnEnemyDamaged;
            EnemyRegistry.EnemyDied += OnEnemyDied;
            AllyRegistry.AllyTamed += OnTamed;
            gameManager.StateChanged += OnStateChanged;
            if (bossDirector != null) bossDirector.BossSpawnedEvent += OnBoss;
        }

        private void OnDisable()
        {
            EnemyRegistry.EnemyDamaged -= OnEnemyDamaged;
            EnemyRegistry.EnemyDied -= OnEnemyDied;
            AllyRegistry.AllyTamed -= OnTamed;
            gameManager.StateChanged -= OnStateChanged;
            if (bossDirector != null) bossDirector.BossSpawnedEvent -= OnBoss;
        }

        private void OnEnemyDamaged(EnemyController e, float amount) => AudioManager.Play(SfxId.Hit, 0.6f);

        private void OnEnemyDied(EnemyController e) =>
            AudioManager.Play(SfxId.EnemyDeath, e.Data != null && e.Data.size >= 1.5f ? 1f : 0.6f);

        private void OnTamed(EnemyController e) => AudioManager.Play(SfxId.Tame);

        private void OnBoss(EnemyController boss)
        {
            AudioManager.Play(SfxId.BossSpawn);
            AudioManager.PlayMusic(MusicId.Boss);
        }

        private void OnStateChanged(RunState state)
        {
            if (state == RunState.Victory)
            {
                AudioManager.PlayMusic(MusicId.None);
                AudioManager.Play(SfxId.Victory);
            }
            else if (state == RunState.GameOver)
            {
                AudioManager.PlayMusic(MusicId.None);
                AudioManager.Play(SfxId.GameOver);
            }
        }
    }
}
