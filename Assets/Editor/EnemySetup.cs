using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class EnemySetup
{
    private const string Menu = "Tools/Survival Arena/Set Up Grunt Spawning";
    private const string Folder = "Assets/Enemies";
    private const string DefinitionPath = Folder + "/Grunt.asset";
    private const string PrefabPath = Folder + "/Grunt.prefab";
    private const string CirclePath =
        "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Circle.png";

    [MenuItem(Menu, true)]
    private static bool CanSetUp() =>
        !EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage() == null &&
        SceneManager.GetActiveScene().path == "Assets/Scenes/GameScene.unity";

    [MenuItem(Menu)]
    private static void SetUp()
    {
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var player = roots.SelectMany(root => root.GetComponentsInChildren<PlayerMovement>()).Single();
        var camera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>()).Single(c => c.CompareTag("MainCamera"));
        var arena = roots.SelectMany(root => root.GetComponentsInChildren<ArenaBounds>()).Single();
        var spawner = roots.SelectMany(root => root.GetComponentsInChildren<EnemySpawner>(true)).SingleOrDefault();

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets", "Enemies");
        var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(DefinitionPath);
        if (!definition)
        {
            if (AssetDatabase.LoadMainAssetAtPath(DefinitionPath))
                throw new InvalidOperationException($"Expected an EnemyDefinition at {DefinitionPath}.");
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            AssetDatabase.CreateAsset(definition, DefinitionPath);
        }
        LoadOrCreateGrunt(player.GetComponent<SpriteRenderer>());

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set Up Grunt Spawning");
        if (!spawner)
        {
            var obj = new GameObject("EnemySpawner");
            Undo.RegisterCreatedObjectUndo(obj, "Create EnemySpawner");
            spawner = Undo.AddComponent<EnemySpawner>(obj);
        }
        var settings = new SerializedObject(spawner);
        settings.FindProperty("player").objectReferenceValue = player.transform;
        settings.FindProperty("worldCamera").objectReferenceValue = camera;
        settings.FindProperty("arena").objectReferenceValue = arena;
        var variants = settings.FindProperty("variants");
        variants.arraySize = 3;
        variants.GetArrayElementAtIndex(0).FindPropertyRelative("definition").objectReferenceValue = definition;
        settings.ApplyModifiedProperties();
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save GameScene.");
    }

    private static EnemyMovement LoadOrCreateGrunt(SpriteRenderer playerRenderer)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing)
        {
            if (existing.TryGetComponent<EnemyMovement>(out var movement)) return movement;
            throw new InvalidOperationException($"Expected an enemy prefab at {PrefabPath}.");
        }

        var circle = AssetDatabase.LoadAllAssetsAtPath(CirclePath).OfType<Sprite>().Single();
        var grunt = new GameObject("Grunt");
        try
        {
            grunt.transform.localScale = Vector3.one * 0.8f;
            var renderer = grunt.AddComponent<SpriteRenderer>();
            renderer.sprite = circle;
            renderer.color = new Color32(232, 97, 60, 255);
            renderer.sharedMaterial = playerRenderer.sharedMaterial;
            renderer.sortingLayerID = playerRenderer.sortingLayerID;
            renderer.sortingOrder = playerRenderer.sortingOrder;
            var body = grunt.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            grunt.AddComponent<CircleCollider2D>().radius = 0.5f;
            grunt.AddComponent<EnemyMovement>();
            return PrefabUtility.SaveAsPrefabAsset(grunt, PrefabPath).GetComponent<EnemyMovement>();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(grunt);
        }
    }
}
