using System;
using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(220)]
public sealed class WaveController : MonoBehaviour
{
    [SerializeField] private GameManager run;
    [SerializeField] private WaveSchedule schedule;
    public int Index { get; private set; }
    public int Count => schedule ? schedule.Count : 0;
    public EnemyWave Current => schedule[Index];
    public bool Playing => isActiveAndEnabled && run.State == GameState.Playing && Time.timeScale > 0;
    public event Action Changed;

    private void Awake()
    {
        if (run && schedule && schedule.IsValid()) return;
        Debug.LogError("Assign a run and a valid ordered wave schedule starting at zero.", this);
        enabled = false;
    }

    private void LateUpdate()
    {
        if (!Playing) return;
        int next = Index;
        while (next + 1 < Count && run.ElapsedTime >= schedule[next + 1].StartTime) next++;
        if (next == Index) return;
        Index = next;
        Changed?.Invoke();
    }

#if UNITY_EDITOR
    public void AdvanceForTesting()
    {
        if (Playing && Index + 1 < Count) run.AdvanceClockForTesting(schedule[Index + 1].StartTime);
    }
#endif
}
