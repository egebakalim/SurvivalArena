using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class PoolingTests
{
    // Edit Mode tests can enter Play Mode, but the editor runner does not schedule WaitForSeconds.
    private static IEnumerator GameplayTime(float duration)
    {
        double end = Time.timeAsDouble + duration;
        while (Time.timeAsDouble < end) yield return null;
    }

    [UnityTest]
    public IEnumerator ScenePoolsRecycleCombatantsAndLimitShots()
    {
        // Restore the runner's edit scene on exiting Play Mode.
        yield return new EnterPlayMode();
        var scene = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/GameScene.unity",
            new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        while (!scene.isDone) yield return null;
        yield return null;
        StartGameFixture.ClickStart();
        var enemies = Object.FindFirstObjectByType<EnemySpawner>().GruntPool;
        var bolts = Object.FindFirstObjectByType<ProjectilePool>();
        var spawner = Object.FindFirstObjectByType<EnemySpawner>();
        var gun = Object.FindFirstObjectByType<AutoWeapon>();
        gun.enabled = false;
        spawner.enabled = false;
        var player = gun.GetComponent<Health>();
        var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset");
        Assert.AreEqual(76, enemies.InactiveCount);
        Assert.AreEqual(76, enemies.GetComponentsInChildren<EnemyLife>(true).Length);
        Assert.AreEqual(24, bolts.InactiveCount);
        Assert.AreEqual(24, bolts.GetComponentsInChildren<Projectile>(true).Length);

        var position = (Vector2)player.transform.position + Vector2.right * 1.5f;
        Assert.IsTrue(enemies.TrySpawn(position, player, definition, spawner));
        var target = spawner.NearestEnemy(position, 1f);
        var hp = target.GetComponent<Health>();
        int deaths = 0;
        hp.Died += () => deaths++;
        for (int life = 0; life < 2; life++)
        {
            Assert.AreEqual(20, hp.CurrentHealth);
            Assert.IsTrue(bolts.TryFire(player.transform.position, Vector2.right, 10, 12, 1.5f));
            yield return GameplayTime(.2f);
            Assert.AreEqual(10, hp.CurrentHealth);
            Assert.AreEqual(0, bolts.ActiveCount);
            Assert.IsTrue(bolts.TryFire(player.transform.position, Vector2.right, 10, 12, 1.5f));
            yield return GameplayTime(.2f);
            Assert.AreEqual(life + 1, deaths);
            Assert.IsFalse(hp.TryApplyDamage(10));
            Assert.AreEqual(76, enemies.InactiveCount);
            Assert.AreEqual(0, enemies.ActiveCount);
            Assert.AreEqual(0, spawner.ActiveCount);
            Assert.IsNull(spawner.NearestEnemy(position, 10f));
            if (life == 0)
            {
                Assert.IsTrue(enemies.TrySpawn(position, player, definition, spawner));
                Assert.AreSame(target, spawner.NearestEnemy(position, 1f));
            }
        }
        Assert.AreEqual(76, enemies.TotalCreated);
        Assert.AreEqual(24, bolts.TotalCreated);

        // All these shots miss. Their short lifetime must replace the previous lease's lifetime.
        for (int i = 0; i < 64; i++)
            Assert.IsTrue(bolts.TryFire(Vector2.zero, Vector2.up, 10, 12, .08f));
        Assert.IsFalse(bolts.TryFire(Vector2.zero, Vector2.up, 10, 12, .08f));
        Assert.AreEqual(40, bolts.RuntimeExpansions);
        Assert.AreEqual(64, bolts.PeakActive);
        yield return GameplayTime(.2f);
        Assert.AreEqual(0, bolts.ActiveCount);
        Assert.AreEqual(64, bolts.InactiveCount);
        Assert.IsTrue(bolts.TryFire(new Vector2(39, 0), Vector2.right, 10, 120, 5));
        yield return GameplayTime(.1f);
        Assert.AreEqual(0, bolts.ActiveCount);
        for (int i = 0; i < 60; i++)
            Assert.IsTrue(enemies.TrySpawn(new Vector2(i % 10, i / 10), player, definition, spawner));
        Assert.IsFalse(enemies.TrySpawn(Vector2.zero, player, definition, spawner));
        Assert.AreEqual(60, spawner.ActiveCount);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RecycledGruntCanHitAgainAndAutoWeaponCanKillIt()
    {
        yield return new EnterPlayMode();
        var scene = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/GameScene.unity",
            new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        while (!scene.isDone) yield return null;
        yield return null;
        StartGameFixture.ClickStart();
        var pool = Object.FindFirstObjectByType<EnemySpawner>().GruntPool;
        var bolts = Object.FindFirstObjectByType<ProjectilePool>();
        var spawner = Object.FindFirstObjectByType<EnemySpawner>();
        var gun = Object.FindFirstObjectByType<AutoWeapon>();
        gun.enabled = false;
        var player = gun.GetComponent<Health>();
        yield return GameplayTime(0.9f);
        var enemy = Object.FindFirstObjectByType<EnemyMovement>();
        Assert.IsNotNull(enemy);
        Assert.AreEqual(1, spawner.ActiveCount);
        spawner.enabled = false;
        var health = enemy.GetComponent<Health>();
        var body = enemy.GetComponent<Rigidbody2D>();
        // Spawning occurs in LateUpdate. Wait for the rented body to receive its first physics tick.
        yield return GameplayTime(Time.fixedDeltaTime * 2);
        Assert.Greater(Vector2.Dot(body.linearVelocity, (Vector2)player.transform.position - body.position), 0f);
        float touchingDistance = player.GetComponent<Collider2D>().bounds.extents.x +
            enemy.GetComponent<Collider2D>().bounds.extents.x - .02f;
        Vector2 contactPosition = (Vector2)player.transform.position + Vector2.right * touchingDistance;
        enemy.transform.position = contactPosition;
        body.position = contactPosition;
        Physics2D.SyncTransforms();
        yield return GameplayTime(.12f);
        Assert.AreEqual(90, player.CurrentHealth);
        Assert.IsTrue(health.TryApplyDamage(20));
        player.ResetHealth(100);
        var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset");
        Assert.IsTrue(pool.TrySpawn((Vector2)player.transform.position + Vector2.right * touchingDistance, player, definition, spawner));
        yield return GameplayTime(.12f);
        Assert.AreEqual(90, player.CurrentHealth, "The previous life's contact cooldown must be cleared.");
        gun.enabled = true;
        yield return GameplayTime(1.1f);
        Assert.AreEqual(0, spawner.ActiveCount);
        Assert.AreEqual(0, pool.ActiveCount);
        Assert.GreaterOrEqual(bolts.ReuseCount, 2);
        Assert.AreEqual(0, bolts.RuntimeExpansions);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RetentionLimitCanBeLowerThanActiveLimit()
    {
        yield return new EnterPlayMode();
        var host = new GameObject("Small projectile pool");
        host.SetActive(false);
        var pool = host.AddComponent<ProjectilePool>();
        var settings = new UnityEditor.SerializedObject(pool);
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Weapons/MagicBoltProjectile.prefab");
        settings.FindProperty("prefab").objectReferenceValue = prefab.GetComponent<Projectile>();
        settings.FindProperty("prewarmCount").intValue = 1;
        settings.FindProperty("maxRetained").intValue = 1;
        settings.FindProperty("maxActive").intValue = 3;
        settings.ApplyModifiedPropertiesWithoutUndo();
        host.SetActive(true);

        for (int i = 0; i < 3; i++)
            Assert.IsTrue(pool.TryFire(Vector2.zero, Vector2.up, 10, 12, .04f));
        Assert.IsFalse(pool.TryFire(Vector2.zero, Vector2.up, 10, 12, .04f));
        yield return GameplayTime(.2f);
        Assert.AreEqual(3, pool.TotalCreated);
        Assert.AreEqual(2, pool.RuntimeExpansions);
        Assert.AreEqual(1, pool.InactiveCount);
        Assert.AreEqual(0, pool.ActiveCount);
        Assert.AreEqual(1, host.GetComponentsInChildren<Projectile>(true).Length);
        yield return new ExitPlayMode();
    }
}
