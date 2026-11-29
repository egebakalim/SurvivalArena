using UnityEngine;

[RequireComponent(typeof(Health))]
[DisallowMultipleComponent]
public sealed class EnemyContactDamage : MonoBehaviour
{
    private Health ownHealth;
    private Health target;
    private Rigidbody2D targetBody;
    private EnemyDefinition definition;
    private double nextHit;

    private void Awake() => ownHealth = GetComponent<Health>();

    public void Initialize(Health playerHealth, EnemyDefinition settings)
    {
        target = playerHealth;
        targetBody = target ? target.GetComponent<Rigidbody2D>() : null;
        definition = settings;
        nextHit = double.NegativeInfinity;
    }

    private void OnCollisionEnter2D(Collision2D collision) => TryHit(collision);
    private void OnCollisionStay2D(Collision2D collision) => TryHit(collision);

    private void TryHit(Collision2D collision)
    {
        // Unity can send collision messages to disabled behaviours.
        if (!isActiveAndEnabled || !ownHealth.IsAlive || !target || !target.IsAlive ||
            !targetBody || collision.rigidbody != targetBody || !definition)
            return;

        double now = Time.timeAsDouble;
        if (now < nextHit || !target.TryApplyDamage(definition.ContactDamage)) return;
        // All colliders on the target body share this cooldown, including at duration zero.
        nextHit = now + Mathf.Max(Time.fixedDeltaTime, definition.ContactCooldown);
    }
}
