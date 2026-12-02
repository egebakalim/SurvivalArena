using Unity.Profiling;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(WeaponInventory), typeof(Rigidbody2D))]
public sealed class OrbitingBlades : MonoBehaviour
{
    private static readonly ProfilerMarker BladesMarker = new("SurvivalArena.OrbitingBlades");

    [SerializeField] private WeaponDefinition definition;
    [SerializeField] private SpriteRenderer[] blades;
    [SerializeField, Min(1f)] private float degreesPerSecond = 180f;
    private static readonly Vector2 BladeFootprint = new(.52f, .18f);
    private WeaponInventory inventory;
    private Rigidbody2D body;
    private readonly List<Collider2D> hits = new(16);
    private readonly ContactFilter2D filter = new() { useTriggers = false };
    public int BladeCount => inventory.Level(WeaponKind.OrbitingBlades) == 0 ? 0 : inventory.Level(WeaponKind.OrbitingBlades) + 1;
    public float Radius => inventory.Range(definition.TargetingRange);
    public float Cooldown => inventory.Interval(definition.AttackInterval);
    public int Damage => inventory.Damage(definition.Damage);

    public event System.Action<Vector2> Hit;

    private void Awake()
    {
        inventory = GetComponent<WeaponInventory>();
        body = GetComponent<Rigidbody2D>();
        if (definition && blades.Length == WeaponInventory.MaximumLevel + 1) return;
        Debug.LogError("Assign the blades definition and six reusable blade renderers.", this);
        enabled = false;
    }

    private void FixedUpdate()
    {
        if (!inventory.CanAttack(WeaponKind.OrbitingBlades)) return;
        using var sample = BladesMarker.Auto();
        double now = Time.fixedTimeAsDouble;
        for (int i = 0; i < BladeCount; i++)
        {
            // At 180 degrees/s the tip advances only 3.6 degrees per default physics step.
            float angle = Angle(now, i);
            Vector2 center = body.position + Offset(angle);
            Physics2D.OverlapCapsule(center, BladeFootprint, CapsuleDirection2D.Horizontal, angle, filter, hits);
            foreach (var hit in hits)
            {
                var other = hit.attachedRigidbody;
                if (other && other.TryGetComponent<EnemyMovement>(out var enemy) && enemy.TryBladeHit(now, Cooldown, Damage))
                    Hit?.Invoke(center);
            }
        }
    }

    private float Angle(double time, int index) =>
        (float)(time * degreesPerSecond % 360.0) + index * (360f / BladeCount);

    private Vector2 Offset(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * Radius;
    }

    private void LateUpdate()
    {
        // Render against the interpolated player pose, using the same scaled orbit clock as physics.
        for (int i = 0; i < blades.Length; i++)
        {
            var blade = blades[i];
            blade.enabled = i < BladeCount;
            if (!blade.enabled) continue;
            float angle = Angle(Time.timeAsDouble, i);
            blade.transform.SetPositionAndRotation(transform.position + (Vector3)Offset(angle),
                Quaternion.Euler(0, 0, angle));
        }
    }
}
