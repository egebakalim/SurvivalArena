using Unity.Profiling;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(250)] // Sample the camera and wave after their LateUpdates.
public sealed class EnemySpawner : MonoBehaviour
{
    private static readonly ProfilerMarker SpawnMarker = new("SurvivalArena.SpawnBatch");
    private static readonly ProfilerMarker TargetMarker = new("SurvivalArena.NearestEnemy");

    [SerializeField] private Transform player;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private ArenaBounds arena;
    [System.Serializable]
    private sealed class Variant
    {
        public EnemyDefinition definition;
        public EnemyPool pool;
        [System.NonSerialized] public Vector2 halfExtents;
        public bool Available => definition && pool && pool.CanRent && halfExtents != Vector2.zero;
    }

    // Slots correspond to the Grunt, Runner and Brute weights in EnemyWave.
    [SerializeField] private Variant[] variants = new Variant[3];
    [SerializeField] private WaveController waves;
    [SerializeField, Min(0f)] private float offscreenMargin = 1.5f;
    public const int HardLimit = 120;
    private const int MaxAttempts = 16;
    private readonly HashSet<EnemyMovement> active = new(HardLimit);
    private Health playerHealth;
    private float remaining;
    public EnemyPool GruntPool => variants[0].pool;
    public event System.Action<Vector2, int> EnemyKilled;

    public event System.Action<Vector2, int> EnemyDamaged;
    private void ReportDamage(Vector2 position, int applied) => EnemyDamaged?.Invoke(position, applied);

#if UNITY_IOS && DEVELOPMENT_BUILD && !UNITY_EDITOR
    internal WaveController RecordedWaves => waves;
#endif
    public int ActiveCount => active.Count;
    public int PopulationLimit => waves && waves.isActiveAndEnabled && waves.Count > 0
        ? Mathf.Min(HardLimit, waves.Current.ActiveLimit)
        : 60;
    internal bool HasCapacity => ActiveCount < PopulationLimit;

    private void Awake()
    {
        if (!player || !player.TryGetComponent(out playerHealth) || !worldCamera || !worldCamera.orthographic ||
            !arena || !waves || !waves.isActiveAndEnabled || variants.Length != 3)
        {
            Debug.LogError("Configure the spawner's player, camera, arena, waves and three variant slots.", this);
            enabled = false;
            return;
        }
        var configuredPools = new HashSet<EnemyPool>();
        foreach (var variant in variants)
        {
            if (variant == null || !variant.pool || !variant.definition || !variant.pool.Prefab || !configuredPools.Add(variant.pool))
            {
                Debug.LogWarning("Skipping an unconfigured enemy variant.", this);
                continue;
            }
            var prefab = variant.pool.Prefab;
            if (!prefab.TryGetComponent<SpriteRenderer>(out var sprite) ||
                !prefab.TryGetComponent<CircleCollider2D>(out var circle)) continue;
            variant.halfExtents = Measure(prefab, sprite, circle);
            variant.pool.EnemyKilled += ReportKill;
        }
        waves.Changed += ResetInterval;
        ResetInterval();
    }

    private void ReportKill(Vector2 position, int reward) => EnemyKilled?.Invoke(position, reward);
    private void ResetInterval() => remaining = waves.Current.Interval;

    private void OnDestroy()
    {
        if (waves) waves.Changed -= ResetInterval;
        foreach (var variant in variants)
            if (variant != null && variant.pool) variant.pool.EnemyKilled -= ReportKill;
    }

    internal void StopEnemies()
    {
        enabled = false;
        foreach (var variant in variants)
            if (variant != null && variant.pool) variant.pool.enabled = false;
        foreach (var enemy in active)
            if (enemy && enemy.TryGetComponent<Health>(out var health)) health.enabled = false;
    }

    private static Vector2 Measure(EnemyLife enemyPrefab, SpriteRenderer sprite, CircleCollider2D circle)
    {
        // Prefab asset colliders have no live world bounds. Measure both shapes in prefab space.
        var scale = enemyPrefab.transform.localScale;
        Vector2 absScale = new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
        Bounds visual = sprite.localBounds;
        Vector2 visualReach = new Vector2(Mathf.Abs(visual.center.x) + visual.extents.x,
            Mathf.Abs(visual.center.y) + visual.extents.y) * absScale;
        Vector2 offset = circle.offset * absScale;
        Vector2 colliderReach = new Vector2(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) +
            Vector2.one * (circle.radius * Mathf.Max(absScale.x, absScale.y));
        return Vector2.Max(visualReach, colliderReach);
    }

    private void LateUpdate()
    {
        if (!waves.Playing) return;
        remaining -= Time.deltaTime;
        if (remaining > 0f) return;
        ResetInterval();
        using var sample = SpawnMarker.Auto();
        var wave = waves.Current;
        for (int i = 0; i < wave.BatchSize && HasCapacity; i++)
        {
            int slot = wave.Pick(variants[0]?.Available == true, variants[1]?.Available == true, variants[2]?.Available == true);
            if (slot < 0) break;
            var variant = variants[slot];
            if (TrySpawnPosition(variant.halfExtents, out var point))
                variant.pool.TrySpawn(point, playerHealth, variant.definition, this);
        }
    }

    private bool TrySpawnPosition(Vector2 halfExtents, out Vector2 position)
    {
        // The arena and the orthographic camera share world X/Y axes.
        Vector2 center = worldCamera.transform.position;
        float halfHeight = worldCamera.orthographicSize;
        Vector2 viewHalf = new Vector2(halfHeight * worldCamera.aspect, halfHeight);
        Vector2 padded = viewHalf + halfExtents + Vector2.one * offscreenMargin;
        Rect perimeter = new Rect(center - padded, 2f * padded);
        Rect limits = arena.CenterLimits(halfExtents);
        Vector2 size = halfExtents * 2f;
        position = default;
        if (size.x > arena.WorldRect.width || size.y > arena.WorldRect.height) return false;
        int firstSide = Random.Range(0, 4);
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            // Cycle all four sides so a corner cannot starve the remaining valid sides.
            int side = (firstSide + attempt) % 4;
            bool vertical = side < 2;
            float low = vertical ? Mathf.Max(perimeter.yMin, limits.yMin) : Mathf.Max(perimeter.xMin, limits.xMin);
            float high = vertical ? Mathf.Min(perimeter.yMax, limits.yMax) : Mathf.Min(perimeter.xMax, limits.xMax);
            if (low > high) continue;

            float along = Random.Range(low, high);
            position = vertical
                ? new Vector2(side == 0 ? perimeter.xMin : perimeter.xMax, along)
                : new Vector2(along, side == 2 ? perimeter.yMin : perimeter.yMax);
            if (position.x < limits.xMin || position.x > limits.xMax ||
                position.y < limits.yMin || position.y > limits.yMax) continue;
            if (!Physics2D.OverlapBox(position, halfExtents * 2f, 0f)) return true;
        }

        position = default;
        return false;
    }

    internal void CollectInRadius(Vector2 origin, float radius, List<EnemyMovement> results)
    {
        results.Clear();
        float squared = radius * radius;
        foreach (var enemy in active)
            if (enemy && enemy.IsTargetable && ((Vector2)enemy.transform.position - origin).sqrMagnitude <= squared)
                results.Add(enemy);
    }

    public EnemyMovement NearestEnemy(Vector2 origin, float range)
    {
        using var sample = TargetMarker.Auto();
        if (range <= 0f) return null;
        float bestSquared = range * range;
        EnemyMovement nearest = null;
        foreach (var enemy in active)
        {
            if (!enemy || !enemy.IsTargetable) continue;
            float squared = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
            if (squared > bestSquared) continue;
            nearest = enemy;
            bestSquared = squared;
        }
        return nearest;
    }

    internal bool TryRegister(EnemyMovement enemy)
    {
        if (active.Contains(enemy)) return true;
        if (!HasCapacity || !active.Add(enemy)) return false;
        enemy.GetComponent<Health>().Damaged += ReportDamage;
        return true;
    }

    internal void Unregister(EnemyMovement enemy)
    {
        if (active.Remove(enemy) && enemy.TryGetComponent<Health>(out var health))
            health.Damaged -= ReportDamage;
    }
}
