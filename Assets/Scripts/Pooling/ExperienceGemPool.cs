using UnityEngine;

public sealed class ExperienceGemPool : PrefabPool<ExperienceGem>
{
    [SerializeField] private GameManager run;
    [SerializeField] private PlayerExperience player;
    private EnemySpawner killSource;
    private Health playerHealth;
    private Transform target;

    internal float AttractionMultiplier => player.AttractionMultiplier;
    internal bool CanCollect => isActiveAndEnabled && run.State == GameState.Playing && playerHealth.IsAlive;

    public event System.Action<Vector2> Collected;

    private void Reset()
    {
        prewarmCount = 100;
        maxRetained = 300;
        maxActive = 300;
    }

    private void OnEnable()
    {
        killSource = run ? run.EnemySpawner : null;
        if (!killSource || !player || !player.TryGetComponent(out playerHealth))
        {
            Debug.LogError("Assign a GameManager with its EnemySpawner and a player with experience and Health.", this);
            enabled = false;
            return;
        }
        target = player.transform;
        killSource.EnemyKilled += DropReward;
    }

    private void OnDisable()
    {
        if (killSource) killSource.EnemyKilled -= DropReward;
        killSource = null;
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
        Vector2 position = gem.transform.position;
        if (Return(gem) && player.TryAddExperience(reward)) Collected?.Invoke(position);
    }

    protected override void ClearRuntimeState(ExperienceGem gem) => gem.ClearLease();
}
