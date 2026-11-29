using UnityEngine;

public sealed class AutoWeapon : MonoBehaviour
{
    [SerializeField] private WeaponDefinition definition;
    [SerializeField] private EnemySpawner targets;
    [SerializeField] private ProjectilePool pool;
    [SerializeField] private Health wielder;
    private double nextCheck;

    private void Start()
    {
        if (definition && definition.ProjectilePrefab && pool && pool.Prefab == definition.ProjectilePrefab && targets && wielder) return;
        Debug.LogError("Assign a weapon definition with a projectile, matching pool, enemy spawner and wielder health.", this);
        enabled = false;
    }

    private void Update()
    {
        double now = Time.timeAsDouble;
        if (!wielder.IsAlive || Time.timeScale == 0f || now < nextCheck) return;
        Vector2 origin = transform.position;
        var target = targets.NearestEnemy(origin, definition.TargetingRange);
        if (!target)
        {
            // Check again promptly without spending a shot or scanning every rendered frame.
            nextCheck = now + Mathf.Min(0.1f, definition.AttackInterval);
            return;
        }

        Vector2 direction = (Vector2)target.transform.position - origin;
        // A target exactly at the muzzle is already inside the first sweep.
        pool.TryFire(origin, direction.sqrMagnitude > 0.000001f ? direction : Vector2.right,
            definition.Damage, definition.ProjectileSpeed, definition.ProjectileLifetime);
        nextCheck = now + definition.AttackInterval;
    }
}
