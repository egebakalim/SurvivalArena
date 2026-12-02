using Unity.Profiling;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(WeaponInventory))]
public sealed class ArcanePulse : MonoBehaviour
{
    private static readonly ProfilerMarker PulseMarker = new("SurvivalArena.ArcanePulse");

    [SerializeField] private WeaponDefinition definition;
    [SerializeField] private EnemySpawner targets;
    [SerializeField] private LineRenderer ring;
    [SerializeField] private SpriteRenderer seal;
    private const float FlashDuration = .22f;
    private readonly List<EnemyMovement> victims = new(EnemySpawner.HardLimit);
    private WeaponInventory inventory;
    private double nextCheck;
    private double lastPulse;
    private Vector3 origin;
    private float flashRadius;

    public int Damage => inventory.Damage(definition.Damage);
    public float Interval => inventory.Interval(definition.AttackInterval);
    public float Radius => inventory.Range(definition.TargetingRange + .5f * Mathf.Max(0, inventory.Level(WeaponKind.ArcanePulse) - 1));

    public event System.Action Activated;

    private void Awake()
    {
        inventory = GetComponent<WeaponInventory>();
        if (definition && targets && ring) return;
        Debug.LogError("Assign the pulse definition, enemy registry and ring renderer.", this);
        enabled = false;
    }

    private void Update()
    {
        if (!inventory.CanAttack(WeaponKind.ArcanePulse)) return;
        double now = Time.timeAsDouble;
        if (now >= nextCheck)
        {
            using var sample = PulseMarker.Auto();
            targets.CollectInRadius(transform.position, Radius, victims);
            if (victims.Count > 0)
            {
                // Lethal damage immediately releases a pooled enemy and mutates the registry.
                foreach (var enemy in victims)
                    if (enemy.IsTargetable) enemy.DamageReceiver.TryApplyDamage(Damage);
                lastPulse = now;
                origin = transform.position;
                flashRadius = Radius;
                ring.enabled = true;
                nextCheck = now + Interval;
                Activated?.Invoke();
            }
            else nextCheck = now + Mathf.Min(.1f, Interval);
        }
        if (!ring.enabled) return;
        float progress = (float)(now - lastPulse) / FlashDuration;
        ring.enabled = progress < 1f;
        if (seal) seal.enabled = ring.enabled;
        ring.transform.position = origin;
        float expansion = Mathf.Lerp(.18f, 1f, Mathf.Clamp01(progress * 1.5f));
        ring.transform.localScale = Vector3.one * (flashRadius * expansion);
        // Keep the runes on the actual hit boundary as the inner ring expands.
        if (seal && seal.sprite)
            seal.transform.localScale = Vector3.one / (expansion * seal.sprite.bounds.extents.x);
    }
}
