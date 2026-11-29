using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ExperienceSetup
{
    private const string Menu = "Tools/Survival Arena/Set Up Experience Gems";
    private const string GemPath = "Assets/Pickups/ExperienceGem.prefab";

    [MenuItem(Menu, true)]
    private static bool CanSetUp() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        PrefabStageUtility.GetCurrentPrefabStage() == null &&
        SceneManager.GetActiveScene().path == "Assets/Scenes/GameScene.unity";

    [MenuItem(Menu)]
    private static void SetUp()
    {
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        T Find<T>() where T : Component =>
            roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
        var player = Find<PlayerMovement>();
        var enemies = Find<EnemyPool>();
        var manager = Find<GameManager>();
        var hud = Find<RunUI>();
        var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Enemies/Grunt.asset");
        if (!definition) throw new InvalidOperationException("Set up the existing Grunt first.");
        EditorUtility.SetDirty(definition);
        AssetDatabase.SaveAssetIfDirty(definition);
        var prefab = GetPrefab(player.GetComponent<SpriteRenderer>());
        var xp = Ensure<PlayerExperience>(player.gameObject);
        var pool = roots.SelectMany(r => r.GetComponentsInChildren<ExperienceGemPool>(true)).SingleOrDefault();
        if (!pool)
        {
            var go = new GameObject("Experience Gem Pool");
            Undo.RegisterCreatedObjectUndo(go, "Create experience gem pool");
            Undo.SetTransformParent(go.transform, enemies.transform.parent, "Parent gem pool");
            pool = Undo.AddComponent<ExperienceGemPool>(go);
        }
        var config = new SerializedObject(pool);
        config.FindProperty("prefab").objectReferenceValue = prefab;
        config.FindProperty("enemies").objectReferenceValue = enemies;
        config.FindProperty("player").objectReferenceValue = xp;
        config.FindProperty("run").objectReferenceValue = manager;
        config.ApplyModifiedProperties();

        var bar = Child(hud.transform, "Experience Bar");
        bar.anchorMin = new Vector2(.14f, 1f);
        bar.anchorMax = new Vector2(.86f, 1f);
        bar.offsetMin = new Vector2(0, -292);
        bar.offsetMax = new Vector2(0, -244);
        SetImage(bar, new Color32(15, 37, 52, 240));
        var fill = Child(bar, "Experience Fill");
        fill.anchorMax = new Vector2(0, 1);
        SetImage(fill, new Color32(14, 115, 162, 255));
        var label = Ensure<TextMeshProUGUI>(Child(bar, "Experience Label").gameObject);
        Undo.RecordObject(label, "Configure experience label");
        label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        label.fontSize = 30;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = $"Level 1    0 / {xp.RequiredExperience} XP";
        var view = new SerializedObject(Ensure<ExperienceHUD>(bar.gameObject));
        view.FindProperty("player").objectReferenceValue = xp;
        view.FindProperty("fill").objectReferenceValue = fill;
        view.FindProperty("label").objectReferenceValue = label;
        view.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");
    }

    private static T Ensure<T>(GameObject go) where T : Component =>
        go.TryGetComponent<T>(out var component) ? component : Undo.AddComponent<T>(go);

    private static RectTransform Child(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (!child)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create experience HUD");
            Undo.SetTransformParent(go.transform, parent, "Parent experience HUD");
            child = go.transform;
            child.localScale = Vector3.one;
            child.localRotation = Quaternion.identity;
        }
        var rect = (RectTransform)child;
        Undo.RecordObject(rect, "Configure experience HUD");
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static void SetImage(RectTransform rect, Color color)
    {
        var image = Ensure<Image>(rect.gameObject);
        Undo.RecordObject(image, "Configure experience bar");
        image.color = color;
        image.raycastTarget = false;
    }

    private static ExperienceGem GetPrefab(SpriteRenderer player)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(GemPath);
        if (existing)
        {
            if (existing.TryGetComponent<ExperienceGem>(out var gem)) return gem;
            throw new InvalidOperationException($"Expected an ExperienceGem at {GemPath}.");
        }
        if (!AssetDatabase.IsValidFolder("Assets/Pickups")) AssetDatabase.CreateFolder("Assets", "Pickups");
        const string path = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/IsometricDiamond.png";
        var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single();
        var temp = new GameObject("ExperienceGem");
        try
        {
            var renderer = temp.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color32(40, 237, 255, 255);
            renderer.sharedMaterial = player.sharedMaterial;
            renderer.sortingLayerID = player.sortingLayerID;
            renderer.sortingOrder = player.sortingOrder;
            temp.transform.localScale = new Vector3(.45f / sprite.bounds.size.x, .53f / sprite.bounds.size.y, 1f);
            temp.AddComponent<ExperienceGem>();
            return PrefabUtility.SaveAsPrefabAsset(temp, GemPath).GetComponent<ExperienceGem>();
        }
        finally { UnityEngine.Object.DestroyImmediate(temp); }
    }
}
