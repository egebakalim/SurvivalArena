using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PoolingSetup
{
    private const string Command = "Tools/Survival Arena/Set Up Object Pools";

    [MenuItem(Command, true)]
    private static bool CanSetUp() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        PrefabStageUtility.GetCurrentPrefabStage() == null &&
        SceneManager.GetActiveScene().path == "Assets/Scenes/GameScene.unity";

    [MenuItem(Command)]
    private static void SetUp()
    {
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var spawner = roots.SelectMany(r => r.GetComponentsInChildren<EnemySpawner>(true)).Single();
        var weapons = roots.SelectMany(r => r.GetComponentsInChildren<AutoWeapon>(true)).ToArray();
        var enemy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Enemies/Grunt.prefab");
        if (!enemy || !enemy.TryGetComponent<EnemyLife>(out var life))
            throw new InvalidOperationException("Configure the Grunt prefab before setting up pools.");

        var parent = roots.SingleOrDefault(r => r.name == "Object Pools");
        if (!parent) parent = Create("Object Pools", null);
        var settings = new SerializedObject(spawner);
        var variants = settings.FindProperty("variants");
        variants.arraySize = 3;
        variants.GetArrayElementAtIndex(0).FindPropertyRelative("pool").objectReferenceValue = GetPool<EnemyPool, EnemyLife>(parent, life);
        settings.ApplyModifiedProperties();
        foreach (var weapon in weapons)
        {
            var definition = new SerializedObject(weapon).FindProperty("definition").objectReferenceValue as WeaponDefinition;
            if (!definition || !definition.ProjectilePrefab)
                throw new InvalidOperationException("Assign the projectile weapon definition first.");
            Bind(weapon, "pool", GetPool<ProjectilePool, Projectile>(parent, definition.ProjectilePrefab));
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");
    }

    internal static P GetPool<P,T>(GameObject parent, T prefab) where P : PrefabPool<T> where T : Component
    {
        var pool = parent.GetComponentsInChildren<P>(true).SingleOrDefault(p => p.Prefab == prefab);
        if (pool) return pool;
        pool = Undo.AddComponent<P>(Create(prefab.name + " Pool", parent.transform));
        Bind(pool, "prefab", prefab);
        return pool;
    }

    private static void Bind(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var settings = new SerializedObject(target);
        settings.FindProperty(field).objectReferenceValue = value;
        settings.ApplyModifiedProperties();
    }

    private static GameObject Create(string name, Transform parent)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Set Up Object Pools");
        if (parent) Undo.SetTransformParent(go.transform, parent, "Parent pool");
        return go;
    }
}
