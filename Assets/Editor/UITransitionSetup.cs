using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static RunSetup;

public static class UITransitionSetup
{
    private const string Menu = "Tools/Survival Arena/Set Up UI Transitions";
    private const string UndoName = "Set Up UI Transitions";

    [MenuItem(Menu, true)]
    private static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        PrefabStageUtility.GetCurrentPrefabStage() == null &&
        SceneManager.GetActiveScene().path == "Assets/Scenes/GameScene.unity";

    [MenuItem(Menu)]
    public static void SetUp()
    {
        if (!Available()) throw new InvalidOperationException("Open GameScene in Edit Mode.");
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var menu = roots.SelectMany(r => r.GetComponentsInChildren<RectTransform>(true))
            .Single(r => r.name == "MainMenuPanel");
        var canvas = menu.GetComponentInParent<Canvas>().rootCanvas;
        var background = Child(menu, "Full Screen Background");
        background.SetAsFirstSibling();
        background.anchorMin = background.anchorMax = background.pivot = Vector2.one * .5f;
        background.localScale = Vector3.one;
        background.localRotation = Quaternion.identity;
        background.localPosition = Vector3.zero;
        var source = menu.GetComponent<Image>();
        var image = Component<Image>(background);
        image.color = source.color;
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.raycastTarget = true;
        Undo.RecordObject(source, UndoName);
        source.enabled = false;
        var fit = new SerializedObject(Component<CanvasBackdrop>(background));
        Bind(fit, "canvasRect", (RectTransform)canvas.transform);
        fit.ApplyModifiedProperties();
        Canvas.ForceUpdateCanvases();
        ((CanvasBackdrop)fit.targetObject).FitToCanvas();

        ConfigureLevelUp(roots.SelectMany(r => r.GetComponentsInChildren<LevelUpUI>(true)).Single());
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");
        Undo.CollapseUndoOperations(undo);
    }

    internal static RectTransform ConfigureLevelUp(LevelUpUI view)
    {
        var settings = new SerializedObject(view);
        var panel = ((GameObject)settings.FindProperty("panel").objectReferenceValue).transform;
        var content = LevelContent(panel);
        Bind(settings, "entrance", Component<PanelEntrance>(content));
        settings.ApplyModifiedProperties();
        return content;
    }

    internal static RectTransform LevelContent(Transform panel)
    {
        var content = Child(panel, "Content");
        Stretch(content);
        // Move existing objects so button listeners and presentation references retain their identity.
        foreach (var child in panel.Cast<Transform>().Where(t => t != content).ToArray())
        {
            var position = ((RectTransform)child).anchoredPosition;
            Undo.SetTransformParent(child, content, UndoName);
            ((RectTransform)child).anchoredPosition = position;
        }
        return content;
    }
}
