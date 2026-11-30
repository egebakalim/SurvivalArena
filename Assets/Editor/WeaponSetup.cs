using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using static RunSetup;

internal static class WeaponSetup
{
    internal static WeaponInventory Configure(AutoWeapon bolt, GameManager run, EnemySpawner enemies, RunUI hud, TMP_FontAsset font)
    {
        var host = bolt.gameObject;
        var inventory = Ensure<WeaponInventory>(host);
        var config = new SerializedObject(inventory);
        Bind(config, "run", run);
        config.ApplyModifiedProperties();

        var playerSprite = host.GetComponent<SpriteRenderer>();
        const string spritePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/IsometricDiamond.png";
        var diamond = AssetDatabase.LoadAllAssetsAtPath(spritePath).OfType<Sprite>().Single();
        var mount = ChildObject(host.transform, "Orbiting Blades");
        var orbit = new SerializedObject(Ensure<OrbitingBlades>(host));
        Bind(orbit, "definition", Definition("Orbiting Blades", 8, .5f, 1.8f));
        var blades = orbit.FindProperty("blades");
        blades.arraySize = 6;
        for (int i = 0; i < blades.arraySize; i++)
        {
            var child = ChildObject(mount, $"Blade {i + 1}");
            child.localScale = new Vector3(.64f / diamond.bounds.size.x, .18f / diamond.bounds.size.y, 1f);
            var blade = Ensure<SpriteRenderer>(child.gameObject);
            blade.sprite = diamond;
            blade.color = new Color32(204, 235, 255, 255);
            blade.sharedMaterial = playerSprite.sharedMaterial;
            blade.sortingLayerID = playerSprite.sortingLayerID;
            blade.sortingOrder = playerSprite.sortingOrder + 1;
            blade.enabled = false;
            blades.GetArrayElementAtIndex(i).objectReferenceValue = blade;
        }
        orbit.ApplyModifiedProperties();

        var ring = Ensure<LineRenderer>(ChildObject(host.transform, "Arcane Pulse Ring").gameObject);
        ring.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.startWidth = ring.endWidth = .055f;
        ring.startColor = ring.endColor = new Color32(190, 145, 255, 220);
        ring.sortingLayerID = playerSprite.sortingLayerID;
        ring.sortingOrder = playerSprite.sortingOrder + 1;
        ring.positionCount = 64;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = 2f * Mathf.PI * i / ring.positionCount;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)));
        }
        ring.enabled = false;
        var pulse = new SerializedObject(Ensure<ArcanePulse>(host));
        Bind(pulse, "definition", Definition("Arcane Pulse", 12, 2.5f, 3.5f));
        Bind(pulse, "targets", enemies);
        Bind(pulse, "ring", ring);
        pulse.ApplyModifiedProperties();

        var label = Label(hud.transform, "Weapons", font, "Bolt Lv.1", 30, 1f, -326, 48);
        label.enableAutoSizing = true;
        label.fontSizeMin = 20;
        label.fontSizeMax = 30;
        var view = new SerializedObject(Ensure<WeaponHUD>(label.gameObject));
        Bind(view, "inventory", inventory);
        Bind(view, "run", run);
        Bind(view, "label", label);
        view.ApplyModifiedProperties();
        return inventory;
    }

    private static Transform ChildObject(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (!child)
        {
            child = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(child.gameObject, "Create weapon visual");
            Undo.SetTransformParent(child, parent, "Parent weapon visual");
            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.identity;
        }
        Undo.RecordObject(child, "Configure weapon visual");
        return child;
    }

    private static T Ensure<T>(GameObject host) where T : Component
    {
        if (!host.TryGetComponent<T>(out var component)) component = Undo.AddComponent<T>(host);
        Undo.RecordObject(component, "Configure weapons");
        return component;
    }

    private static WeaponDefinition Definition(string title, int damage, float interval, float radius)
    {
        string path = $"Assets/Weapons/{title}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
        if (asset) return asset;
        asset = ScriptableObject.CreateInstance<WeaponDefinition>();
        var config = new SerializedObject(asset);
        config.FindProperty("displayName").stringValue = title;
        config.FindProperty("damage").intValue = damage;
        config.FindProperty("attackInterval").floatValue = interval;
        config.FindProperty("targetingRange").floatValue = radius;
        config.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private const string GrantMenu = "Tools/Survival Arena/Testing/Grant One Level";
    [MenuItem(GrantMenu, true)]
    private static bool CanGrant() => Application.isPlaying &&
        Object.FindFirstObjectByType<GameManager>()?.State == GameState.Playing;

    [MenuItem(GrantMenu)]
    private static void Grant()
    {
        var xp = Object.FindFirstObjectByType<PlayerExperience>();
        xp.TryAddExperience(xp.RequiredExperience - xp.CurrentExperience);
    }
}
