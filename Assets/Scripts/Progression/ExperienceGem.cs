using Unity.Profiling;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ExperienceGem : MonoBehaviour
{
    private static readonly ProfilerMarker PickupMarker = new("SurvivalArena.ExperiencePickup");

    [SerializeField, Min(0f)] private float attractionRadius = 2f;
    [SerializeField, Min(0.01f)] private float attractionSpeed = 8f;
    [SerializeField, Min(0f)] private float collectionRadius = 0.35f;

    private ExperienceGemPool pool;
    private Transform target;
    private bool attracted;
    public long Value { get; private set; }

    internal void Prepare(ExperienceGemPool owner, Transform player, int value)
    {
        pool = owner;
        target = player;
        Value = value;
        attracted = false;
    }

    internal void Merge(int amount) => Value += amount;

    private void Update()
    {
        if (!pool || !pool.CanCollect || !target || Time.deltaTime <= 0f) return;

        using var sample = PickupMarker.Auto();
        Vector2 position = transform.position;
        Vector2 destination = target.position;
        float squaredDistance = (destination - position).sqrMagnitude;
        float radius = attractionRadius * pool.AttractionMultiplier;
        if (!attracted && squaredDistance > radius * radius) return;
        attracted = true;
        position = Vector2.MoveTowards(position, destination, attractionSpeed * Time.deltaTime);
        transform.position = position;
        if ((destination - position).sqrMagnitude <= collectionRadius * collectionRadius)
            pool.Collect(this);
    }

    internal void ClearLease()
    {
        pool = null;
        target = null;
        Value = 0;
        attracted = false;
    }
}
