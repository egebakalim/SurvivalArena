using UnityEngine;

[RequireComponent(typeof(Health), typeof(EnemyContactDamage))]
[DisallowMultipleComponent]
public sealed class EnemyLife : MonoBehaviour
{
    private Health health;
    private EnemyMovement movement;
    private EnemyContactDamage contact;
    private Rigidbody2D body;
    private Collider2D[] colliders;
    private EnemyPool owner;
    private int experienceReward;

    internal void Prepare(EnemyPool pool, Health player, EnemyDefinition definition, EnemySpawner spawner)
    {
        // A prewarmed clone can receive its first lease before Unity has called Awake.
        if (!health)
        {
            health = GetComponent<Health>();
            movement = GetComponent<EnemyMovement>();
            contact = GetComponent<EnemyContactDamage>();
            body = GetComponent<Rigidbody2D>();
            colliders = GetComponentsInChildren<Collider2D>(true);
            health.Died += Release;
        }

        owner = pool;
        experienceReward = definition.ExperienceReward;
        enabled = health.enabled = movement.enabled = contact.enabled = true;
        foreach (var shape in colliders) shape.enabled = true;
        body.simulated = true;
        body.position = transform.position;
        body.rotation = 0f;
        body.angularVelocity = 0f;
        body.linearVelocity = Vector2.zero;
        health.ResetHealth(definition.MaximumHealth);
        contact.Initialize(player, definition);
        movement.Initialize(player.transform, definition, spawner);
    }

    private void Release()
    {
        if (owner) owner.ReturnKilled(this, experienceReward);
    }

    internal void ClearLease()
    {
        owner = null;
        contact.Initialize(null, null);
        movement.ClearLease();
    }

    private void OnDestroy()
    {
        if (health) health.Died -= Release;
    }
}
