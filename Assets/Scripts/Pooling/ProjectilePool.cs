using UnityEngine;

public sealed class ProjectilePool : PrefabPool<Projectile>
{
    public event System.Action Fired;
    public event System.Action<Vector2> Impact;
    internal void ReportImpact(Vector2 point) => Impact?.Invoke(point);

    private void Reset()
    {
        prewarmCount = 24;
        maxRetained = 64;
        maxActive = 64;
    }

    public bool TryFire(Vector2 position, Vector2 direction, int damage, float speed, float lifetime)
    {
        if (direction.normalized == Vector2.zero || damage <= 0 || speed <= 0f || lifetime <= 0f)
            return false;
        if (!TryRent(position, out var bolt)) return false;
        bolt.Prepare(this, direction, damage, speed, lifetime);
        bolt.gameObject.SetActive(true);
        Fired?.Invoke();
        return true;
    }

    protected override void ClearRuntimeState(Projectile bolt) => bolt.ClearLease();
}
