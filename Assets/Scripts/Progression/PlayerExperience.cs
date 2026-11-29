using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerExperience : MonoBehaviour
{
    [SerializeField, Min(1)] private int initialThreshold = 20;
    [SerializeField, Min(1)] private int thresholdIncrease = 10;

    public long Level { get; private set; } = 1;
    public long CurrentExperience { get; private set; }
    public long TotalCollectedExperience { get; private set; }
    public long RequiredExperience => initialThreshold + (Level - 1) * thresholdIncrease;
    public long PendingSelections { get; private set; }
    public float AttractionMultiplier { get; internal set; } = 1f;
    public event Action Changed;
    public event Action<long> LevelChanged;

    public bool TryAddExperience(long amount)
    {
        if (amount <= 0 || amount > long.MaxValue - TotalCollectedExperience) return false;
        CurrentExperience += amount;
        TotalCollectedExperience += amount;
        if (CurrentExperience >= RequiredExperience)
        {
            // Sum consecutive thresholds. A large merged pickup costs logarithmic work.
            long low = 1;
            long high = 2;
            while (Cost(high) <= CurrentExperience) high *= 2;
            while (low + 1 < high)
            {
                long mid = low + (high - low) / 2;
                if (Cost(mid) <= CurrentExperience) low = mid;
                else high = mid;
            }
            CurrentExperience -= (long)Cost(low);
            Level += low;
            PendingSelections += low;
            LevelChanged?.Invoke(Level);
        }
        Changed?.Invoke();
        return true;
    }

    private decimal Cost(long levels) =>
        (decimal)levels * RequiredExperience + (decimal)levels * (levels - 1) * thresholdIncrease / 2;

    internal void ResolveSelection() => PendingSelections--;
    internal void ClearExhaustedSelections() => PendingSelections = 0;
}
