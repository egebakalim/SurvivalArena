using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WaveSetup
{
    private const string Menu = "Tools/Survival Arena/Set Up Enemy Waves";
    private const string Next = "Tools/Survival Arena/Testing/Advance to Next Wave";
    private const string Folder = "Assets/Enemies/";

    [MenuItem(Menu, true)]
    private static bool CanSetUp() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        PrefabStageUtility.GetCurrentPrefabStage() == null && SceneManager.GetActiveScene().path == "Assets/Scenes/GameScene.unity";

    [MenuItem(Menu)]
    public static void SetUp()
    {
        if (!CanSetUp()) throw new InvalidOperationException("Open GameScene in Edit Mode.");
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        T Find<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
        var spawner = Find<EnemySpawner>();
        var run = Find<GameManager>();
        var grunt = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Grunt.prefab");
        var parent = roots.Single(r => r.name == "Object Pools");
        var schedule = GetSchedule();
        if (!schedule.IsValid()) throw new InvalidOperationException("Check the wave order, limits, weights and intervals.");
        if (!spawner.TryGetComponent<WaveController>(out var controller))
            controller = Undo.AddComponent<WaveController>(spawner.gameObject);
        var control = new SerializedObject(controller);
        RunSetup.Bind(control, "schedule", schedule);
        RunSetup.Bind(control, "run", run);
        control.ApplyModifiedProperties();

        var config = new SerializedObject(spawner);
        RunSetup.Bind(config, "waves", controller);
        var slots = config.FindProperty("variants");
        slots.arraySize = 3;
        BindSlot(0, grunt, AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Folder + "Grunt.asset"), 76);
        BindSlot(1, GetPrefab(grunt, "Runner", "HexagonPointTop", new Color32(255, 222, 57, 255), .8f),
            GetDefinition("Runner", 10, 3.8f, 8, .8f, 7), 24);
        BindSlot(2, GetPrefab(grunt, "Brute", "HexagonFlatTop", new Color32(174, 94, 211, 255), 1.4f),
            GetDefinition("Brute", 60, 1.4f, 20, 1.2f, 15), 24);
        config.ApplyModifiedProperties();

        var label = RunSetup.Label(Find<RunUI>().transform, "Wave", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RunSetup.FontPath),
            $"Wave 1 / {schedule.Count}", 30, 1f, -375, 46);
        var view = new SerializedObject(RunSetup.Component<WaveHUD>(label.rectTransform));
        RunSetup.Bind(view, "waves", controller);
        RunSetup.Bind(view, "label", label);
        view.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");

        void BindSlot(int index, GameObject prefab, EnemyDefinition definition, int warm)
        {
            var pool = PoolingSetup.GetPool<EnemyPool, EnemyLife>(parent, prefab.GetComponent<EnemyLife>());
            var limits = new SerializedObject(pool);
            limits.FindProperty("prewarmCount").intValue = warm;
            limits.FindProperty("maxActive").intValue = EnemySpawner.HardLimit;
            limits.FindProperty("maxRetained").intValue = EnemySpawner.HardLimit;
            limits.ApplyModifiedProperties();
            var slot = slots.GetArrayElementAtIndex(index);
            slot.FindPropertyRelative("definition").objectReferenceValue = definition;
            slot.FindPropertyRelative("pool").objectReferenceValue = pool;
        }
    }

    private static GameObject GetPrefab(GameObject grunt, string name, string shape, Color color, float size)
    {
        string path = Folder + name + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing) return existing;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(grunt);
        try
        {
            var renderer = instance.GetComponent<SpriteRenderer>();
            float diameter = renderer.sprite.bounds.size.x;
            var sprite = AssetDatabase.LoadAllAssetsAtPath(
                $"Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/{shape}.png").OfType<Sprite>().Single();
            renderer.sprite = sprite;
            renderer.color = color;
            float reach = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            instance.transform.localScale *= size * diameter / reach;
            var circle = instance.GetComponent<CircleCollider2D>();
            circle.radius = reach / 2f;
            instance.name = name;
            foreach (var obj in new UnityEngine.Object[] { renderer, instance.transform, circle })
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            return PrefabUtility.SaveAsPrefabAsset(instance, path);
        }
        finally { UnityEngine.Object.DestroyImmediate(instance); }
    }

    private static EnemyDefinition GetDefinition(string name, int hp, float speed, int damage, float cooldown, int xp)
    {
        string path = Folder + name + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
        if (asset) return asset;
        asset = ScriptableObject.CreateInstance<EnemyDefinition>();
        var fields = new SerializedObject(asset);
        fields.FindProperty("displayName").stringValue = name;
        fields.FindProperty("maximumHealth").intValue = hp;
        fields.FindProperty("movementSpeed").floatValue = speed;
        fields.FindProperty("contactDamage").intValue = damage;
        fields.FindProperty("contactCooldown").floatValue = cooldown;
        fields.FindProperty("experienceReward").intValue = xp;
        fields.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static WaveSchedule GetSchedule()
    {
        const string path = Folder + "Survival Waves.asset";
        var asset = AssetDatabase.LoadAssetAtPath<WaveSchedule>(path);
        if (asset) return asset;
        asset = ScriptableObject.CreateInstance<WaveSchedule>();
        var config = new SerializedObject(asset);
        var rows = config.FindProperty("waves");
        rows.arraySize = 5;
        Row(0, 0, .8f, 1, 60, 100, 0, 0);
        Row(1, 60, .65f, 1, 75, 75, 25, 0);
        Row(2, 120, .5f, 1, 90, 60, 30, 10);
        Row(3, 180, .45f, 2, 105, 45, 35, 20);
        Row(4, 240, .35f, 2, 120, 35, 40, 25);
        config.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(asset, path);
        return asset;

        void Row(int i, int time, float interval, int batch, int cap, int grunt, int runner, int brute)
        {
            var row = rows.GetArrayElementAtIndex(i);
            row.FindPropertyRelative("startTime").intValue = time;
            row.FindPropertyRelative("interval").floatValue = interval;
            row.FindPropertyRelative("batchSize").intValue = batch;
            row.FindPropertyRelative("activeLimit").intValue = cap;
            row.FindPropertyRelative("gruntWeight").intValue = grunt;
            row.FindPropertyRelative("runnerWeight").intValue = runner;
            row.FindPropertyRelative("bruteWeight").intValue = brute;
        }
    }

    [MenuItem(Next, true)]
    private static bool CanAdvance() => Application.isPlaying && UnityEngine.Object.FindFirstObjectByType<WaveController>() is { Playing: true } waves &&
        waves.Index + 1 < waves.Count;

    [MenuItem(Next)]
    private static void Advance() => UnityEngine.Object.FindFirstObjectByType<WaveController>().AdvanceForTesting();
}
