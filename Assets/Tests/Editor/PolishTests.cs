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
    public IEnumerator OverkillFlashAndNumbersSurviveEnemyReuse()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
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
            safe.Find("Music Control/Volume").GetComponent<Slider>().value = .37f;
            safe.Find("Sound Control/Mute").GetComponent<Toggle>().isOn = false;
            yield return SceneManager.LoadSceneAsync(path);
            safe = Object.FindFirstObjectByType<SafeAreaPanel>().transform;
            Assert.AreEqual(.37f, safe.Find("Music Control/Volume").GetComponent<Slider>().value, .001f);
            Assert.IsFalse(safe.Find("Sound Control/Mute").GetComponent<Toggle>().isOn);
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
