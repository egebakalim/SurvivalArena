using UnityEngine;

[RequireComponent(typeof(WeaponInventory))]
public sealed class AutoWeapon : MonoBehaviour
{
    [SerializeField] private WeaponDefinition definition;
    [SerializeField] private EnemySpawner targets;
    [SerializeField] private ProjectilePool pool;
    [SerializeField] private Health wielder;
    private WeaponInventory inventory;
    public int Damage => inventory.Damage(definition.Damage + 5 * (inventory.Level(WeaponKind.MagicBolt) - 1));
    public float AttackInterval => inventory.Interval(definition.AttackInterval);
    public float TargetingRange => inventory.Range(definition.TargetingRange);
    private void Awake() => inventory = GetComponent<WeaponInventory>();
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
        if (!inventory.CanAttack(WeaponKind.MagicBolt) || now < nextCheck) return;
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
