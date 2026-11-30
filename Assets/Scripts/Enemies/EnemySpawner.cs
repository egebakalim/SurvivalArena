using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)] // Sample the viewport after CameraFollow.LateUpdate.
public sealed class EnemySpawner : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private ArenaBounds arena;
    [SerializeField] private EnemyMovement enemyPrefab;
    [SerializeField] private EnemyPool pool;
    [SerializeField] private EnemyDefinition definition;
    [SerializeField, Min(0.01f)] private float spawnInterval = 0.8f;
    [SerializeField, Min(1)] private int enemiesPerSpawn = 1;
    [SerializeField, Min(1)] private int maxActiveEnemies = 60;
    [SerializeField, Min(0f)] private float offscreenMargin = 1.5f;

    private const int MaxAttempts = 16;
    private readonly HashSet<EnemyMovement> active = new();
    private Health playerHealth;
    private Vector2 halfExtents;
    private float remaining;

    public int ActiveCount => active.Count;
    internal bool HasCapacity => ActiveCount < maxActiveEnemies;

    private void Start()
    {
        if (!player || !player.TryGetComponent(out playerHealth) || !worldCamera || !worldCamera.orthographic || !arena || !enemyPrefab || !definition ||
            !pool || !enemyPrefab.TryGetComponent<EnemyLife>(out var life) || pool.Prefab != life ||
            !enemyPrefab.TryGetComponent<SpriteRenderer>(out var sprite) ||
            !enemyPrefab.TryGetComponent<CircleCollider2D>(out var circle))
        {
            Debug.LogError("Assign a matching enemy pool, player with Health, orthographic camera, arena, definition and enemy prefab with EnemyLife, sprite and circle collider.", this);
            enabled = false;
            return;
        }

        // Prefab asset colliders have no live world bounds. Measure both shapes in prefab space.
        var scale = enemyPrefab.transform.localScale;
        Vector2 absScale = new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
        Bounds visual = sprite.localBounds;
        Vector2 visualReach = new Vector2(Mathf.Abs(visual.center.x) + visual.extents.x,
            Mathf.Abs(visual.center.y) + visual.extents.y) * absScale;
        Vector2 offset = circle.offset * absScale;
        Vector2 colliderReach = new Vector2(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) +
            Vector2.one * (circle.radius * Mathf.Max(absScale.x, absScale.y));
        halfExtents = Vector2.Max(visualReach, colliderReach);
        remaining = spawnInterval;
    }

    private void LateUpdate()
    {
        remaining -= Time.deltaTime;
        if (remaining > 0f) return;
        remaining = spawnInterval;
        if (!player || !worldCamera || !arena || ActiveCount >= maxActiveEnemies) return;

        // The arena and the orthographic camera share world X/Y axes.
        Vector2 center = worldCamera.transform.position;
        float halfHeight = worldCamera.orthographicSize;
        Vector2 viewHalf = new Vector2(halfHeight * worldCamera.aspect, halfHeight);
        Vector2 padded = viewHalf + halfExtents + Vector2.one * offscreenMargin;
        Rect perimeter = new Rect(center - padded, 2f * padded);
        Rect limits = arena.CenterLimits(halfExtents);
        Vector2 size = halfExtents * 2f;
        if (size.x > arena.WorldRect.width || size.y > arena.WorldRect.height) return;

        for (int i = 0; i < enemiesPerSpawn && ActiveCount < maxActiveEnemies; i++)
        {
            if (!TryChoosePosition(perimeter, limits, out Vector2 position)) break;
            if (!pool.TrySpawn(position, playerHealth, definition, this)) break;
        }
    }

    private bool TryChoosePosition(Rect perimeter, Rect limits, out Vector2 position)
    {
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

    internal bool TryRegister(EnemyMovement enemy) =>
        active.Contains(enemy) || (ActiveCount < maxActiveEnemies && active.Add(enemy));

    internal void Unregister(EnemyMovement enemy) => active.Remove(enemy);
}
