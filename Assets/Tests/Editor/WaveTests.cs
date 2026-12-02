using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class WaveTests
{
    private static T One<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsSortMode.None).Single();

    [Test]
    public void WeightedDrawsFollowCompositionAndExcludeUnavailablePools()
    {
        var schedule = AssetDatabase.LoadAssetAtPath<WaveSchedule>("Assets/Enemies/Survival Waves.asset");
        Assert.IsTrue(schedule.IsValid());
        int[,] weights = { {100,0,0}, {75,25,0}, {60,30,10}, {45,35,20}, {35,40,25} };
        var previous = Random.state;
        try
        {
            Random.InitState(1301);
            for (int i = 0; i < schedule.Count; i++)
            {
                var counts = new int[3];
                for (int j = 0; j < 10000; j++) counts[schedule[i].Pick(true, true, true)]++;
                for (int k = 0; k < 3; k++)
                {
                    if (weights[i,k] == 0) Assert.AreEqual(0, counts[k]);
                    else Assert.AreEqual(weights[i,k] * 100, counts[k], 200);
                }
                Assert.AreEqual(-1, schedule[i].Pick(false, false, false));
            }
            Assert.AreEqual(-1, schedule[0].Pick(false, true, true));
            Assert.AreEqual(1, schedule[1].Pick(false, true, true));
        }
        finally { Random.state = previous; }
    }

    [UnityTest]
    public IEnumerator VariantSpawnsFitInsideArenaAndOutsideCameraAtCorner()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null;
        StartGameFixture.ClickStart();
        var view = Camera.main;
        var player = One<PlayerMovement>().GetComponent<Rigidbody2D>();
        player.position = new Vector2(38, 38);
        player.transform.position = player.position;
        // Snap the camera to the clamped corner just as it would initialize there.
        var follow = view.GetComponent<CameraFollow>();
        follow.enabled = false;
        follow.enabled = true;
        One<AutoWeapon>().enabled = false;
        var waves = One<WaveController>();
        var pools = Object.FindObjectsByType<EnemyPool>(FindObjectsSortMode.None).ToDictionary(p => p.Prefab.name);
        var arena = One<ArenaBounds>().WorldRect;
        foreach (var name in new[] { "Grunt", "Runner", "Brute" })
        {
            // Remove competing pools so each eligible variant traverses the normal spawn path.
            foreach (var entry in pools) entry.Value.enabled = entry.Key == name;
            if (name != "Grunt") waves.AdvanceForTesting();
            var pool = pools[name];
            double deadline = Time.realtimeSinceStartupAsDouble + 5;
            while (pool.ActiveCount == 0)
            {
                Assert.Less(Time.realtimeSinceStartupAsDouble, deadline, name);
                yield return null;
            }
            var enemy = pool.GetComponentInChildren<EnemyMovement>();
            var bounds = enemy.GetComponent<SpriteRenderer>().bounds;
            bounds.Encapsulate(enemy.GetComponent<CircleCollider2D>().bounds);
            Assert.IsTrue(arena.Contains(bounds.min) && arena.Contains(bounds.max), name);
            Vector3 min = view.WorldToViewportPoint(bounds.min);
            Vector3 max = view.WorldToViewportPoint(bounds.max);
            Assert.IsTrue(max.x < 0 || min.x > 1 || max.y < 0 || min.y > 1, name);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator WaveClockMixedPoolsAndPulseAtCapacity()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null;
        StartGameFixture.ClickStart();
        var run = One<GameManager>();
        var waves = One<WaveController>();
        var spawner = One<EnemySpawner>();
        var pulse = One<ArcanePulse>();
        pulse.enabled = false;
        var xp = One<PlayerExperience>();
        var upgrades = One<PlayerUpgrades>();
        var health = xp.GetComponent<Health>();
        var pools = Object.FindObjectsByType<EnemyPool>(FindObjectsSortMode.None).ToDictionary(p => p.Prefab.name);
        string[] names = { "Grunt", "Runner", "Brute" };
        int[] warm = { 76, 24, 24 };
        int[] hp = { 20, 10, 60 };
        int[] rewards = { 5, 7, 15 };
        Assert.AreEqual(0, waves.Index);
        for (int i = 0; i < 3; i++) Assert.AreEqual(warm[i], pools[names[i]].InactiveCount);

        // Use the real selection path to unlock Pulse and exercise a frozen wave clock.
        var card = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>("Assets/Upgrades/Unlock Arcane Pulse.asset");
        var config = new SerializedObject(upgrades);
        var catalog = config.FindProperty("catalog");
        catalog.arraySize = 1;
        catalog.GetArrayElementAtIndex(0).objectReferenceValue = card;
        config.ApplyModifiedPropertiesWithoutUndo();
        xp.TryAddExperience(20);
        yield return null;
        yield return null;
        Assert.AreEqual(GameState.LevelUp, run.State);
        float pausedAt = run.ElapsedTime;
        waves.AdvanceForTesting();
        yield return null;
        Assert.AreEqual(pausedAt, run.ElapsedTime);
        Assert.AreEqual(0, waves.Index);
        Assert.IsTrue(run.TrySelectUpgrade(card, upgrades.OfferVersion));
        int changes = 0;
        waves.Changed += () => changes++;
        for (int i = 1; i < 5; i++)
        {
            waves.AdvanceForTesting();
            yield return null;
            yield return null;
            Assert.AreEqual(i, waves.Index);
            Assert.AreEqual(60 + i * 15, spawner.PopulationLimit);
            Assert.AreEqual($"Wave {i + 1} / 5", One<WaveHUD>().GetComponent<TMP_Text>().text);
        }
        Assert.AreEqual(4, changes);
        spawner.enabled = false;
        var point = (Vector2)health.transform.position + Vector2.up * 3;
        int expectedXP = 0;
        for (int i = 0; i < EnemySpawner.HardLimit; i++)
        {
            int kind = i % 3;
            string name = names[kind];
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/Enemies/{name}.asset");
            Assert.IsTrue(pools[name].TrySpawn(point, health, definition, spawner));
            expectedXP += rewards[kind];
        }
        Assert.AreEqual(120, spawner.ActiveCount);
        Assert.IsFalse(pools["Grunt"].TrySpawn(point, health,
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset"), spawner));
        for (int i = 0; i < 3; i++)
        {
            var active = pools[names[i]].GetComponentsInChildren<Health>();
            Assert.AreEqual(40, active.Length);
            foreach (var enemy in active)
            {
                Assert.AreEqual(hp[i], enemy.CurrentHealth);
                if (hp[i] > 12) enemy.TryApplyDamage(hp[i] - 12);
            }
        }
        // Issue one pulse before physics can separate the deliberately coincident targets.
        pulse.enabled = true;
        pulse.SendMessage("Update");
        Assert.AreEqual(0, spawner.ActiveCount);
        Assert.AreEqual(120, run.Kills);
        Assert.AreEqual(expectedXP, Object.FindObjectsByType<ExperienceGem>(FindObjectsSortMode.None).Sum(g => g.Value));
        foreach (var pool in pools.Values) Assert.AreEqual(pool.TotalCreated, pool.InactiveCount);
        run.AdvanceClockForTesting(300);
        yield return null;
        yield return null;
        Assert.AreEqual(GameState.Victory, run.State);
        run.Restart();
        yield return null;
        yield return null;
        Assert.AreEqual(0, One<WaveController>().Index);
        Assert.AreEqual(0, One<EnemySpawner>().ActiveCount);
        foreach (var pool in Object.FindObjectsByType<EnemyPool>(FindObjectsSortMode.None))
            Assert.AreEqual(warm[System.Array.IndexOf(names, pool.Prefab.name)], pool.InactiveCount);
        yield return new ExitPlayMode();
    }
}
