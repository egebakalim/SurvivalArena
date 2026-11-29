using UnityEngine;

public sealed class AutoWeapon : MonoBehaviour
{
    [SerializeField] private WeaponDefinition definition;
    [SerializeField] private EnemySpawner targets;
    [SerializeField] private ProjectilePool pool;
    [SerializeField] private Health wielder;
    internal float DamageBonus { get; set; }
    internal float IntervalReduction { get; set; }
    internal float RangeBonus { get; set; }
    // Round once, after applying all ranks. Positive half points round upward.
    public int Damage => Mathf.FloorToInt(definition.Damage * (1f + DamageBonus) + .5f);
    public float AttackInterval => Mathf.Max(.01f, definition.AttackInterval * (1f - IntervalReduction));
    public float TargetingRange => definition.TargetingRange * (1f + RangeBonus);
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
        var target = targets.NearestEnemy(origin, TargetingRange);
        if (!target)
        {
            // Check again promptly without spending a shot or scanning every rendered frame.
            nextCheck = now + Mathf.Min(0.1f, AttackInterval);
            return;
        }

        Vector2 direction = (Vector2)target.transform.position - origin;
        // A target exactly at the muzzle is already inside the first sweep.
        pool.TryFire(origin, direction.sqrMagnitude > 0.000001f ? direction : Vector2.right,
            Damage, definition.ProjectileSpeed, definition.ProjectileLifetime);
        nextCheck = now + AttackInterval;
    }
}
