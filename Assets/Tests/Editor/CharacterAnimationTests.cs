using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CharacterAnimationTests
{
    [UnityTest]
    public IEnumerator PooledAnimationFollowsMovementPauseAndReuse()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null;
        StartGameFixture.ClickStart();
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        // The same pooled bolt should point along each new heading.
        var bolts = Object.FindFirstObjectByType<ProjectilePool>();
        foreach (var heading in new[] { Vector2.up, Vector2.left })
        {
            Assert.IsTrue(bolts.TryFire(Vector2.one * -8, heading, 1, 3, .25f));
            yield return null;
            var shot = bolts.GetComponentInChildren<Projectile>();
            var art = shot.transform.Find("Bolt Art").GetComponent<SpriteRenderer>();
            Assert.IsTrue(art.enabled);
            Assert.Greater(Vector2.Dot(art.transform.right, heading), .99f);
            double deadline = Time.realtimeSinceStartupAsDouble + 2;
            while (bolts.ActiveCount > 0)
            {
                Assert.Less(Time.realtimeSinceStartupAsDouble, deadline);
                yield return null;
            }
        }
        var spawner = Object.FindFirstObjectByType<EnemySpawner>();
        spawner.enabled = false;
        var pool = spawner.GruntPool;
        var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset");
        var location = (Vector2)player.transform.position + Vector2.right * 8;
        bool Spawn() => pool.TrySpawn(location, player.GetComponent<Health>(), definition, spawner);
        Assert.IsTrue(Spawn());
        var enemy = spawner.NearestEnemy(location, 1);
        var animator = enemy.GetComponent<Animator>();
        var sprite = enemy.GetComponent<SpriteRenderer>();
        IEnumerator UntilState(string state)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 3;
            while (!animator.GetCurrentAnimatorStateInfo(0).IsName(state))
            {
                Assert.Less(Time.realtimeSinceStartupAsDouble, deadline);
                yield return null;
            }
        }
        yield return UntilState("Walk");
        Assert.IsTrue(sprite.flipX);
        enemy.enabled = false; // Clears velocity. The animator should retain left-facing idle.
        yield return UntilState("Idle");
        Assert.IsTrue(sprite.flipX);
        var run = Object.FindFirstObjectByType<GameManager>();
        player.GetComponent<PlayerExperience>().TryAddExperience(20);
        yield return null;
        yield return null;
        Assert.AreEqual(GameState.LevelUp, run.State);
        float frozen = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        yield return null;
        yield return null;
        Assert.AreEqual(frozen, animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
        var upgrades = player.GetComponent<PlayerUpgrades>();
        run.TrySelectUpgrade(upgrades.Choices[0], upgrades.OfferVersion);
        enemy.GetComponent<Health>().TryApplyDamage(definition.MaximumHealth);
        Assert.IsTrue(Spawn());
        Assert.AreSame(enemy, spawner.NearestEnemy(location, 1));
        Assert.IsFalse(sprite.flipX);
        Assert.IsFalse(animator.GetBool("Walking"));
        yield return new ExitPlayMode();
    }
}
