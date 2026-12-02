using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class LevelUpTests
{
    private static T One<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsSortMode.None).Single();

    [Test]
    public void LargestRepresentableRewardPreservesEveryPoint()
    {
        var go = new GameObject();
        try
        {
            var xp = go.AddComponent<PlayerExperience>();
            int notifications = 0;
            xp.LevelChanged += _ => notifications++;
            Assert.IsTrue(xp.TryAddExperience(long.MaxValue));
            decimal n = xp.Level - 1;
            Assert.AreEqual((decimal)long.MaxValue, xp.CurrentExperience + n * 20 + n * (n - 1) * 5);
            Assert.Less(xp.CurrentExperience, xp.RequiredExperience);
            Assert.AreEqual(xp.Level - 1, xp.PendingSelections);
            Assert.AreEqual(1, notifications);
            Assert.IsFalse(xp.TryAddExperience(1));
        }
        finally { Object.DestroyImmediate(go); }
    }

    [UnityTest]
    public IEnumerator QueuedChoicesFreezeGameplayApplyAllRanksAndRestart()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null;
        StartGameFixture.ClickStart();
        var run = One<GameManager>();
        var upgrades = One<PlayerUpgrades>();
        var xp = upgrades.Experience;
        var movement = One<PlayerMovement>();
        var weapon = One<AutoWeapon>();
        var health = movement.GetComponent<Health>();
        var gemPool = One<ExperienceGemPool>();
        var enemies = One<EnemySpawner>().GruntPool;
        var spawner = One<EnemySpawner>();
        spawner.enabled = false;
        var grunt = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset");
        var gemPosition = (Vector2)health.transform.position + Vector2.right * 3f;
        Assert.IsTrue(enemies.TrySpawn(gemPosition, health, grunt, spawner));
        Assert.IsTrue(spawner.NearestEnemy(gemPosition, .1f).GetComponent<Health>().TryApplyDamage(grunt.MaximumHealth));
        var dropped = One<ExperienceGem>();
        Assert.IsTrue(health.TryApplyDamage(12));
        Assert.IsTrue(xp.TryAddExperience(10807)); // 45 levels cost 10800. The expanded catalog offers 44 selections.
        yield return null;
        yield return null;
        Assert.AreEqual(GameState.LevelUp, run.State);
        Assert.AreEqual(0f, Time.timeScale);
        Assert.AreEqual(46, xp.Level);
        Assert.AreEqual(45, xp.PendingSelections);
        Assert.AreEqual(7, xp.CurrentExperience);
        float elapsed = run.ElapsedTime;
        var buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
        Assert.AreEqual(3, buttons.Length);
        yield return new WaitForSecondsRealtime(.45f);
        Assert.AreEqual(elapsed, run.ElapsedTime);
        Assert.AreEqual(gemPosition, (Vector2)dropped.transform.position);
        var first = upgrades.Choices[0];
        int version = upgrades.OfferVersion;
        buttons.Single(b => b.name == "Choice 1").onClick.Invoke();
        buttons.Single(b => b.name == "Choice 1").onClick.Invoke();
        Assert.AreEqual(1, upgrades.Rank(first));
        Assert.AreEqual(44, xp.PendingSelections);
        Assert.IsFalse(run.TrySelectUpgrade(first, version));

        var catalog = AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { "Assets/Upgrades" })
            .Select(g => AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        Assert.AreEqual(11, catalog.Length);
        for (int i = 1; i < 44; i++)
        {
            var choices = upgrades.Choices;
            int eligible = catalog.Count(upgrades.IsEligible);
            Assert.AreEqual(Mathf.Min(3, eligible), choices.Distinct().Count());
            Assert.IsTrue(choices.All(d => upgrades.Rank(d) < d.MaximumRank));
            var other = catalog.FirstOrDefault(d => !choices.Contains(d));
            if (other) Assert.IsFalse(run.TrySelectUpgrade(other, upgrades.OfferVersion));
            Assert.IsTrue(run.TrySelectUpgrade(choices[0], upgrades.OfferVersion));
        }
        Assert.AreEqual(GameState.Playing, run.State);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreEqual(0, xp.PendingSelections);
        Assert.IsTrue(catalog.All(d => upgrades.Rank(d) == d.MaximumRank));
        Assert.AreEqual(60, weapon.Damage);
        var orbit = One<OrbitingBlades>();
        var pulse = One<ArcanePulse>();
        Assert.AreEqual(6, orbit.BladeCount);
        Assert.AreEqual(16, orbit.Damage);
        Assert.AreEqual(.125f, orbit.Cooldown, .0001f);
        Assert.AreEqual(3.15f, orbit.Radius, .0001f);
        Assert.AreEqual(24, pulse.Damage);
        Assert.AreEqual(.625f, pulse.Interval, .0001f);
        Assert.AreEqual(9.625f, pulse.Radius, .0001f);
        Assert.AreEqual(.15f, weapon.AttackInterval, .0001f);
        Assert.AreEqual(10.5f, weapon.TargetingRange, .0001f);
        Assert.AreEqual(7.5f, movement.MovementSpeed, .0001f);
        Assert.AreEqual(2.25f, xp.AttractionMultiplier);
        Assert.AreEqual(200, health.MaximumHealth);
        Assert.AreEqual(188, health.CurrentHealth);
        double deadline = Time.realtimeSinceStartupAsDouble + 3;
        while (gemPool.ActiveCount > 0)
        {
            Assert.Less(Time.realtimeSinceStartupAsDouble, deadline, "Existing gem did not use the upgraded radius.");
            yield return null;
        }
        Assert.AreEqual(12, xp.CurrentExperience);
        var settings = new SerializedObject(run);
        settings.FindProperty("survivalDuration").floatValue = .1f;
        settings.ApplyModifiedPropertiesWithoutUndo();
        // Queue another earned level on the deadline frame, before LateUpdate resolves priority.
        xp.TryAddExperience(500);
        yield return new WaitForSecondsRealtime(.2f);
        yield return null;
        Assert.AreEqual(GameState.Victory, run.State);
        run.Restart();
        yield return null;
        yield return null;
        upgrades = One<PlayerUpgrades>();
        Assert.IsTrue(catalog.All(d => upgrades.Rank(d) == 0));
        Assert.AreEqual(10, One<AutoWeapon>().Damage);
        Assert.AreEqual(5, One<PlayerMovement>().MovementSpeed);
        Assert.AreEqual(1, upgrades.Experience.Level);
        Assert.AreEqual(0, upgrades.Experience.TotalCollectedExperience);
        yield return new ExitPlayMode();
    }
}
