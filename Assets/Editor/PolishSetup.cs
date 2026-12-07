using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static RunSetup;

public static class PolishSetup
{
    private const string Menu = "Tools/Survival Arena/Set Up Gameplay Polish";
    private const string Folder = "Assets/Presentation/";
    private static readonly Color Gold = new Color32(238, 208, 148, 255);
    private static readonly Color Ivory = new Color32(241, 235, 220, 255);
    private static readonly Color Slate = new Color32(26, 27, 36, 248);

    [MenuItem(Menu, true)]
    private static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        PrefabStageUtility.GetCurrentPrefabStage() == null && SceneManager.GetActiveScene().path == "Assets/Scenes/GameScene.unity";

    [MenuItem(Menu)]
    public static void SetUp()
    {
        if (!Available()) throw new InvalidOperationException("Open GameScene in Edit Mode.");
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        T Find<T>() where T : Component => roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        var frame = Border("BronzeFrame", 6);
        var red = Border("HitEdge", 26);
        var safe = (RectTransform)Find<SafeAreaPanel>().transform;
        var hud = (RectTransform)Find<RunUI>().transform;
        var levelPanel = safe.Find("LevelUpPanel");
        var level = UITransitionSetup.ConfigureLevelUp(Find<LevelUpUI>());
        var results = safe.Find("Run Results");
        var existing = roots.SingleOrDefault(r => r.name == "Run Presentation");
        if (!existing)
        {
            existing = new GameObject("Run Presentation");
            Undo.RegisterCreatedObjectUndo(existing, "Create run presentation");
        }
        var sound = Ensure<ArenaAudio>(existing);
        var effects = Ensure<CombatEffects>(existing);
        var feedback = Ensure<RunFeedback>(existing);
        var run = Find<GameManager>();
        var player = Find<PlayerMovement>();
        Ensure<HitFlash>(player.gameObject);
        using (var scope = new PrefabUtility.EditPrefabContentsScope("Assets/Enemies/Grunt.prefab"))
            Ensure<HitFlash>(scope.prefabContentsRoot); // Runner and Brute inherit it.
        var shake = Ensure<HitShake>(Find<CameraFollow>().gameObject);
        BindAll(shake, ("arena", Find<ArenaBounds>()));
        BindAll(effects, ("font",font), ("particleMaterial",AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat")));

        var edge = Child(safe, "Damage Edge");
        Stretch(edge);
        edge.SetAsFirstSibling();
        Face(edge, red, Color.white, false);
        var overlay = Ensure<CanvasGroup>(edge.gameObject);
        overlay.alpha = 0;
        overlay.blocksRaycasts = overlay.interactable = false;
        var panel = Child(safe, "Pause Panel");
        Stretch(panel);
        panel.SetAsLastSibling();
        Face(panel, frame, Color.white, true);
        var options = Child(panel, "Options");
        var confirmation = Child(panel, "Confirmation");
        Stretch(options);
        Stretch(confirmation);
        Label(options, "Heading", font, "Paused", 76, .77f, 0, 100).color = Gold;
        Label(confirmation, "Question", font, "Restart this run?", 64, .63f, 0, 100).color = Gold;
        Label(confirmation, "Detail", font, "Current run progress will be lost.", 32, .56f, 0, 72).color = Ivory;

        Button MenuButton(Transform parent, string name, float left, float bottom, float right, float top)
        {
            var rect = Child(parent, name);
            Region(rect, left, bottom, right, top);
            var face = Face(rect, frame, Color.white, true);
            var button = Ensure<Button>(rect.gameObject);
            button.targetGraphic = face;
            var caption = Label(rect, "Caption", font, name, 38, .5f, 0, 64);
            Stretch(caption.rectTransform);
            Style(caption, 38, Ivory);
            BindAll(Ensure<ButtonSound>(rect.gameObject), ("source", sound));
            return button;
        }
        var pause = MenuButton(hud, "Pause", .81f, .9f, .98f, 1);
        TopRow((RectTransform)pause.transform, .81f, .98f, -52, 76);
        var resume = MenuButton(options, "Resume", .22f, .32f, .78f, .39f);
        var restart = MenuButton(options, "Restart Run", .22f, .22f, .78f, .29f);
        var confirm = MenuButton(confirmation, "Restart", .2f, .44f, .8f, .51f);
        var cancel = MenuButton(confirmation, "Cancel", .2f, .34f, .8f, .41f);
        var menu = Ensure<PauseMenu>(hud.gameObject);
        BindAll(menu, ("run",run), ("panel",panel.gameObject), ("options",options.gameObject),
            ("confirmation",confirmation.gameObject), ("pause",pause), ("resume",resume),
            ("restart",restart), ("confirm",confirm), ("cancel",cancel));
        panel.gameObject.SetActive(false);
        confirmation.gameObject.SetActive(false);
        var music = AudioControl(safe, options, "Music", .56f, frame, font);
        var sfx = AudioControl(safe, options, "Sound", .42f, frame, font);
        var audioConfig = new SerializedObject(sound);
        Bind(audioConfig, "musicToggle", music.toggle);
        Bind(audioConfig, "musicVolume", music.slider);
        Bind(audioConfig, "musicLabel", music.label);
        Bind(audioConfig, "soundToggle", sfx.toggle);
        Bind(audioConfig, "soundVolume", sfx.slider);
        Bind(audioConfig, "soundLabel", sfx.label);
        Bind(audioConfig, "ambience", Clip("NightWatch"));
        var clips = audioConfig.FindProperty("cues");
        var names = Enum.GetNames(typeof(ArenaSound));
        clips.arraySize = names.Length;
        for (int i = 0; i < names.Length; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = Clip(names[i]);
        audioConfig.ApplyModifiedProperties();

        BindAll(feedback, ("run",run), ("player",player.GetComponent<Health>()), ("bolts",Find<ProjectilePool>()),
            ("blades",Find<OrbitingBlades>()), ("pulse",Find<ArcanePulse>()), ("gems",Find<ExperienceGemPool>()),
            ("audioController",sound), ("effects",effects), ("shake",shake), ("edge",overlay),
            ("levelHeading",level.Find("Heading").GetComponent<TMP_Text>()));

        RowText(hud.Find("Wave"), .02f,.27f, -54, 52, 35, Gold);
        RowText(hud.Find("Timer"), .27f,.56f, -54, 62, 48, Ivory);
        RowText(hud.Find("Kills"), .56f,.80f, -54, 52, 35, Gold);
        Bar(safe.Find("Player Health"), .04f,.49f, "Fill",new Color32(147,51,72,255));
        var hpText = safe.Find("Player Health/Health Label").GetComponent<Text>();
        Undo.RecordObject(hpText, "Style health text");
        hpText.color = Ivory;
        Bar(hud.Find("Experience Bar"), .51f,.96f, "Experience Fill",new Color32(44,109,135,255));
        Style(hud.Find("Experience Bar/Experience Label").GetComponent<TMP_Text>(), 29, Ivory);
        RowText(hud.Find("Weapons"), .04f,.96f,-172,44,28, Gold);
        Face((RectTransform)levelPanel, frame, new Color32(202,201,222,249), true);
        Face((RectTransform)results, frame, new Color32(202,201,222,249), true);
        Style(level.Find("Heading").GetComponent<TMP_Text>(), 70, Gold);
        Style(level.Find("Level").GetComponent<TMP_Text>(), 40, Ivory);
        Style(results.Find("Title").GetComponent<TMP_Text>(), 76, Gold);
        Style(results.Find("Statistics").GetComponent<TMP_Text>(), 40, Ivory);
        foreach (var button in level.GetComponentsInChildren<Button>(true).Concat(results.GetComponentsInChildren<Button>(true)))
        {
            var face = Face((RectTransform)button.transform, frame, Color.white, true);
            Undo.RecordObject(button, "Style button");
            button.targetGraphic = face;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f,.93f,.76f);
            colors.pressedColor = new Color(.7f,.61f,.53f);
            button.colors = colors;
            var caption = button.GetComponentInChildren<TMP_Text>();
            if (!caption) caption = button.GetComponentInChildren<TMP_Text>(true);
            Style(caption, 39, Ivory);
            BindAll(Ensure<ButtonSound>(button.gameObject), ("source",sound));
        }
        MobileJoystickSetup.SetUp();
        Tint(safe.Find("Movement Touch Region/Joystick Background"),new Color32(74,65,70,165));
        Tint(safe.Find("Movement Touch Region/Joystick Background/Joystick Handle"),new Color32(225,195,139,235));
        // A previous scene revision may have the gameplay ring but no artwork child.
        var pulse = new SerializedObject(Find<ArcanePulse>());
        var ring = (LineRenderer)pulse.FindProperty("ring").objectReferenceValue;
        Undo.RecordObject(ring,"Style pulse");
        ring.startColor = ring.endColor = Gold;
        if (!pulse.FindProperty("seal").objectReferenceValue)
        {
            var child = ring.transform.Find("Arcane Seal");
            if (!child)
            {
                child = new GameObject("Arcane Seal").transform;
                Undo.RegisterCreatedObjectUndo(child.gameObject,"Create pulse boundary");
                child.SetParent(ring.transform,false);
            }
            var seal = Ensure<SpriteRenderer>(child.gameObject);
            seal.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Survival/ArcaneSeal.png");
            seal.sharedMaterial = player.GetComponent<SpriteRenderer>().sharedMaterial;
            seal.sortingLayerID = ring.sortingLayerID;
            seal.sortingOrder = ring.sortingOrder;
            seal.enabled = false;
            child.localScale = Vector3.one / seal.sprite.bounds.extents.x;
            Bind(pulse, "seal", seal);
            pulse.ApplyModifiedProperties();
        }

        ArtworkSetup.ConfigureLandscapeAndSize(Find<ArenaBounds>());
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");
    }

    private static (Toggle toggle, Slider slider, TMP_Text label) AudioControl(RectTransform safe, RectTransform options,
        string title, float bottom, Sprite frame, TMP_FontAsset font)
    {
        var previous = safe.Find(title + " Control");
        if (previous) Undo.SetTransformParent(previous, options, "Move audio controls into pause menu");
        var root = Child(options, title + " Control");
        Region(root, .18f, bottom, .82f, bottom + .11f);
        var top = Child(root, "Mute");
        Region(top, 0,.49f,1,1);
        var face = Face(top, frame, Color.white,true);
        var toggle = Ensure<Toggle>(top.gameObject);
        toggle.targetGraphic = face;
        toggle.toggleTransition = Toggle.ToggleTransition.None;
        var label = Label(top,"Label",font,title+" on",30,.5f,0,50);
        Stretch(label.rectTransform);
        Style(label,30,Ivory);

        var rail = Child(root,"Volume");
        Region(rail,0,0,1,.48f);
        Face(rail,null,new Color(0,0,0,.03f),true);
        var track = Child(rail,"Track");
        Region(track,.07f,.42f,.93f,.58f);
        Face(track,null,Slate,false);
        var area = Child(rail,"Handle Area");
        Region(area,.07f,0,.93f,1);
        var knob = Child(area,"Handle");
        knob.anchorMin = knob.anchorMax = new Vector2(1,.5f);
        knob.sizeDelta = new Vector2(22,42);
        knob.anchoredPosition = Vector2.zero;
        var thumb = Face(knob,null,Gold,false);
        var slider = Ensure<Slider>(rail.gameObject);
        slider.handleRect = knob;
        slider.targetGraphic = thumb;
        slider.value = title == "Music" ? .65f : .8f;
        return (toggle, slider, label);
    }

    private static void Region(RectTransform rect,float left,float bottom,float right,float top)
    {
        rect.anchorMin = new Vector2(left,bottom);
        rect.anchorMax = new Vector2(right,top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void TopRow(RectTransform rect,float left,float right,float y,float height)
    {
        rect.anchorMin = new Vector2(left,1);
        rect.anchorMax = new Vector2(right,1);
        rect.offsetMin = new Vector2(0,y-height/2);
        rect.offsetMax = new Vector2(0,y+height/2);
    }

    private static void Bar(Transform target,float left,float right,string fill,Color color)
    {
        Undo.RecordObject(target,"Fit status bar");
        TopRow((RectTransform)target,left,right,-119,48);
        Tint(target, Slate);
        Tint(target.Find(fill),color);
    }

    private static void RowText(Transform target,float left,float right,float y,float height,float size,Color color)
    {
        Undo.RecordObject(target,"Fit HUD text");
        TopRow((RectTransform)target,left,right,y,height);
        Style(target.GetComponent<TMP_Text>(),size,color);
    }

    private static void Style(TMP_Text text,float size,Color color)
    {
        Undo.RecordObject(text,"Style type");
        text.color = color;
        text.enableAutoSizing = true;
        text.fontSizeMax = text.fontSize = size;
        text.fontSizeMin = Mathf.Min(22,size);
    }

    private static void Tint(Transform target,Color color)
    {
        var image = target.GetComponent<Image>();
        Undo.RecordObject(image,"Style HUD");
        image.color = color;
    }

    private static Image Face(RectTransform target,Sprite sprite,Color color,bool raycast)
    {
        var image = Ensure<Image>(target.gameObject);
        image.sprite = sprite;
        image.type = sprite ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private static T Ensure<T>(GameObject obj) where T : Component
    {
        if (!obj.TryGetComponent<T>(out var value)) value = Undo.AddComponent<T>(obj);
        Undo.RecordObject(value,"Configure gameplay polish");
        return value;
    }

    private static void BindAll(Component target,params (string field,UnityEngine.Object value)[] entries)
    {
        var config = new SerializedObject(target);
        foreach (var entry in entries) Bind(config,entry.field,entry.value);
        config.ApplyModifiedProperties();
    }

    private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+name+".wav")
        ?? throw new InvalidOperationException("Missing audio "+name);

    private static Sprite Border(string name,int border)
    {
        string path = Folder+name+".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = Vector4.one * border;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = name == "HitEdge" ? FilterMode.Bilinear : FilterMode.Point;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
