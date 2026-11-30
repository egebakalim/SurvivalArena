using System;
using UnityEngine;

public enum WeaponKind { MagicBolt, OrbitingBlades, ArcanePulse }

[DisallowMultipleComponent]
[RequireComponent(typeof(Health))]
public sealed class WeaponInventory : MonoBehaviour
{
    public const int MaximumLevel = 5;
    [SerializeField] private GameManager run;
    private Health health;
    private readonly int[] levels = { 1, 0, 0 };

    internal float DamageBonus { get; set; }
    internal float IntervalReduction { get; set; }
    internal float RangeBonus { get; set; }
    public event Action Changed;

    private void Awake()
    {
        health = GetComponent<Health>();
        if (!run) Debug.LogError("Assign the run manager to the weapon inventory.", this);
    }

    public int Level(WeaponKind weapon) => levels[(int)weapon];

    internal bool CanAttack(WeaponKind weapon) =>
        Level(weapon) > 0 && run && run.State == GameState.Playing && health.IsAlive && Time.timeScale > 0f;

    internal void Advance(WeaponKind weapon)
    {
        if (Level(weapon) >= MaximumLevel) return;
        levels[(int)weapon]++;
        Changed?.Invoke();
    }

    internal int Damage(int baseDamage) => Mathf.FloorToInt(baseDamage * (1f + DamageBonus) + .5f);
    internal float Interval(float baseInterval) => Mathf.Max(.01f, baseInterval * (1f - IntervalReduction));
    internal float Range(float baseRange) => baseRange * (1f + RangeBonus);
}
