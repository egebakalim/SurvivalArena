using System;
using System.Collections;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class CombatLoadTests
{
    private static T One<T>() where T : Component => Object.FindFirstObjectByType<T>();

    [UnityTest]
    public IEnumerator MixedCombatAtFourPopulations()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null;
        StartGameFixture.ClickStart();
        float previousStep = Time.captureDeltaTime;
        try
        {
            // Give every sample the same simulated combat time. Measure real wall time separately.
            Time.captureDeltaTime = 1f / 60;
            foreach (int target in new[] { 30, 60, 90, 120 })
            {
                var run = One<GameManager>();
                var spawner = run.EnemySpawner;
                spawner.enabled = false;
                var xp = One<PlayerExperience>();
                var player = xp.GetComponent<Health>();
                player.ResetHealth(10000);
                var upgrades = xp.GetComponent<PlayerUpgrades>();
                foreach (string name in new[] { "Unlock Orbiting Blades", "Unlock Arcane Pulse" })
                {
                    var config = new SerializedObject(upgrades);
                    var catalog = config.FindProperty("catalog");
                    catalog.arraySize = 1;
                    var card = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>("Assets/Upgrades/" + name + ".asset");
                    catalog.GetArrayElementAtIndex(0).objectReferenceValue = card;
                    config.ApplyModifiedPropertiesWithoutUndo();
                    xp.TryAddExperience(xp.RequiredExperience);
                    yield return null;
                    yield return null;
                    Assert.IsTrue(run.TrySelectUpgrade(card, upgrades.OfferVersion));
                }
                // Keep level-selection UI out of the timed window.
                var progression = new SerializedObject(xp);
                progression.FindProperty("initialThreshold").intValue = 1000000;
                progression.ApplyModifiedPropertiesWithoutUndo();
                run.AdvanceClockForTesting(241);
                yield return null;
                yield return null;
                var pools = Object.FindObjectsByType<EnemyPool>(FindObjectsSortMode.None)
                    .OrderBy(p => p.Prefab.name, StringComparer.Ordinal).ToArray();
                var definitions = pools.Select(p => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(
                    "Assets/Enemies/" + p.Prefab.name + ".asset")).ToArray();
                var bolts = One<ProjectilePool>();
                var gems = One<ExperienceGemPool>();
                int sequence = 0;
                void Fill()
                {
                    while (spawner.ActiveCount < target)
                    {
                        int slot = sequence % 3;
                        float angle = sequence * 2.399963f;
                        float radius = 1.4f + sequence % 7 * .5f;
                        Vector2 point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                        if (!pools[slot].TrySpawn(point, player, definitions[slot], spawner))
                            Assert.Fail("Could not reach the requested mixed population.");
                        sequence++;
                    }
                }
                for (int i = 0; i < 60; i++) { Fill(); yield return null; }
                const int frames = 240;
                var times = new double[frames];
                double sum = 0;
                long allocated = 0;
                int gcSamples = 0, startKills = run.Kills;
                int created = pools.Sum(p => p.TotalCreated) + bolts.TotalCreated + gems.TotalCreated;
                using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
                {
                    long stamp = Stopwatch.GetTimestamp();
                    for (int i = 0; i < frames; i++)
                    {
                        Fill();
                        int frame = Time.frameCount;
                        do { yield return null; } while (frame == Time.frameCount);
                        long end = Stopwatch.GetTimestamp();
                        sum += times[i] = (end - stamp) * 1000d / Stopwatch.Frequency;
                        stamp = end;
                        if (gc.Valid && gc.Count > 0) { allocated += gc.LastValue; gcSamples++; }
                    }
                }
                Array.Sort(times);
                int grew = pools.Sum(p => p.TotalCreated) + bolts.TotalCreated + gems.TotalCreated - created;
                Assert.Greater(run.Kills, startKills);
                Assert.Greater(bolts.PeakActive, 0);
                Assert.Greater(gems.PeakActive, 0);
                UnityEngine.Debug.Log($"Combat load {target}: {frames} frames, mean {sum/frames:F2} ms, " +
                    $"p95 {times[(int)Math.Ceiling(.95*frames)-1]:F2} ms, {1000*frames/sum:F1} FPS, " +
                    $"GC bytes/frame {(gcSamples > 0 ? (allocated/gcSamples).ToString() : "unavailable")}, " +
                    $"new pooled objects after warmup {grew}, bolt/gem peaks {bolts.PeakActive}/{gems.PeakActive}, " +
                    $"kills {run.Kills-startKills}.");
                run.Pause();
                yield return null;
                run.Resume();
                run.Pause();
                run.Restart();
                yield return null;
                yield return null;
                Assert.IsFalse(run);
                Assert.AreEqual(0, One<GameManager>().Kills);
                Assert.AreEqual(0, One<GameManager>().EnemySpawner.ActiveCount);
                UnityEngine.Debug.Log($"After restart {target}: managed live heap {GC.GetTotalMemory(true)} bytes (whole Editor).");
            }
        }
        finally { Time.captureDeltaTime = previousStep; }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator FiveMinuteKitingWithTwoUpgradePolicies()
    {
        yield return new EnterPlayMode();
        var pad = InputSystem.AddDevice<Gamepad>();
        float previousStep = Time.captureDeltaTime;
        var randomState = UnityEngine.Random.state;
        try
        {
            Time.captureDeltaTime = 1f / 60;
            foreach (bool preferWeapons in new[] { false, true })
            {
                yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
                yield return null;
                StartGameFixture.ClickStart();
                UnityEngine.Random.InitState(1604);
                var run = One<GameManager>();
                var upgrades = One<PlayerUpgrades>();
                var health = upgrades.GetComponent<Health>();
                var pools = Object.FindObjectsByType<EnemyPool>(FindObjectsSortMode.None);
                var bolts = One<ProjectilePool>();
                var gems = One<ExperienceGemPool>();
                // A repeatable route, with short-range steering and ordinary player health.
                Vector2[] route = { new(7,0), new(7,7), new(-7,7), new(-7,-7), new(7,-7) };
                Camera.main.aspect = 9f / 16;
                int waypoint = 0, minute = 1, frames = 0;
                float distanceTravelled = 0;
                Vector2 previous = health.transform.position;
                while (run.State != GameState.GameOver && run.State != GameState.Victory)
                {
                    if (++frames > 22000) Assert.Fail("Scripted run failed to reach a result.");
                    if (run.State == GameState.LevelUp)
                    {
                        var card = upgrades.Choices[0];
                        if (preferWeapons)
                            foreach (var choice in upgrades.Choices)
                                if (choice.Type == UpgradeType.UnlockWeapon || choice.Type == UpgradeType.ImproveWeapon)
                                {
                                    card = choice;
                                    break;
                                }
                        Assert.IsTrue(run.TrySelectUpgrade(card, upgrades.OfferVersion));
                    }
                    Vector2 position = health.transform.position;
                    distanceTravelled += Vector2.Distance(previous, position);
                    previous = position;
                    Vector2 delta = route[waypoint] - position;
                    if (delta.sqrMagnitude < .25f) waypoint = waypoint == route.Length-1 ? 1 : waypoint+1;
                    Vector2 heading = delta.normalized;
                    var threat = run.EnemySpawner.NearestEnemy(position, 3);
                    if (threat)
                    {
                        Vector2 away = position - (Vector2)threat.transform.position;
                        Vector2 tangent = Vector2.Perpendicular(away.normalized);
                        if (Vector2.Dot(tangent, heading) < 0) tangent = -tangent;
                        heading = (heading + tangent + away.normalized * (3 - away.magnitude)).normalized;
                    }
                    InputSystem.QueueDeltaStateEvent(pad.leftStick, heading);
                    if (run.ElapsedTime >= minute*60)
                    {
                        UnityEngine.Debug.Log($"Kiting weapons={preferWeapons} minute {minute++}: HP {health.CurrentHealth}, kills {run.Kills}, " +
                            $"level {upgrades.Experience.Level}, enemies {run.EnemySpawner.ActiveCount}, " +
                            $"enemy/bolt/gem expansions {pools.Sum(p=>p.RuntimeExpansions)}/{bolts.RuntimeExpansions}/{gems.RuntimeExpansions}.");
                    }
                    yield return null;
                }
                UnityEngine.Debug.Log($"Kiting weapons={preferWeapons} peak active: gems {gems.PeakActive}, bolts {bolts.PeakActive}, " +
                    string.Join(", ", pools.Select(p => $"{p.Prefab.name} {p.PeakActive}")));
                Assert.Greater(distanceTravelled, 5, "Virtual gamepad must actually move the player.");
                UnityEngine.Debug.Log($"Kiting weapons={preferWeapons}: {run.State} at {run.ElapsedTime:F1}s, " +
                    $"HP {health.CurrentHealth}, level {upgrades.Experience.Level}, kills {run.Kills}, walked {distanceTravelled:F0} units.");
            }
        }
        finally
        {
            InputSystem.RemoveDevice(pad);
            Time.captureDeltaTime = previousStep;
            UnityEngine.Random.state = randomState;
        }
        yield return new ExitPlayMode();
    }
}
