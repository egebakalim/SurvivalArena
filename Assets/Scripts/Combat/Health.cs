using System;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public sealed class Health : MonoBehaviour, IDamageable
{
    [SerializeField, Min(1)] private int maximumHealth = 100;
    [SerializeField, Min(0f)] private float invulnerabilityDuration;
    private double vulnerableAt;
    private bool initialized;

    public int MaximumHealth => maximumHealth;
    public int CurrentHealth { get; private set; }
    public bool IsAlive => CurrentHealth > 0;
    public event Action<int, int> Changed;
    public event Action Died;
    public event Action<Vector2, int> Damaged;

    private void Awake()
    {
        if (!initialized) ResetHealth(maximumHealth);
    }

    public void ResetHealth(int maximum)
    {
        initialized = true;
        maximumHealth = Mathf.Max(1, maximum);
        CurrentHealth = maximumHealth;
        vulnerableAt = double.NegativeInfinity;
        Changed?.Invoke(CurrentHealth, MaximumHealth);
    }

    internal void IncreaseCapacityAndHeal(int amount)
    {
        if (amount <= 0 || !IsAlive) return;
        maximumHealth += amount;
        CurrentHealth += amount;
        Changed?.Invoke(CurrentHealth, MaximumHealth);
    }

    public bool TryApplyDamage(int amount)
    {
        double now = Time.timeAsDouble;
        if (amount <= 0 || !isActiveAndEnabled || !IsAlive || now < vulnerableAt)
            return false;

        int applied = Mathf.Min(amount, CurrentHealth);
        // A lethal hit can return and move the body during Died. Capture its listeners and position first.
        var notify = Damaged;
        Vector2 position = transform.position;
        CurrentHealth -= applied;
        bool lethal = CurrentHealth == 0;
        vulnerableAt = now + invulnerabilityDuration;
        Changed?.Invoke(CurrentHealth, MaximumHealth);
        if (lethal) Died?.Invoke();
        notify?.Invoke(position, applied);
        return true;
    }
}
