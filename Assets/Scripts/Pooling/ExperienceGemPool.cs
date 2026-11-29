using UnityEngine;

public sealed class ExperienceGemPool : PrefabPool<ExperienceGem>
{
    [SerializeField] private EnemyPool enemies;
    [SerializeField] private GameManager run;
    [SerializeField] private PlayerExperience player;
    private Health playerHealth;
    private Transform target;

    internal float AttractionMultiplier => player.AttractionMultiplier;
    internal bool CanCollect => isActiveAndEnabled && run.State == GameState.Playing && playerHealth.IsAlive;

    private void Reset()
    {
        prewarmCount = 100;
        maxRetained = 300;
        maxActive = 300;
    }

    private void OnEnable()
    {
        if (!enemies || !run || !player || !player.TryGetComponent(out playerHealth))
        {
            Debug.LogError("Assign the enemy pool, game manager and player experience with Health.", this);
            enabled = false;
            return;
        }
        target = player.transform;
        enemies.EnemyKilled += DropReward;
    }

    private void OnDisable()
    {
        if (enemies) enemies.EnemyKilled -= DropReward;
    }

    private void DropReward(Vector2 position, int reward)
    {
        if (!CanCollect || reward <= 0) return;
        if (ActiveCount >= maxActive)
        {
            NearestLeased(position).Merge(reward);
            return;
        }
        if (!TryRent(position, out var gem)) return;
        gem.Prepare(this, target, reward);
        gem.gameObject.SetActive(true);
    }

    internal void Collect(ExperienceGem gem)
    {
        if (!CanCollect) return;
        long reward = gem.Value;
        // End the lease before publishing the player's XP change. A repeated return cannot pay twice.
        if (Return(gem)) player.TryAddExperience(reward);
    }

    protected override void ClearRuntimeState(ExperienceGem gem) => gem.ClearLease();
}
