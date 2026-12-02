using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class WeaponTests
{
    private static T One<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsSortMode.None).Single();

    private static UpgradeDefinition Card(string name) =>
        AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"Assets/Upgrades/{name}.asset");

    private static bool Eligible(string name) => One<PlayerUpgrades>().IsEligible(Card(name));

    private static IEnumerator Choose(string title)
    {
        var upgrades = One<PlayerUpgrades>();
        var card = Card(title);
        Assert.IsTrue(upgrades.IsEligible(card));
        // Limit this play instance's catalog to exercise a specific weapon through the real offer path.
        var config = new SerializedObject(upgrades);
        var catalog = config.FindProperty("catalog");
        catalog.arraySize = 1;
        catalog.GetArrayElementAtIndex(0).objectReferenceValue = card;
        config.ApplyModifiedPropertiesWithoutUndo();
        var xp = upgrades.Experience;
        Assert.IsTrue(xp.TryAddExperience(xp.RequiredExperience - xp.CurrentExperience));
        yield return null;
        yield return null;
        var run = One<GameManager>();
        Assert.AreEqual(GameState.LevelUp, run.State);
        Assert.IsTrue(run.TrySelectUpgrade(card, upgrades.OfferVersion));
        Assert.IsFalse(run.TrySelectUpgrade(card, upgrades.OfferVersion));
    }

    private static Health Spawn(Vector2 point)
    {
        var registry = One<EnemySpawner>();
        var player = One<PlayerDeath>().GetComponent<Health>();
        var grunt = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset");
        Assert.IsTrue(registry.GruntPool.TrySpawn(point, player, grunt, registry));
        return registry.NearestEnemy(point, .1f).GetComponent<Health>();
    }

    [UnityTest]
    public IEnumerator WeaponUnlocksHitLivingTargetsAndResetBladeCooldownOnReuse()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null;
        StartGameFixture.ClickStart();
        var bolt = One<AutoWeapon>();
        var orbit = One<OrbitingBlades>();
        var pulse = One<ArcanePulse>();
        var inventory = One<WeaponInventory>();
        var manager = One<GameManager>();
        One<EnemySpawner>().enabled = false;
        bolt.enabled = false;
        Assert.AreEqual(1, inventory.Level(WeaponKind.MagicBolt));
        Assert.AreEqual(0, orbit.BladeCount);
        Assert.AreEqual(0, inventory.Level(WeaponKind.ArcanePulse));
        Assert.IsFalse(Eligible("Upgrade Orbiting Blades"));
        Assert.IsFalse(Eligible("Upgrade Arcane Pulse"));
        yield return Choose("Power Surge");
        yield return Choose("Unlock Orbiting Blades");
        Assert.AreEqual(10, orbit.Damage);
        Assert.AreEqual(2, orbit.BladeCount);
        Assert.IsFalse(Eligible("Unlock Orbiting Blades"));
        Assert.IsTrue(Eligible("Upgrade Orbiting Blades"));

        // Place a Grunt under the first blade at the current physics pose.
        float angle = (float)(Time.fixedTimeAsDouble * 180 % 360) * Mathf.Deg2Rad;
        Vector2 point = orbit.GetComponent<Rigidbody2D>().position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * orbit.Radius;
        var enemy = Spawn(point);
        enemy.gameObject.AddComponent<CircleCollider2D>(); // Compound body must take one hit.
        Physics2D.SyncTransforms();
        orbit.SendMessage("FixedUpdate");
        orbit.SendMessage("FixedUpdate");
        Assert.AreEqual(10, enemy.CurrentHealth);
        enemy.TryApplyDamage(10);
        var reused = Spawn(point);
        Assert.AreSame(enemy, reused);
        reused.TryApplyDamage(10);
        Physics2D.SyncTransforms();
        orbit.SendMessage("FixedUpdate");
        Assert.AreEqual(2, manager.Kills);
        Assert.AreEqual(2, One<ExperienceGemPool>().ActiveCount);

        yield return Choose("Unlock Arcane Pulse");
        Assert.IsFalse(Eligible("Unlock Arcane Pulse"));
        Assert.IsTrue(Eligible("Upgrade Arcane Pulse"));
        Assert.AreEqual(14, pulse.Damage);
        var first = Spawn(Vector2.up * 3);
        var second = Spawn(Vector2.down * 3);
        var survivor = Spawn(Vector2.left * 3);
        var outside = Spawn(Vector2.right * 5);
        first.TryApplyDamage(10);
        second.TryApplyDamage(10);
        double timeout = Time.realtimeSinceStartupAsDouble + 1;
        while (manager.Kills < 4)
        {
            Assert.Less(Time.realtimeSinceStartupAsDouble, timeout);
            yield return null;
        }
        Assert.AreEqual(6, survivor.CurrentHealth);
        Assert.AreEqual(20, outside.CurrentHealth);
        Assert.IsTrue(pulse.GetComponentInChildren<LineRenderer>().enabled);
        yield return new ExitPlayMode();
    }
}
