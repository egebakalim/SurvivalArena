using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MagicBoltSetup
{
    private const string Menu = "Tools/Survival Arena/Set Up Magic Bolt";
    private const string Folder = "Assets/Weapons";
    private const string PrefabPath = Folder + "/MagicBoltProjectile.prefab";
    private const string DefinitionPath = Folder + "/MagicBolt.asset";

    [MenuItem(Menu, true)]
    private static bool CanSetUp() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        PrefabStageUtility.GetCurrentPrefabStage() == null &&
        SceneManager.GetActiveScene().path == "Assets/Scenes/GameScene.unity";

    [MenuItem(Menu)]
    private static void SetUp()
    {
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var player = roots.SelectMany(root => root.GetComponentsInChildren<PlayerMovement>()).Single();
        var spawner = roots.SelectMany(root => root.GetComponentsInChildren<EnemySpawner>()).Single();
        if (!player.TryGetComponent<Health>(out var health))
            throw new InvalidOperationException("Magic Bolt requires the player's Milestone 6 Health component.");

        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Weapons");
        var projectile = GetProjectile(player.GetComponent<SpriteRenderer>());
        var definition = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(DefinitionPath);
        if (!definition)
        {
            if (AssetDatabase.LoadMainAssetAtPath(DefinitionPath))
                throw new InvalidOperationException("A different asset occupies " + DefinitionPath);
            definition = ScriptableObject.CreateInstance<WeaponDefinition>();
            AssetDatabase.CreateAsset(definition, DefinitionPath);
        }
        if (!definition.ProjectilePrefab)
        {
            var config = new SerializedObject(definition);
            config.FindProperty("projectilePrefab").objectReferenceValue = projectile;
            config.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(definition);
        }

        var weapon = player.GetComponents<AutoWeapon>().FirstOrDefault(component =>
            new SerializedObject(component).FindProperty("definition").objectReferenceValue == definition);
        if (!weapon) weapon = Undo.AddComponent<AutoWeapon>(player.gameObject);
        var settings = new SerializedObject(weapon);
        settings.FindProperty("definition").objectReferenceValue = definition;
        settings.FindProperty("targets").objectReferenceValue = spawner;
        settings.FindProperty("wielder").objectReferenceValue = health;
        settings.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");
    }

    private static Projectile GetProjectile(SpriteRenderer player)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing)
        {
            if (existing.TryGetComponent<Projectile>(out var bolt)) return bolt;
            throw new InvalidOperationException("Expected a Projectile at " + PrefabPath);
        }

        const string circlePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Circle.png";
        var circle = AssetDatabase.LoadAllAssetsAtPath(circlePath).OfType<Sprite>().Single();
        var obj = new GameObject("Magic Bolt Projectile");
        try
        {
            obj.transform.localScale = Vector3.one * 0.28f;
            var sprite = obj.AddComponent<SpriteRenderer>();
            sprite.sprite = circle;
            sprite.color = new Color32(142, 224, 255, 255);
            sprite.sharedMaterial = player.sharedMaterial;
            sprite.sortingLayerID = player.sortingLayerID;
            sprite.sortingOrder = player.sortingOrder + 1;
            var body = obj.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            obj.AddComponent<Projectile>();
            return PrefabUtility.SaveAsPrefabAsset(obj, PrefabPath).GetComponent<Projectile>();
        }
        finally { UnityEngine.Object.DestroyImmediate(obj); }
    }
}
