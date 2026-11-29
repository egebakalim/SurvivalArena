using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerExperience : MonoBehaviour
{
    [SerializeField, Min(1)] private int initialThreshold = 20;

    public int Level { get; private set; } = 1;
    public long CurrentExperience { get; private set; }
    public long TotalCollectedExperience { get; private set; }
    public int RequiredExperience => initialThreshold;
    public event Action Changed;

    public bool TryAddExperience(long amount)
    {
        if (amount <= 0 || amount > long.MaxValue - TotalCollectedExperience) return false;
        CurrentExperience += amount;
        TotalCollectedExperience += amount;
        Changed?.Invoke();
        return true;
    }
}
