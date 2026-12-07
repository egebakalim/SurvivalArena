using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class PolishTests
{
    [UnityTest]
    public IEnumerator MenuBackdropFillsCanvasAndLevelUpEasesWhilePaused()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null;
        var safe = Object.FindFirstObjectByType<SafeAreaPanel>();
        var canvas = safe.GetComponentInParent<Canvas>();
        var backdrop = Object.FindFirstObjectByType<CanvasBackdrop>();
        Assert.IsNotNull(backdrop);
        safe.enabled = false;
        var safeRect = (RectTransform)safe.transform;
        safeRect.anchorMin = new Vector2(.05f, .08f);
        safeRect.anchorMax = new Vector2(.95f, .94f);
        Canvas.ForceUpdateCanvases();
        backdrop.SendMessage("LateUpdate");
        var expected = new Vector3[4];
        var actual = new Vector3[4];
        ((RectTransform)canvas.transform).GetWorldCorners(expected);
        ((RectTransform)backdrop.transform).GetWorldCorners(actual);
        for (int i = 0; i < 4; i++) Assert.Less(Vector3.Distance(expected[i], actual[i]), .1f);
        Assert.IsTrue(backdrop.GetComponent<Image>().raycastTarget);
        Assert.IsNull(backdrop.GetComponent<Image>().sprite);
        safe.enabled = true;
        StartGameFixture.ClickStart();
        var run = Object.FindFirstObjectByType<GameManager>();
        run.EnemySpawner.enabled = false;
        Object.FindFirstObjectByType<AutoWeapon>().enabled = false;
        var xp = Object.FindFirstObjectByType<PlayerExperience>();
        xp.TryAddExperience(50); // Two offers exercise entrance replay and the double-click guard.
        yield return null;
        yield return null;
        Assert.AreEqual(GameState.LevelUp, run.State);
        Assert.AreEqual(0, Time.timeScale);
        var entrance = Object.FindFirstObjectByType<PanelEntrance>();
        var content = (RectTransform)entrance.transform;
        var group = entrance.GetComponent<CanvasGroup>();
        Assert.IsTrue(entrance.IsPlaying);
        Assert.Less(group.alpha, 1);
        Assert.Less(content.anchoredPosition.y, 0);
        yield return new WaitForSecondsRealtime(.45f);
        Assert.IsFalse(entrance.IsPlaying);
        Assert.AreEqual(1f, group.alpha);
        Assert.AreEqual(Vector2.zero, content.anchoredPosition);
        var button = content.Find("Choice 1").GetComponent<Button>();
        Assert.IsTrue(button.interactable);
        button.onClick.Invoke();
        button.onClick.Invoke();
        Assert.AreEqual(1, xp.PendingSelections);
        Assert.IsTrue(entrance.IsPlaying);
        Assert.IsFalse(group.interactable);
        Assert.Less(group.alpha, 1f);
        yield return new WaitForSecondsRealtime(.45f);
        button.onClick.Invoke();
        Assert.AreEqual(GameState.Playing, run.State);
        Assert.AreEqual(Vector2.zero, content.anchoredPosition);
        Assert.AreEqual(1f, group.alpha);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ShakeIsBoundedRestoresCameraAndClearsOnPause()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null;
        StartGameFixture.ClickStart();
        var run = Object.FindFirstObjectByType<GameManager>();
        run.EnemySpawner.enabled = false;
        Object.FindFirstObjectByType<AutoWeapon>().enabled = false;
        var camera = Camera.main;
        var shake = camera.GetComponent<HitShake>();
        var position = camera.transform.position;
        var normal = camera.worldToCameraMatrix;
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        void RenderCallback(string method) => typeof(HitShake).GetMethod(method, flags).Invoke(shake,
            new object[] { default(UnityEngine.Rendering.ScriptableRenderContext), camera });

        shake.Clear();
        shake.KickAt(new Vector2(1000, 1000), .28f);
        RenderCallback("Begin");
        Assert.AreEqual(normal, camera.worldToCameraMatrix, "Offscreen kills must not shake the camera.");
        shake.Kick(.28f);
        shake.Kick(.65f); // A pulse must override a minor kill in the same frame.
        RenderCallback("Begin");
        var pulse = camera.worldToCameraMatrix;
        Assert.AreNotEqual(normal, pulse);
        RenderCallback("End");
        Assert.AreEqual(normal, camera.worldToCameraMatrix);
        for (int i = 0; i < 100; i++) shake.Kick(.28f);
        RenderCallback("Begin");
        Assert.AreEqual(pulse, camera.worldToCameraMatrix, "A crowd cannot add unbounded displacement.");
        Assert.AreEqual(position, camera.transform.position);
        RenderCallback("End");

        var arena = Object.FindFirstObjectByType<ArenaBounds>();
        var limits = arena.CenterLimits(new Vector2(camera.orthographicSize * camera.aspect, camera.orthographicSize));
        foreach (var corner in new[] { limits.min, limits.max,
            new Vector2(limits.xMin, limits.yMax), new Vector2(limits.xMax, limits.yMin) })
        {
            camera.transform.position = new Vector3(corner.x, corner.y, -10);
            shake.Kick();
            RenderCallback("Begin");
            var rendered = camera.cameraToWorldMatrix.MultiplyPoint3x4(Vector3.zero);
            Assert.That(rendered.x, Is.InRange(limits.xMin - .001f, limits.xMax + .001f));
            Assert.That(rendered.y, Is.InRange(limits.yMin - .001f, limits.yMax + .001f));
            RenderCallback("End");
        }
        camera.transform.position = position;
        run.Pause();
        RenderCallback("Begin");
        Assert.AreEqual(normal, camera.worldToCameraMatrix);
        run.Resume();
        RenderCallback("Begin");
        Assert.AreEqual(normal, camera.worldToCameraMatrix, "Resume must not replay an old shake.");
        shake.Kick();
        double deadline = Time.timeAsDouble + .2;
        while (Time.timeAsDouble < deadline) yield return null;
        normal = camera.worldToCameraMatrix;
        RenderCallback("Begin");
        Assert.AreEqual(normal, camera.worldToCameraMatrix, "The shake must expire.");
        RenderCallback("End");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator OverkillFlashAndNumbersSurviveEnemyReuse()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null;
        StartGameFixture.ClickStart();
        var effects = Object.FindFirstObjectByType<CombatEffects>();
        var spawner = Object.FindFirstObjectByType<EnemySpawner>();
        var weapon = Object.FindFirstObjectByType<AutoWeapon>();
        spawner.enabled = weapon.enabled = false;
        var player = weapon.GetComponent<Health>();
        var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset");
        Vector2 point = (Vector2)player.transform.position + Vector2.left * 7;
        bool Spawn() => spawner.GruntPool.TrySpawn(point, player, definition, spawner);
        Assert.AreEqual(32, effects.GetComponentsInChildren<TextMeshPro>(true).Length);
        Assert.IsTrue(Spawn());
        var enemy = spawner.NearestEnemy(point, 1);
        var health = enemy.GetComponent<Health>();
        var sprite = enemy.GetComponent<SpriteRenderer>();
        var original = sprite.color;
        Assert.IsTrue(health.TryApplyDamage(5));
        Assert.AreNotEqual(original, sprite.color);
        Assert.IsTrue(health.TryApplyDamage(1000));
        Assert.IsTrue(Spawn());
        Assert.AreSame(enemy, spawner.NearestEnemy(point, 1));
        Assert.AreEqual(original, sprite.color);
        yield return null;
        yield return null;
        var numbers = effects.GetComponentsInChildren<TextMeshPro>();
        CollectionAssert.AreEquivalent(new[] { "5", (definition.MaximumHealth - 5).ToString() },
            numbers.Select(number => number.text));
        for (int i = 0; i < 100; i++) effects.Number(point, 3);
        Assert.AreEqual(64, effects.GetComponentsInChildren<TextMeshPro>().Length);
        effects.Clear();
        Assert.AreEqual(0, effects.GetComponentsInChildren<TextMeshPro>().Length);
        effects.Number(point, 9);
        Assert.AreEqual("9", effects.GetComponentInChildren<TextMeshPro>().text);
        Assert.AreEqual(64, effects.GetComponentsInChildren<TextMeshPro>(true).Length);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator PauseFreezesRunAndRequiresRestartConfirmation()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null;
        StartGameFixture.ClickStart();
        var run = Object.FindFirstObjectByType<GameManager>();
        var safe = Object.FindFirstObjectByType<SafeAreaPanel>().transform;
        var panel = safe.Find("Pause Panel");
        void Click(string path) => safe.Find(path).GetComponent<Button>().onClick.Invoke();
        Time.timeScale = .75f;
        Click("Run HUD/Pause");
        Assert.AreEqual(GameState.Paused, run.State);
        Assert.IsTrue(panel.gameObject.activeInHierarchy);
        float elapsed = run.ElapsedTime;
        int population = run.EnemySpawner.ActiveCount;
        yield return null;
        yield return null;
        Assert.AreEqual(0, Time.timeScale);
        Assert.AreEqual(elapsed, run.ElapsedTime);
        Assert.AreEqual(population, run.EnemySpawner.ActiveCount);
        Click("Pause Panel/Options/Restart Run");
        Assert.IsTrue(panel.Find("Confirmation").gameObject.activeInHierarchy);
        Click("Pause Panel/Confirmation/Cancel");
        Assert.AreEqual(GameState.Paused, run.State);
        Click("Pause Panel/Options/Resume");
        Assert.AreEqual(.75f, Time.timeScale);
        Assert.AreEqual(GameState.Playing, run.State);
        Click("Run HUD/Pause");
        Click("Pause Panel/Options/Restart Run");
        Click("Pause Panel/Confirmation/Restart");
        double deadline = Time.realtimeSinceStartupAsDouble + 5;
        while (run)
        {
            Assert.Less(Time.realtimeSinceStartupAsDouble, deadline);
            yield return null;
        }
        yield return null;
        run = Object.FindFirstObjectByType<GameManager>();
        Assert.AreEqual(GameState.Playing, run.State);
        Assert.AreEqual(1, Time.timeScale);
        Object.FindFirstObjectByType<PlayerExperience>().TryAddExperience(20);
        yield return null;
        yield return null;
        run.Pause();
        Assert.AreEqual(GameState.LevelUp, run.State);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator AudioControlsRestoreAcrossSceneReload()
    {
        yield return new EnterPlayMode();
        const string path = "Assets/Scenes/GameScene.unity";
        const string gain = "SurvivalArena.Audio.Music";
        const string mute = "SurvivalArena.Audio.SoundOn";
        bool hadGain = PlayerPrefs.HasKey(gain), hadMute = PlayerPrefs.HasKey(mute);
        float oldGain = PlayerPrefs.GetFloat(gain);
        int oldMute = PlayerPrefs.GetInt(mute);
        try
        {
            yield return SceneManager.LoadSceneAsync(path);
            var safe = Object.FindFirstObjectByType<SafeAreaPanel>().transform;
            safe.Find("Pause Panel/Options/Music Control/Volume").GetComponent<Slider>().value = .37f;
            safe.Find("Pause Panel/Options/Sound Control/Mute").GetComponent<Toggle>().isOn = false;
            yield return SceneManager.LoadSceneAsync(path);
            safe = Object.FindFirstObjectByType<SafeAreaPanel>().transform;
            Assert.AreEqual(.37f, safe.Find("Pause Panel/Options/Music Control/Volume").GetComponent<Slider>().value, .001f);
            Assert.IsFalse(safe.Find("Pause Panel/Options/Sound Control/Mute").GetComponent<Toggle>().isOn);
            var sources = Object.FindFirstObjectByType<ArenaAudio>().GetComponents<AudioSource>();
            Assert.AreEqual(7, sources.Length);
            Assert.AreEqual(1, sources.Count(source => source.loop && source.clip));
        }
        finally
        {
            if (hadGain) PlayerPrefs.SetFloat(gain, oldGain); else PlayerPrefs.DeleteKey(gain);
            if (hadMute) PlayerPrefs.SetInt(mute, oldMute); else PlayerPrefs.DeleteKey(mute);
            PlayerPrefs.Save();
        }
        yield return new ExitPlayMode();
    }
}
