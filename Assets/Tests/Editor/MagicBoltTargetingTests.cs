using NUnit.Framework;
using UnityEngine;

public class MagicBoltTargetingTests
{
    private GameObject root;
    private EnemySpawner targets;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Targeting test");
        targets = root.AddComponent<EnemySpawner>();
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(root);

    private EnemyMovement EnemyAt(float x, float y)
    {
        var obj = new GameObject("Target");
        obj.transform.SetParent(root.transform);
        obj.transform.position = new Vector2(x, y);
        obj.AddComponent<Health>().ResetHealth(20);
        var enemy = obj.AddComponent<EnemyMovement>();
        enemy.Initialize(null, null, targets);
        return enemy;
    }

    [Test]
    public void RangeIsCircularAndIncludesBoundary()
    {
        EnemyAt(5f, 5f);
        Assert.IsNull(targets.NearestEnemy(Vector2.zero, 6f));
        var boundary = EnemyAt(-6f, 0f);
        Assert.AreSame(boundary, targets.NearestEnemy(Vector2.zero, 6f));
    }

    [Test]
    public void NearestLivingEnabledEnemyWins()
    {
        var nearest = EnemyAt(0, 2);
        var far = EnemyAt(3, 4);
        var health = nearest.GetComponent<Health>();
        IDamageable receiver = health;
        Assert.IsTrue(receiver.TryApplyDamage(10));
        Assert.AreSame(nearest, targets.NearestEnemy(Vector2.zero, 6f));
        Assert.IsTrue(receiver.TryApplyDamage(10));
        Assert.IsFalse(receiver.TryApplyDamage(10));
        Assert.AreSame(far, targets.NearestEnemy(Vector2.zero, 6f));
        far.enabled = false;
        Assert.IsNull(targets.NearestEnemy(Vector2.zero, 6f));
    }
}
