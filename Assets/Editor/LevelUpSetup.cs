using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static RunSetup;

public static class LevelUpSetup
{
    private const string Menu = "Tools/Survival Arena/Set Up Level Upgrades";
    private const string Folder = "Assets/Upgrades";

    private const string WeaponsMenu = "Tools/Survival Arena/Set Up Weapon Inventory";

    [MenuItem(WeaponsMenu, true)]
    [MenuItem(Menu, true)]
    private static bool CanSetUp() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        PrefabStageUtility.GetCurrentPrefabStage() == null &&
        SceneManager.GetActiveScene().path == "Assets/Scenes/GameScene.unity";

    [MenuItem(WeaponsMenu)]
    [MenuItem(Menu)]
    public static void SetUp()
    {
        if (!CanSetUp()) throw new InvalidOperationException("Open GameScene in Edit Mode.");
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        T Find<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
        var xp = Find<PlayerExperience>();
        var manager = Find<GameManager>();
        var safe = Find<SafeAreaPanel>();
        var hud = Find<RunUI>();
        var bolt = Find<AutoWeapon>();
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Upgrades");
        var inventory = WeaponSetup.Configure(bolt, manager, Find<EnemySpawner>(), hud, font);
        var catalog = new[] {
            Definition("power-surge", "Power Surge", "+20% weapon damage.", UpgradeType.WeaponDamage, .2f),
            Definition("rapid-casting", "Rapid Casting", "Reduce attack intervals and blade hit cooldown by 15% of base.", UpgradeType.AttackInterval, .15f),
            Definition("swift-steps", "Swift Steps", "+10% base movement speed.", UpgradeType.MovementSpeed, .1f),
            Definition("magnetic-field", "Magnetic Field", "+25% base gem attraction radius.", UpgradeType.AttractionRadius, .25f),
            Definition("vitality", "Vitality", "+20 maximum health. Heal 20 HP.", UpgradeType.MaximumHealth, 20),
            Definition("extended-reach", "Extended Reach", "+15% weapon range and radius.", UpgradeType.TargetingRange, .15f),
            Definition("unlock-blades", "Unlock Orbiting Blades", "Equip two blades that circle you and strike nearby enemies.", UpgradeType.UnlockWeapon, 1, WeaponKind.OrbitingBlades, 1),
            Definition("unlock-pulse", "Unlock Arcane Pulse", "Equip a pulse that damages nearby enemies together.", UpgradeType.UnlockWeapon, 1, WeaponKind.ArcanePulse, 1),
            Definition("improve-bolt", "Upgrade Magic Bolt", "Add 5 base damage per bolt.", UpgradeType.ImproveWeapon, 1, WeaponKind.MagicBolt, 4),
            Definition("improve-blades", "Upgrade Orbiting Blades", "Add one orbiting blade.", UpgradeType.ImproveWeapon, 1, WeaponKind.OrbitingBlades, 4),
            Definition("improve-pulse", "Upgrade Arcane Pulse", "Expand the base pulse radius by 0.5 units.", UpgradeType.ImproveWeapon, 1, WeaponKind.ArcanePulse, 4)
        };
        if (catalog.Any(d => string.IsNullOrWhiteSpace(d.Identifier)) ||
            catalog.Select(d => d.Identifier).Distinct().Count() != catalog.Length)
            throw new InvalidOperationException("Each upgrade needs a unique, nonempty identifier.");

        if (!xp.TryGetComponent<PlayerUpgrades>(out var upgrades)) upgrades = Undo.AddComponent<PlayerUpgrades>(xp.gameObject);
        var runtime = new SerializedObject(upgrades);
        Bind(runtime, "experience", xp);
        Bind(runtime, "movement", xp.GetComponent<PlayerMovement>());
        Bind(runtime, "health", xp.GetComponent<Health>());
        Bind(runtime, "inventory", inventory);
        AssignArray(runtime, "catalog", catalog);
        runtime.ApplyModifiedProperties();
        var game = new SerializedObject(manager);
        Bind(game, "upgrades", upgrades);
        game.ApplyModifiedProperties();

        var panel = Child(safe.transform, "LevelUpPanel");
        Stretch(panel);
        panel.SetAsLastSibling();
        var backdrop = Component<Image>(panel);
        backdrop.color = new Color32(15, 28, 40, 248);
        backdrop.raycastTarget = true;
        var content = UITransitionSetup.LevelContent(panel);
        Text(content, "Heading", font, "LEVEL UP", 70, .74f, .86f);
        var level = Text(content, "Level", font, "Level 2", 40, .67f, .74f);
        var buttons = new Button[3];
        var labels = new TMP_Text[3];
        for (int i = 0; i < buttons.Length; i++)
        {
            var rect = Child(content, $"Choice {i + 1}");
            float top = .65f - i * .17f;
            Anchors(rect, .08f, top - .145f, top);
            var face = Component<Image>(rect);
            face.color = new Color32(33, 92, 107, 255);
            face.raycastTarget = true;
            buttons[i] = Component<Button>(rect);
            buttons[i].targetGraphic = face;
            labels[i] = Text(rect, "Caption", font, "Upgrade", 39, .04f, .96f);
        }
        var view = new SerializedObject(Component<LevelUpUI>((RectTransform)hud.transform));
        Bind(view, "panel", panel.gameObject);
        Bind(view, "manager", manager);
        Bind(view, "upgrades", upgrades);
        Bind(view, "level", level);
        AssignArray(view, "buttons", buttons);
        AssignArray(view, "labels", labels);
        view.ApplyModifiedProperties();
        UITransitionSetup.ConfigureLevelUp(view.targetObject as LevelUpUI);
        Undo.RecordObject(panel.gameObject, "Hide level-up panel");
        panel.gameObject.SetActive(false);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");
    }

    private static UpgradeDefinition Definition(string id, string title, string description, UpgradeType type, float amount, WeaponKind weapon = WeaponKind.MagicBolt, int maximumRank = 5)
    {
        string path = $"{Folder}/{title}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
        if (existing)
        {
            // Migrate only the three original Bolt-specific captions; retain designer edits.
            if (existing.Description == "+20% base Magic Bolt damage." ||
                existing.Description == "Reduce base Magic Bolt interval by 15%." ||
                existing.Description == "+15% base Magic Bolt range.")
            {
                var migration = new SerializedObject(existing);
                migration.FindProperty("description").stringValue = description;
                migration.ApplyModifiedProperties();
            }
            return existing;
        }
        var asset = ScriptableObject.CreateInstance<UpgradeDefinition>();
        var fields = new SerializedObject(asset);
        fields.FindProperty("identifier").stringValue = id;
        fields.FindProperty("displayName").stringValue = title;
        fields.FindProperty("description").stringValue = description;
        fields.FindProperty("type").enumValueIndex = (int)type;
        fields.FindProperty("weapon").enumValueIndex = (int)weapon;
        fields.FindProperty("maximumRank").intValue = maximumRank;
        fields.FindProperty("magnitude").floatValue = amount;
        fields.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static TMP_Text Text(RectTransform parent, string name, TMP_FontAsset font, string caption, float size, float bottom, float top)
    {
        var label = Label(parent, name, font, caption, size, .5f, 0, 80);
        Anchors(label.rectTransform, .04f, bottom, top);
        label.enableAutoSizing = true;
        label.fontSizeMin = 18;
        label.fontSizeMax = size;
        return label;
    }

    private static void Anchors(RectTransform rect, float inset, float bottom, float top)
    {
        rect.anchorMin = new Vector2(inset, bottom);
        rect.anchorMax = new Vector2(1 - inset, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void AssignArray(SerializedObject config, string field, UnityEngine.Object[] items)
    {
        var array = config.FindProperty(field);
        array.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }
}
