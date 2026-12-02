using Unity.Profiling;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public abstract class PrefabPool<T> : MonoBehaviour where T : Component
{
    private static readonly ProfilerMarker RentMarker = new("SurvivalArena.PoolAcquire");
    private static readonly ProfilerMarker ReleaseMarker = new("SurvivalArena.PoolRelease");

    [SerializeField] private T prefab;
    [SerializeField, Min(0)] protected int prewarmCount = 60;
    [SerializeField, Min(1)] protected int maxRetained = 60;
    [SerializeField, Min(1)] protected int maxActive = 60;

    private ObjectPool<T> stock;
    private Transform storage;
    private readonly HashSet<T> leased = new();

    public T Prefab => prefab;
    public int TotalCreated { get; private set; }
    public int ActiveCount => leased.Count;
    public int InactiveCount => stock?.CountInactive ?? 0;
    public int PeakActive { get; private set; }
    public int RuntimeExpansions { get; private set; }
    public int ReuseCount { get; private set; }

    protected void Awake()
    {
        if (!prefab)
        {
            Debug.LogError("Assign the prefab for this pool.", this);
            enabled = false;
            return;
        }

        var container = new GameObject("Inactive");
        container.SetActive(false);
        storage = container.transform;
        storage.SetParent(transform, false);
        stock = new ObjectPool<T>(Create, null, null, Discard, false, maxRetained, maxRetained);

        // Hold every rental until the last is created, then return the whole batch.
        var batch = new T[Mathf.Clamp(prewarmCount, 0, maxRetained)];
        for (int i = 0; i < batch.Length; i++) batch[i] = stock.Get();
        foreach (var item in batch) stock.Release(item);
    }

    private T Create()
    {
        // The inactive parent suppresses Awake/OnEnable even for an active prefab.
        var item = Instantiate(prefab, storage, false);
        item.gameObject.SetActive(false);
        item.transform.SetParent(transform, false);
        TotalCreated++;
        return item;
    }

    protected bool TryRent(Vector2 position, out T item)
    {
        using var sample = RentMarker.Auto();
        item = null;
        if (stock == null || !isActiveAndEnabled || leased.Count >= maxActive) return false;
        if (stock.CountInactive == 0) RuntimeExpansions++;
        else ReuseCount++;
        item = stock.Get();
        leased.Add(item);
        PeakActive = Mathf.Max(PeakActive, leased.Count);
        item.transform.SetPositionAndRotation(position, Quaternion.identity);
        return true;
    }

    protected T NearestLeased(Vector2 position)
    {
        T nearest = null;
        float best = float.PositiveInfinity;
        foreach (var item in leased)
        {
            float distance = ((Vector2)item.transform.position - position).sqrMagnitude;
            if (distance >= best) continue;
            nearest = item;
            best = distance;
        }
        return nearest;
    }

    internal bool Return(T item)
    {
        using var sample = ReleaseMarker.Auto();
        // Ownership is checked in player builds too. Remove the lease before callbacks run.
        if (stock == null || !leased.Remove(item)) return false;
        item.gameObject.SetActive(false);
        ClearRuntimeState(item);
        stock.Release(item);
        return true;
    }

    protected abstract void ClearRuntimeState(T item);

    private static void Discard(T item)
    {
        if (item) Destroy(item.gameObject);
    }

    protected void OnDestroy()
    {
        var closing = stock;
        stock = null;
        closing?.Dispose();
        foreach (var item in leased) Discard(item);
        leased.Clear();
        if (storage) Destroy(storage.gameObject);
    }
}
