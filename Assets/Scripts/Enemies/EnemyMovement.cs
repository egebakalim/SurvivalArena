using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class EnemyMovement : MonoBehaviour
{
    private Rigidbody2D body;
    private Transform target;
    private EnemyDefinition definition;
    private EnemySpawner owner;
    private Health health;

    private double nextBladeHit;
    internal IDamageable DamageReceiver => health;

    // One cooldown shared by every blade/collider for this enemy lease.
    internal bool TryBladeHit(double now, float cooldown, int damage)
    {
        if (!IsTargetable || now < nextBladeHit) return false;
        nextBladeHit = now + cooldown;
        return DamageReceiver.TryApplyDamage(damage);
    }

    public bool IsTargetable => isActiveAndEnabled && health && health.isActiveAndEnabled && health.IsAlive;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
    }

    public void Initialize(Transform player, EnemyDefinition settings, EnemySpawner spawner = null)
    {
        if (owner && isActiveAndEnabled) owner.Unregister(this);
        if (!health) health = GetComponent<Health>();
        nextBladeHit = double.NegativeInfinity;
        target = player;
        definition = settings;
        owner = spawner;
        if (isActiveAndEnabled) RegisterWithOwner();
    }

    internal void ClearLease()
    {
        owner = null;
        target = null;
        definition = null;
    }

    private void OnEnable() => RegisterWithOwner();

    private void RegisterWithOwner()
    {
        // Reactivation needs a slot too: a replacement may already have spawned.
        if (owner && !owner.TryRegister(this))
            enabled = false;
    }

    private void FixedUpdate()
    {
        Vector2 direction = target ? (Vector2)target.position - body.position : Vector2.zero;
        body.linearVelocity = definition ? direction.normalized * definition.MovementSpeed : Vector2.zero;
    }

    private void OnDisable()
    {
        if (body) body.linearVelocity = Vector2.zero;
        if (owner) owner.Unregister(this);
    }
}
