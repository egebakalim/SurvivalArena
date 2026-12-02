using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

internal static class StartGameFixture
{
    internal static void ClickStart()
    {
        var run = Object.FindFirstObjectByType<GameManager>();
        Assert.AreEqual(GameState.MainMenu, run.State);
        Assert.AreEqual(0f, run.ElapsedTime);
        Assert.AreEqual(0, run.EnemySpawner.ActiveCount);
        Assert.AreEqual(0, Object.FindFirstObjectByType<ProjectilePool>().ActiveCount);
        Assert.IsNull(Object.FindFirstObjectByType<FloatingJoystick>());
        var start = GameObject.Find("MainMenuPanel/StartButton").GetComponent<Button>();
        start.onClick.Invoke();
        Assert.AreEqual(GameState.Playing, run.State);
    }
}
