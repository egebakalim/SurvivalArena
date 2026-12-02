using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MobileJoystickSetup
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string Command = "Tools/Survival Arena/Set Up Mobile Joystick";
    private const string UndoLabel = "Set Up Mobile Joystick";

    [MenuItem(Command, true)]
    private static bool CanSetUp() =>
        !EditorApplication.isPlayingOrWillChangePlaymode &&
        PrefabStageUtility.GetCurrentPrefabStage() == null &&
        SceneManager.GetActiveScene().path == ScenePath;

    [MenuItem(Command)]
    public static void SetUp()
    {
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var canvases = roots.SelectMany(root => root.GetComponentsInChildren<Canvas>(true))
            .Where(canvas => canvas.isRootCanvas).ToArray();
        var systems = roots.SelectMany(root => root.GetComponentsInChildren<EventSystem>(true)).ToArray();

        if (canvases.Length > 1 || (canvases.Length == 1 &&
            (canvases[0].renderMode != RenderMode.ScreenSpaceOverlay || !canvases[0].isActiveAndEnabled)) ||
            systems.Length > 1 || (systems.Length == 1 && !systems[0].isActiveAndEnabled))
        {
            Debug.LogError("Joystick setup needs one active overlay canvas and one active EventSystem, or none of either. Check the scene hierarchy.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoLabel);
        try
        {
            var canvas = canvases.FirstOrDefault();
            if (canvas == null)
            {
                canvas = ComponentFor<Canvas>(NewUI("Canvas", null));
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            var scaler = ComponentFor<CanvasScaler>(canvas.gameObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            ComponentFor<GraphicRaycaster>(canvas.gameObject).enabled = true;

            var safe = Child(canvas.transform, "Safe Area");
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            ComponentFor<SafeAreaPanel>(safe.gameObject);

            var region = Child(safe, "Movement Touch Region");
            region.SetAsFirstSibling();
            region.anchorMin = Vector2.zero;
            region.anchorMax = new Vector2(1, .38f);
            region.offsetMin = region.offsetMax = Vector2.zero;
            var surface = ComponentFor<Image>(region.gameObject);
            surface.color = Color.clear;
            surface.canvasRenderer.cullTransparentMesh = false;
            surface.raycastTarget = true;

            var legacy = safe.Find("Joystick Background");
            if (legacy) Undo.SetTransformParent(legacy, region, UndoLabel);
            var background = Child(region, "Joystick Background");
            Place(background, Vector2.one * .5f, Vector2.zero, 230);
            var handle = Child(background, "Joystick Handle");
            Place(handle, Vector2.one * .5f, Vector2.zero, 90);
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var plate = ComponentFor<Image>(background.gameObject);
            plate.sprite = knob;
            plate.color = new Color32(74,65,70,165);
            plate.raycastTarget = false;
            var thumb = ComponentFor<Image>(handle.gameObject);
            thumb.sprite = knob;
            thumb.color = new Color32(225,195,139,235);
            thumb.raycastTarget = false;
            if (handle.TryGetComponent<OnScreenStick>(out var fixedStick)) Undo.DestroyObjectImmediate(fixedStick);
            var stick = new SerializedObject(ComponentFor<FloatingJoystick>(region.gameObject));
            RunSetup.Bind(stick, "plate", background);
            RunSetup.Bind(stick, "thumb", handle);
            stick.ApplyModifiedProperties();
            background.gameObject.SetActive(false);
            var runUI = safe.GetComponentInChildren<RunUI>(true);
            if (runUI)
            {
                var settings = new SerializedObject(runUI);
                RunSetup.Bind(settings, "joystick", region.gameObject);
                settings.ApplyModifiedProperties();
            }

            var system = systems.FirstOrDefault();
            if (system == null)
            {
                var go = new GameObject("EventSystem");
                Undo.RegisterCreatedObjectUndo(go, UndoLabel);
                system = ComponentFor<EventSystem>(go);
            }
            foreach (var module in system.GetComponents<BaseInputModule>())
            {
                if (module is InputSystemUIInputModule || !module.enabled)
                    continue;
                Undo.RecordObject(module, UndoLabel);
                module.enabled = false;
            }
            ComponentFor<InputSystemUIInputModule>(system.gameObject).enabled = true;
            EditorSceneManager.MarkSceneDirty(scene);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
        Undo.CollapseUndoOperations(group);
    }

    private static T ComponentFor<T>(GameObject target) where T : Component
    {
        if (!target.TryGetComponent<T>(out var component))
            component = Undo.AddComponent<T>(target);
        Undo.RecordObject(component, UndoLabel);
        return component;
    }

    private static GameObject NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, UndoLabel);
        if (parent != null)
            Undo.SetTransformParent(go.transform, parent, UndoLabel);
        go.transform.localScale = Vector3.one;
        go.transform.localRotation = Quaternion.identity;
        return go;
    }

    private static RectTransform Child(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child == null)
            child = NewUI(name, parent).transform;
        if (child is not RectTransform rect)
            throw new System.InvalidOperationException($"{name} must have a RectTransform.");
        Undo.RecordObject(rect, UndoLabel);
        return rect;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, float size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = Vector2.one * 0.5f;
        rect.sizeDelta = Vector2.one * size;
        rect.anchoredPosition3D = position;
    }
}
