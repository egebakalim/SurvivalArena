using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class RunSetup
{
    private const string Menu = "Tools/Survival Arena/Set Up Survival Run";
    internal const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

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

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (!font) throw new InvalidOperationException("The bundled LiberationSans SDF font is missing.");

        var manager = roots.SelectMany(r => r.GetComponentsInChildren<GameManager>(true)).SingleOrDefault();
        if (!manager)
        {
            var go = new GameObject("GameManager");
            Undo.RegisterCreatedObjectUndo(go, "Create GameManager");
            manager = Undo.AddComponent<GameManager>(go);
        }
        var config = new SerializedObject(manager);
        Bind(config, "player", Find<PlayerDeath>());
        Bind(config, "spawner", Find<EnemySpawner>());
        Bind(config, "enemies", Find<EnemyPool>());
        Bind(config, "projectiles", Find<ProjectilePool>());
        config.ApplyModifiedProperties();

        var safe = Find<SafeAreaPanel>().transform;
        var hud = Child(safe, "Run HUD");
        Stretch(hud);
        var timer = Label(hud, "Timer", font, "00:00", 54, 1f, -142, 68);
        var kills = Label(hud, "Kills", font, "Kills: 0", 34, 1f, -205, 52);
        var panel = Child(safe, "Run Results");
        Stretch(panel);
        Undo.RecordObject(panel, "Order results panel");
        panel.SetAsLastSibling();
        var backdrop = Component<Image>(panel);
        backdrop.color = new Color32(18, 27, 32, 248);
        backdrop.raycastTarget = true;
        var title = Label(panel, "Title", font, "GAME OVER", 76, .5f, 172, 110);
        var summary = Label(panel, "Statistics", font, "Survival time  00:00\nEnemies defeated  0", 40, .5f, 10, 180);
        var buttonRect = Child(panel, "Play Again");
        Row(buttonRect, .5f, -176, 96, .24f);
        var face = Component<Image>(buttonRect);
        face.color = new Color32(43, 106, 87, 255);
        face.raycastTarget = true;
        var button = Component<Button>(buttonRect);
        button.targetGraphic = face;
        var caption = Label(buttonRect, "Label", font, "Play Again", 42, .5f, 0, 96);
        Stretch(caption.rectTransform);

        var view = Component<RunUI>(hud);
        var refs = new SerializedObject(view);
        Bind(refs, "manager", manager);
        Bind(refs, "timer", timer);
        Bind(refs, "kills", kills);
        Bind(refs, "results", panel.gameObject);
        Bind(refs, "title", title);
        Bind(refs, "summary", summary);
        Bind(refs, "playAgain", button);
        Bind(refs, "joystick", Find<OnScreenStick>().transform.parent.gameObject);
        refs.ApplyModifiedProperties();
        Undo.RecordObject(panel.gameObject, "Hide results until run ends");
        panel.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");
    }

    internal static void Bind(SerializedObject obj, string property, UnityEngine.Object value) =>
        obj.FindProperty(property).objectReferenceValue = value;

    internal static RectTransform Child(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (!child)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create run UI");
            Undo.SetTransformParent(go.transform, parent, "Parent run UI");
            go.transform.localScale = Vector3.one;
            go.transform.localRotation = Quaternion.identity;
            child = go.transform;
        }
        Undo.RecordObject(child, "Configure run UI");
        return (RectTransform)child;
    }

    internal static T Component<T>(RectTransform rect) where T : Component
    {
        if (!rect.TryGetComponent<T>(out var value)) value = Undo.AddComponent<T>(rect.gameObject);
        Undo.RecordObject(value, "Configure run UI");
        return value;
    }

    internal static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Row(RectTransform rect, float anchorY, float y, float height, float inset)
    {
        rect.anchorMin = new Vector2(inset, anchorY);
        rect.anchorMax = new Vector2(1 - inset, anchorY);
        rect.sizeDelta = new Vector2(0, height);
        rect.anchoredPosition = new Vector2(0, y);
    }

    internal static TMP_Text Label(Transform parent, string name, TMP_FontAsset font, string caption,
        float size, float anchorY, float y, float height)
    {
        var rect = Child(parent, name);
        Row(rect, anchorY, y, height, .04f);
        var text = Component<TextMeshProUGUI>(rect);
        text.font = font;
        text.text = caption;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }
}
