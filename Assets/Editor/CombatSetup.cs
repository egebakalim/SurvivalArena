using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class CombatSetup
{
    private const string Menu = "Tools/Survival Arena/Set Up Health and Damage";
    private const string TestMenu = "Tools/Survival Arena/Test/Damage Selected Enemy (10 HP)";
    private const string PrefabPath = "Assets/Enemies/Grunt.prefab";

    [MenuItem(Menu, true)]
    private static bool CanSetUp() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        PrefabStageUtility.GetCurrentPrefabStage() == null &&
        SceneManager.GetActiveScene().path == "Assets/Scenes/GameScene.unity";

    [MenuItem(Menu)]
    private static void SetUp()
    {
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var player = roots.SelectMany(r => r.GetComponentsInChildren<PlayerMovement>()).Single();
        var safeArea = roots.SelectMany(r => r.GetComponentsInChildren<SafeAreaPanel>()).Single();
        var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset");
        if (!definition) throw new InvalidOperationException("Configure Grunt spawning first.");

        // Re-serialize the new field defaults, keeping the asset GUID and existing tuning.
        EditorUtility.SetDirty(definition);
        AssetDatabase.SaveAssetIfDirty(definition);
        using (var prefab = new PrefabUtility.EditPrefabContentsScope(PrefabPath))
        {
            var grunt = prefab.prefabContentsRoot;
            if (!grunt.TryGetComponent<Health>(out _))
                ConfigureNewHealth(grunt.AddComponent<Health>(), definition.MaximumHealth, 0f);
            if (!grunt.TryGetComponent<EnemyLife>(out _)) grunt.AddComponent<EnemyLife>();
            // Sleeping bodies do not receive collision-stay callbacks.
            grunt.GetComponent<Rigidbody2D>().sleepMode = RigidbodySleepMode2D.NeverSleep;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set Up Health and Damage");
        if (!player.TryGetComponent<Health>(out var health))
        {
            health = Undo.AddComponent<Health>(player.gameObject);
            ConfigureNewHealth(health, 100, 0.5f);
        }
        if (!player.TryGetComponent<PlayerDeath>(out _)) Undo.AddComponent<PlayerDeath>(player.gameObject);

        var bar = Child(safeArea.transform, "Player Health", out bool newBar);
        if (newBar)
        {
            bar.anchorMin = new Vector2(0.14f, 1f);
            bar.anchorMax = new Vector2(0.86f, 1f);
            bar.offsetMin = new Vector2(0, -96);
            bar.offsetMax = new Vector2(0, -40);
        }
        AddImage(bar, new Color32(25, 32, 38, 235));
        var fill = Child(bar, "Fill", out _);
        AddImage(fill, new Color32(32, 118, 65, 255));
        var text = Child(bar, "Health Label", out _);
        if (!text.TryGetComponent<Text>(out var label))
        {
            label = Undo.AddComponent<Text>(text.gameObject);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 32;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.text = $"{health.MaximumHealth} / {health.MaximumHealth}";
        }
        if (!bar.TryGetComponent<PlayerHealthUI>(out var hud))
            hud = Undo.AddComponent<PlayerHealthUI>(bar.gameObject);
        var bindings = new SerializedObject(hud);
        bindings.FindProperty("playerHealth").objectReferenceValue = health;
        bindings.FindProperty("fill").objectReferenceValue = fill;
        bindings.FindProperty("label").objectReferenceValue = label;
        bindings.ApplyModifiedProperties();
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");
    }

    private static void ConfigureNewHealth(Health health, int maximum, float invulnerability)
    {
        var config = new SerializedObject(health);
        config.FindProperty("maximumHealth").intValue = maximum;
        config.FindProperty("invulnerabilityDuration").floatValue = invulnerability;
        config.ApplyModifiedProperties();
    }

    private static RectTransform Child(Transform parent, string name, out bool created)
    {
        var child = parent.Find(name);
        created = child == null;
        if (!created) return (RectTransform)child;
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Create health HUD");
        Undo.SetTransformParent(go.transform, parent, "Parent health HUD");
        var rect = (RectTransform)go.transform;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static void AddImage(RectTransform rect, Color color)
    {
        if (rect.TryGetComponent<Image>(out _)) return;
        var image = Undo.AddComponent<Image>(rect.gameObject);
        image.color = color;
        image.raycastTarget = false;
    }

    [MenuItem(TestMenu, true)]
    private static bool CanTest() => EditorApplication.isPlaying && Selection.activeGameObject &&
        Application.IsPlaying(Selection.activeGameObject) && Selection.activeGameObject.GetComponent<EnemyLife>();

    [MenuItem(TestMenu)]
    private static void DamageSelectedEnemy()
    {
        if (CanTest()) Selection.activeGameObject.GetComponent<Health>().TryApplyDamage(10);
    }
}
