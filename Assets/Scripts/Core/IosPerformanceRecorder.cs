#if UNITY_IOS && DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

// Sample after wave selection and spawning. No scene edits or HUD are needed.
[DefaultExecutionOrder(300)]
internal sealed class IosPerformanceRecorder : MonoBehaviour
{
    private sealed class Bucket
    {
        public readonly List<float> Frames;
        public readonly int[] Expansions;
        public double Seconds, EnemySeconds;
        public int PeakEnemies, AllocationFrames;
        public long AllocatedBytes, PeakBytes;

        public Bucket(int capacity, int pools)
        {
            Frames = new List<float>(capacity);
            Expansions = new int[pools];
        }

        public void Add(double seconds, int enemies, long bytes)
        {
            Frames.Add((float)(seconds * 1000));
            Seconds += seconds;
            EnemySeconds += seconds * enemies;
            PeakEnemies = Math.Max(PeakEnemies, enemies);
            if (bytes < 0) return;
            AllocationFrames++;
            AllocatedBytes += bytes;
            PeakBytes = Math.Max(PeakBytes, bytes);
        }

        public void Merge(Bucket wave)
        {
            Frames.AddRange(wave.Frames);
            Seconds += wave.Seconds;
            EnemySeconds += wave.EnemySeconds;
            PeakEnemies = Math.Max(PeakEnemies, wave.PeakEnemies);
            AllocationFrames += wave.AllocationFrames;
            AllocatedBytes += wave.AllocatedBytes;
            PeakBytes = Math.Max(PeakBytes, wave.PeakBytes);
            for (int i = 0; i < Expansions.Length; i++) Expansions[i] += wave.Expansions[i];
        }

        public void Write(StringBuilder output, string name, List<string> poolNames)
        {
            int n = Frames.Count;
            output.AppendLine(name);
            if (n == 0) output.AppendLine("  No complete gameplay frame intervals.");
            else
            {
                Frames.Sort();
                int slowCount = (n + 99) / 100;
                double slowMs = 0;
                for (int i = n - slowCount; i < n; i++) slowMs += Frames[i];
                output.AppendFormat(CultureInfo.InvariantCulture,
                    "  {0} intervals, {1:F2} s | average {2:F2} FPS | 1% low {3:F2} FPS | P95 {4:F2} ms | P99 {5:F2} ms\n" +
                    "  Active enemies: time-weighted mean {6:F1}, peak {7}\n",
                    n, Seconds, n / Seconds, 1000 * slowCount / slowMs,
                    Frames[(int)Math.Ceiling(n * .95) - 1], Frames[(int)Math.Ceiling(n * .99) - 1],
                    EnemySeconds / Seconds, PeakEnemies);
                if (AllocationFrames == 0) output.AppendLine("  Managed allocations: unavailable");
                else output.AppendFormat(CultureInfo.InvariantCulture,
                    "  Managed allocations: {0:F1} B/frame mean, {1} B peak ({2}/{3} samples)\n",
                    (double)AllocatedBytes / AllocationFrames, PeakBytes, AllocationFrames, n);
            }
            output.Append("  Pool expansions:");
            for (int i = 0; i < Expansions.Length; i++)
                output.Append(' ').Append(poolNames[i]).Append('=').Append(Expansions[i]);
            output.AppendLine();
        }
    }

    private GameManager run;
    private WaveController waves;
    private readonly List<Func<int>> counters = new();
    private readonly List<string> poolNames = new();
    private int[] baseline;
    private Bucket[] buckets;
    private ProfilerRecorder allocations;
    private bool focused, suspended, measuring, finished, runStarted;
    private double lastTime = -1;
    private int lastWave, lastEnemies, poolWave;

    internal void Initialize(GameManager manager)
    {
        run = manager;
        waves = run.EnemySpawner.RecordedWaves;
        foreach (var pool in FindObjectsByType<EnemyPool>(FindObjectsSortMode.None))
            AddCounter(pool.name, () => pool.RuntimeExpansions);
        foreach (var pool in FindObjectsByType<ProjectilePool>(FindObjectsSortMode.None))
            AddCounter(pool.name, () => pool.RuntimeExpansions);
        foreach (var pool in FindObjectsByType<ExperienceGemPool>(FindObjectsSortMode.None))
            AddCounter(pool.name, () => pool.RuntimeExpansions);
        foreach (var fx in FindObjectsByType<CombatEffects>(FindObjectsSortMode.None))
            AddCounter("damage labels", () => fx.NumberPoolExpansions);
        baseline = new int[counters.Count];
        buckets = new Bucket[waves.Count];
        for (int i = 0; i < buckets.Length; i++) buckets[i] = new Bucket(4096, counters.Count);
        try { allocations = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1); }
        catch (Exception e) { Debug.LogWarning("[ArenaPerf] GC counter unavailable: " + e.Message); }
        focused = Application.isFocused;
        run.StateChanged += OnState;
        waves.Changed += OnWave;
    }

    private void AddCounter(string name, Func<int> counter)
    {
        poolNames.Add(name);
        counters.Add(counter);
    }

    // Pool totals are monotonic. Read deltas at boundaries instead of polling every frame.
    private void SnapshotPools(bool credit)
    {
        for (int i = 0; i < counters.Count; i++)
        {
            int value = counters[i]();
            if (credit) buckets[poolWave].Expansions[i] += value - baseline[i];
            baseline[i] = value;
        }
    }

    private void OnWave()
    {
        if (measuring) SnapshotPools(true);
        poolWave = waves.Index;
    }

    private void OnState(GameState state)
    {
        if (state == GameState.Playing) runStarted = true;
        RefreshSampling();
        if (state == GameState.GameOver || state == GameState.Victory) Finish(state.ToString());
    }

    private void OnApplicationFocus(bool value) { focused = value; RefreshSampling(); }
    private void OnApplicationPause(bool value) { suspended = value; RefreshSampling(); }

    private void RefreshSampling()
    {
        if (!run || finished) return;
        bool active = focused && !suspended && run.State == GameState.Playing;
        if (active == measuring) return;
        SnapshotPools(measuring);
        measuring = active;
        poolWave = waves.Index;
        lastTime = -1;
    }

    private void LateUpdate()
    {
        if (!measuring) return;
        double now = Time.realtimeSinceStartupAsDouble;
        if (lastTime >= 0 && now > lastTime)
        {
            long bytes = allocations.Valid && allocations.Count > 0 ? allocations.LastValue : -1;
            buckets[lastWave].Add(now - lastTime, lastEnemies, bytes);
        }
        lastTime = now;
        lastWave = waves.Index;
        lastEnemies = run.EnemySpawner.ActiveCount;
    }

    private void Finish(string reason)
    {
        if (finished) return;
        finished = true;
        measuring = false;
        if (allocations.Valid) allocations.Dispose();
        var output = new StringBuilder();
        var utc = DateTime.UtcNow;
        output.AppendLine("[ArenaPerf] Survival Arena " + Application.version + " | " + utc.ToString("u"));
        output.AppendLine(SystemInfo.deviceModel + " | " + SystemInfo.operatingSystem + " | Unity " + Application.unityVersion);
        output.AppendLine("Outcome: " + reason + " | target FPS: " + Application.targetFrameRate);
        var overall = new Bucket(0, counters.Count);
        foreach (var bucket in buckets) overall.Merge(bucket);
        overall.Write(output, "Overall", poolNames);
        for (int i = 0; i < buckets.Length; i++) buckets[i].Write(output, "Wave " + (i + 1), poolNames);
        string report = output.ToString();
        Debug.Log(report);
        try
        {
            string folder = Path.Combine(Application.persistentDataPath, "PerformanceReports");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, utc.ToString("yyyyMMdd-HHmmss-fffffff") + ".txt"), report);
        }
        catch (Exception e) { Debug.LogWarning("[ArenaPerf] File export failed: " + e.Message); }
    }

    private void OnDestroy()
    {
        if (run) run.StateChanged -= OnState;
        if (waves) waves.Changed -= OnWave;
        if (!finished && runStarted) Finish("Partial (scene closed)");
        else if (allocations.Valid) allocations.Dispose();
    }
}
#endif
