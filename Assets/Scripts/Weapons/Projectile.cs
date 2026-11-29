using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public sealed class Projectile : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float hitRadius = 0.14f;
    private readonly List<RaycastHit2D> hits = new(8);
    private Rigidbody2D body;
    private Vector2 direction;
    private float speed;
    private float remaining;
    private int damage;
    private bool flying;

    private void Awake() => body = GetComponent<Rigidbody2D>();

    public void Initialize(Vector2 heading, int hitDamage, float travelSpeed, float lifetime)
    {
        direction = heading.normalized;
        if (direction == Vector2.zero || hitDamage <= 0 || travelSpeed <= 0 || lifetime <= 0)
        {
            Release();
            return;
        }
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
                Release();
                return;
            }
            if (!other.TryGetComponent<EnemyMovement>(out var enemy) || !enemy.IsTargetable) continue;
            if (!other.TryGetComponent<IDamageable>(out var receiver)) continue;

            flying = false;
            receiver.TryApplyDamage(damage);
            Release();
            return;
        }
        body.MovePosition(body.position + direction * distance);
        remaining -= step;
    }

    private void OnDisable() => flying = false;

    private void Release()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
