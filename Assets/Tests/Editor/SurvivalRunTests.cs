using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SurvivalRunTests
{
    private static T One<T>() where T : Component =>
        Object.FindObjectsByType<T>(FindObjectsSortMode.None).Single();

    private static TMP_Text TextNamed(string name) => Object.FindObjectsByType<TMP_Text>(
        FindObjectsInactive.Include, FindObjectsSortMode.None).Single(t => t.name == name && (name != "Title" || t.transform.parent.name == "Run Results"));

    private static IEnumerator Until(System.Func<bool> condition)
    {
        double limit = Time.realtimeSinceStartupAsDouble + 15;
        while (!condition())
        {
            Assert.Less(Time.realtimeSinceStartupAsDouble, limit, "Timed out waiting for the run.");
            yield return null;
        }
    }

    private static IEnumerator PlayAgain(GameManager previous)
    {
        var button = One<Button>();
        var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)button.transform;
        click.position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(click, hits);
        Assert.AreSame(button.gameObject, hits[0].gameObject);
        ExecuteEvents.Execute(hits[0].gameObject, click, ExecuteEvents.pointerClickHandler);
        previous.Restart(); // A second request in the same frame must be harmless.
        yield return Until(() => !previous && One<GameManager>().State == GameState.Playing);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreEqual(100, One<PlayerDeath>().GetComponent<Health>().CurrentHealth);
        Assert.AreEqual(0, One<GameManager>().Kills);
        Assert.AreEqual("00:00", TextNamed("Timer").text);
        Assert.IsTrue(One<PlayerMovement>().enabled && One<PlayerInputReader>().enabled && One<FloatingJoystick>().enabled);
        Assert.AreEqual(76, One<EnemySpawner>().GruntPool.InactiveCount);
        Assert.AreEqual(24, One<ProjectilePool>().InactiveCount);
    }

    [UnityTest]
    public IEnumerator DeathAndVictoryFreezeStatsAndRestartCleanly()
    {
        yield return new EnterPlayMode();
        var load = SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity", LoadSceneMode.Single);
        while (!load.isDone) yield return null;
        yield return null;
        StartGameFixture.ClickStart();
        yield return Until(() => One<GameManager>().State == GameState.Playing);
        var manager = One<GameManager>();
        Assert.AreEqual("00:00", TextNamed("Timer").text);
        Assert.AreEqual(0, manager.Kills);
        Assert.GreaterOrEqual(SceneUtility.GetBuildIndexByScenePath(manager.gameObject.scene.path), 0);
        var player = One<PlayerDeath>().GetComponent<Health>();
        var spawner = One<EnemySpawner>();
        var pool = One<EnemySpawner>().GruntPool;
        var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset");
        int notifications = 0;
        manager.KillsChanged += _ => notifications++;
        var point = new Vector2(15, 15);
        for (int life = 0; life < 2; life++)
        {
            Assert.IsTrue(pool.TrySpawn(point, player, definition, spawner));
            Assert.IsTrue(spawner.NearestEnemy(point, 1).GetComponent<Health>().TryApplyDamage(20));
        }
        Assert.AreEqual(2, notifications);
        Assert.AreEqual(2, manager.Kills);
        Assert.AreEqual("Kills: 2", TextNamed("Kills").text);
        Assert.IsTrue(pool.TrySpawn(point, player, definition, spawner));
        var enemy = spawner.NearestEnemy(point, 1).GetComponent<Health>();
        int endings = 0;
        manager.StateChanged += _ => endings++;
        // The deadline becomes due in this frame, before the manager's LateUpdate.
        while (manager.ElapsedTime < .15f) yield return null;
        var deadline = new SerializedObject(manager);
        deadline.FindProperty("survivalDuration").floatValue = .1f;
        deadline.ApplyModifiedPropertiesWithoutUndo();
        Assert.IsTrue(One<PlayerExperience>().TryAddExperience(20));
        Assert.IsTrue(player.TryApplyDamage(100));
        Assert.AreEqual(GameState.GameOver, manager.State);
        Assert.AreEqual(0f, Time.timeScale);
        Assert.AreEqual("GAME OVER", TextNamed("Title").text);
        StringAssert.Contains("Enemies defeated  2", TextNamed("Statistics").text);
        Assert.IsFalse(enemy.TryApplyDamage(20));
        Assert.IsFalse(player.TryApplyDamage(1));
        float elapsed = manager.ElapsedTime;
        yield return null;
        Assert.AreEqual(elapsed, manager.ElapsedTime);
        Assert.AreEqual(1, endings);
        Assert.AreEqual(1, pool.ActiveCount);
        yield return PlayAgain(manager);

        manager = One<GameManager>();
        var settings = new SerializedObject(manager);
        settings.FindProperty("survivalDuration").floatValue = 10;
        settings.ApplyModifiedPropertiesWithoutUndo();
        Time.timeScale = 8; // Accelerate this play instance only.
        yield return Until(() => manager.State == GameState.Victory);
        Assert.AreEqual(0f, Time.timeScale);
        Assert.AreEqual(10f, manager.ElapsedTime);
        Assert.AreEqual(0f, manager.RemainingTime);
        Assert.AreEqual("00:10", TextNamed("Timer").text);
        Assert.AreEqual("VICTORY", TextNamed("Title").text);
        Assert.IsFalse(One<PlayerDeath>().GetComponent<Health>().TryApplyDamage(100));
        yield return PlayAgain(manager);
        Assert.AreEqual(300f, new SerializedObject(One<GameManager>()).FindProperty("survivalDuration").floatValue);
        yield return new ExitPlayMode();
    }
}
