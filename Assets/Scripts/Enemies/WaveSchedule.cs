using System;
using UnityEngine;

[Serializable]
public sealed class EnemyWave
{
    [SerializeField, Min(0)] private int startTime;
    [SerializeField, Min(.01f)] private float interval = .8f;
    [SerializeField, Min(1)] private int batchSize = 1;
    [SerializeField, Min(1)] private int activeLimit = 60;
    [SerializeField, Min(0)] private int gruntWeight = 100, runnerWeight, bruteWeight;

    public int StartTime => startTime;
    public float Interval => interval;
    public int BatchSize => batchSize;
    public int ActiveLimit => activeLimit;

    internal bool Valid => startTime >= 0 && interval >= .01f && float.IsFinite(interval) &&
        batchSize >= 1 && batchSize <= activeLimit && activeLimit <= EnemySpawner.HardLimit &&
        gruntWeight >= 0 && runnerWeight >= 0 && bruteWeight >= 0 &&
        (long)gruntWeight + runnerWeight + bruteWeight is > 0 and <= int.MaxValue;

    public int Pick(bool grunt, bool runner, bool brute)
    {
        int g = grunt ? gruntWeight : 0;
        int r = runner ? runnerWeight : 0;
        int b = brute ? bruteWeight : 0;
        int total = g + r + b;
        if (total == 0) return -1;
        int ticket = UnityEngine.Random.Range(0, total);
        if (ticket < g) return 0;
        if (ticket < g + r) return 1;
        return 2;
    }
}

[CreateAssetMenu(menuName = "Survival Arena/Wave Schedule")]
public sealed class WaveSchedule : ScriptableObject
{
    [SerializeField] private EnemyWave[] waves = Array.Empty<EnemyWave>();
    public int Count => waves.Length;
    public EnemyWave this[int index] => waves[index];

    public bool IsValid()
    {
        if (Count == 0) return false;
        for (int i = 0; i < Count; i++)
        {
            var wave = waves[i];
            if (wave == null || !wave.Valid) return false;
            if (i > 0 && wave.ActiveLimit < waves[i - 1].ActiveLimit) return false;
            if (i == 0 ? wave.StartTime != 0 : wave.StartTime <= waves[i - 1].StartTime) return false;
        }
        return true;
    }
}
