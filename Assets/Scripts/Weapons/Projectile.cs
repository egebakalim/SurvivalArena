using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public sealed class Projectile : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float hitRadius = 0.14f;
    [SerializeField] private Transform visual;
    private readonly List<RaycastHit2D> hits = new(8);
    private Rigidbody2D body;
    private Vector2 direction;
    private float speed;
    private float remaining;
    private int damage;
    private bool flying;
    private ProjectilePool owner;

    internal void Prepare(ProjectilePool pool, Vector2 heading, int hitDamage, float travelSpeed, float lifetime)
    {
        if (!body) body = GetComponent<Rigidbody2D>();
        owner = pool;
        enabled = true;
        body.simulated = true;
        body.position = transform.position;
        body.rotation = 0f;
        if (visual) visual.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg);
        body.angularVelocity = 0f;
        body.linearVelocity = Vector2.zero;
        direction = heading.normalized;
        damage = hitDamage;
        speed = travelSpeed;
        remaining = lifetime;
        flying = true;
    }

    private void FixedUpdate()
    {
        if (!flying) return;
        if (remaining <= 0f)
        {
            Release();
            return;
        }

        float step = Mathf.Min(Time.fixedDeltaTime, remaining);
        float distance = speed * step;
        var filter = new ContactFilter2D { useTriggers = false };
        // CircleCast returns hits nearest first. A bolt has no physical collider of its own.
        int count = Physics2D.CircleCast(body.position, hitRadius, direction, filter, hits, distance);
        for (int i = 0; i < count; i++)
        {
            Rigidbody2D other = hits[i].rigidbody;
            if (!other) // The arena's four walls are static colliders.
            {
                Impact(hits[i].point);
                return;
            }
            if (!other.TryGetComponent<EnemyMovement>(out var enemy) || !enemy.IsTargetable) continue;
            if (!other.TryGetComponent<IDamageable>(out var receiver)) continue;

            flying = false;
            Vector2 point = hits[i].point;
            receiver.TryApplyDamage(damage);
            Impact(point);
            return;
        }
        body.MovePosition(body.position + direction * distance);
        remaining -= step;
    }

    private void OnDisable() => flying = false;

    private void Impact(Vector2 point)
    {
        var pool = owner;
        Release();
        if (pool) pool.ReportImpact(point);
    }

    private void Release()
    {
        if (owner) owner.Return(this);
    }

    internal void ClearLease()
    {
        owner = null;
        flying = false;
        hits.Clear();
    }
}
