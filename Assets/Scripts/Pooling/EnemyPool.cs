using UnityEngine;

public sealed class EnemyPool : PrefabPool<EnemyLife>
{
    internal bool CanRent => isActiveAndEnabled && ActiveCount < maxActive;
    public event System.Action<Vector2, int> EnemyKilled;

    internal void ReturnKilled(EnemyLife enemy, int experienceReward)
    {
        Vector2 position = enemy.transform.position;
        if (Return(enemy)) EnemyKilled?.Invoke(position, experienceReward);
    }

    public bool TrySpawn(Vector2 position, Health player, EnemyDefinition definition, EnemySpawner spawner)
    {
        if (!player || !definition || !spawner || !spawner.HasCapacity || !TryRent(position, out var enemy)) return false;
        enemy.Prepare(this, player, definition, spawner);
        enemy.gameObject.SetActive(true);
        return true;
    }

    protected override void ClearRuntimeState(EnemyLife enemy) => enemy.ClearLease();
}
