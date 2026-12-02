using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class ExperienceTests
{
    private static T One<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsSortMode.None).Single();

    private static IEnumerator Until(System.Func<bool> condition)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 10;
        while (!condition())
        {
            Assert.Less(Time.realtimeSinceStartupAsDouble, deadline, "Timed out waiting for gameplay.");
            yield return null;
        }
    }

    private static Health Spawn(Vector2 position, EnemyDefinition definition)
    {
        var spawner = One<EnemySpawner>();
        Assert.IsTrue(spawner.GruntPool.TrySpawn(position, One<PlayerDeath>().GetComponent<Health>(), definition, spawner));
        return spawner.NearestEnemy(position, .1f).GetComponent<Health>();
    }

    private static void Kill(Vector2 position, EnemyDefinition definition) =>
        Assert.IsTrue(Spawn(position, definition).TryApplyDamage(definition.MaximumHealth));

    private static void MovePlayer(Vector2 position)
    {
        var body = One<PlayerMovement>().GetComponent<Rigidbody2D>();
        body.transform.position = position;
        body.position = position;
        Physics2D.SyncTransforms();
    }

    [UnityTest]
    public IEnumerator GemsFollowPayOnceAndMergeAtCapacity()
    {
        yield return new EnterPlayMode();
        var load = SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        while (!load.isDone) yield return null;
        yield return null;
        StartGameFixture.ClickStart();
        yield return Until(() => One<GameManager>().State == GameState.Playing);
        One<AutoWeapon>().enabled = false;
        One<EnemySpawner>().enabled = false;
        var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset");
        var xp = One<PlayerExperience>();
        var gems = One<ExperienceGemPool>();
        Assert.AreEqual(168, gems.InactiveCount);
        Assert.AreEqual(0, gems.ActiveCount);
        Assert.AreEqual(5, definition.ExperienceReward);
        Assert.IsFalse(xp.TryAddExperience(0));
        Assert.IsFalse(xp.TryAddExperience(-1));

        var far = new Vector2(12, 4);
        var ordinary = Spawn(far, definition).GetComponent<EnemyLife>();
        var returnLease = typeof(PrefabPool<EnemyLife>).GetMethod("Return", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsTrue((bool)returnLease.Invoke(One<EnemySpawner>().GruntPool, new object[] { ordinary }));
        Assert.AreEqual(0, gems.ActiveCount);
        Assert.AreEqual(0, One<GameManager>().Kills);
        Kill(far, definition);
        var gem = One<ExperienceGem>();
        Assert.AreEqual(5, gem.Value);
        yield return null;
        Assert.AreEqual(far, (Vector2)gem.transform.position);
        MovePlayer(far + Vector2.left * 1.7f);
        yield return Until(() => (Vector2)gem.transform.position != far);
        MovePlayer(Vector2.zero); // The attracted gem must keep following beyond its initial radius.
        yield return Until(() => gems.ActiveCount == 0);
        Assert.AreEqual(5, xp.TotalCollectedExperience);
        Kill(far, definition);
        Assert.AreSame(gem, One<ExperienceGem>());
        yield return null;
        Assert.AreEqual(far, (Vector2)gem.transform.position);
        MovePlayer(far);
        for (int i = 0; i < 2; i++) Kill(far, definition);
        yield return Until(() => gems.ActiveCount == 0);
        var run = One<GameManager>();
        yield return Until(() => run.State == GameState.LevelUp);
        Assert.AreEqual(0, xp.CurrentExperience);
        Assert.AreEqual(2, xp.Level);
        Assert.AreEqual(30, xp.RequiredExperience);
        var upgrades = One<PlayerUpgrades>();
        Assert.IsTrue(run.TrySelectUpgrade(upgrades.Choices.First(c => c.Type != UpgradeType.MaximumHealth), upgrades.OfferVersion));

        var alt = Object.Instantiate(definition);
        var config = new SerializedObject(alt);
        config.FindProperty("experienceReward").intValue = 9;
        config.ApplyModifiedPropertiesWithoutUndo();
        Kill(far, alt);
        yield return Until(() => gems.ActiveCount == 0);
        Assert.AreEqual(9, xp.CurrentExperience);
        Assert.AreEqual(2, xp.Level);
        var hud = One<ExperienceHUD>();
        Assert.AreEqual(.3f, ((RectTransform)hud.transform.Find("Experience Fill")).anchorMax.x);
        StringAssert.Contains("9 / 30", hud.GetComponentInChildren<TMP_Text>().text);

        MovePlayer(Vector2.zero);
        for (int i = 0; i < 299; i++) Kill(far, definition);
        Vector2 last = far + Vector2.up * 6;
        Kill(last, definition);
        Kill(last, alt);
        Assert.AreEqual(300, gems.ActiveCount);
        Assert.AreEqual(300, gems.TotalCreated);
        var drops = Object.FindObjectsByType<ExperienceGem>(FindObjectsSortMode.None);
        Assert.AreEqual(14, drops.Single(g => (Vector2)g.transform.position == last).Value);
        Assert.AreEqual(1509, drops.Sum(g => g.Value));
        Assert.AreEqual(306, One<GameManager>().Kills);
        MovePlayer(last);
        One<PlayerDeath>().GetComponent<Health>().TryApplyDamage(100);
        yield return null;
        Assert.AreEqual(29, xp.TotalCollectedExperience);
        Assert.AreEqual(300, gems.ActiveCount);
        var old = One<GameManager>();
        old.Restart();
        yield return Until(() => !old && One<GameManager>().State == GameState.Playing);
        Assert.AreEqual(0, One<PlayerExperience>().CurrentExperience);
        Assert.AreEqual(0, One<PlayerExperience>().TotalCollectedExperience);
        Assert.AreEqual(0, One<ExperienceGemPool>().ActiveCount);
        Assert.AreEqual(168, One<ExperienceGemPool>().InactiveCount);
        StringAssert.Contains("0 / 20", One<ExperienceHUD>().GetComponentInChildren<TMP_Text>().text);
        Object.Destroy(alt);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator VictoryBlocksPickupsEvenWhenTimeAdvances()
    {
        yield return new EnterPlayMode();
        var load = SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        while (!load.isDone) yield return null;
        yield return null;
        StartGameFixture.ClickStart();
        yield return Until(() => One<GameManager>().State == GameState.Playing);
        var manager = One<GameManager>();
        var xp = One<PlayerExperience>();
        var pool = One<ExperienceGemPool>();
        var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset");
        var point = new Vector2(12, 4);
        Kill(point, definition);
        var settings = new SerializedObject(manager);
        while (manager.ElapsedTime < .12f) yield return null;
        settings.FindProperty("survivalDuration").floatValue = .1f;
        settings.ApplyModifiedPropertiesWithoutUndo();
        xp.TryAddExperience(22); // Both an eligible upgrade and the deadline are due in LateUpdate.
        yield return Until(() => manager.State == GameState.Victory);
        Time.timeScale = 1f; // Exercise the state guard independently of the physics freeze.
        MovePlayer(point);
        yield return null;
        yield return null;
        Assert.AreEqual(2, xp.CurrentExperience);
        Assert.AreEqual(1, pool.ActiveCount);
        yield return new ExitPlayMode();
    }
}
