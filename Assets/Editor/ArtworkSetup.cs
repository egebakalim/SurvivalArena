using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class ArtworkSetup
{
    private const string Menu = "Tools/Survival Arena/Set Up Pixel Artwork";
    private const string Folder = "Assets/Art/Survival/";
    private const int FrameSize = 32;

    [MenuItem(Menu, true)]
    private static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        PrefabStageUtility.GetCurrentPrefabStage() == null && SceneManager.GetActiveScene().path == "Assets/Scenes/GameScene.unity";

    [MenuItem(Menu)]
    public static void SetUp()
    {
        if (!Available()) throw new InvalidOperationException("Open GameScene in Edit Mode.");
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        T Find<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();

        void Character(string name, GameObject host)
        {
            var frames = ImportSheet(name, 8);
            var controller = Controller(name, frames);
            ApplySprite(host, frames[0]);
            var animator = Ensure<Animator>(host);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.keepAnimatorStateOnDisable = false;
            Ensure<CharacterAnimation>(host);
        }

        var player = Find<PlayerMovement>();
        Character("Mage", player.gameObject);
        foreach (string name in new[] { "Grunt", "Runner", "Brute" })
            EditPrefab($"Assets/Enemies/{name}.prefab", host => Character(name, host));

        var bolt = ImportSheet("MagicBolt", 1)[0];
        var gem = ImportSheet("ExperienceCrystal", 1)[0];
        EditPrefab("Assets/Weapons/MagicBoltProjectile.prefab", host =>
        {
            var source = host.GetComponent<SpriteRenderer>();
            var child = host.transform.Find("Bolt Art");
            if (!child)
            {
                child = new GameObject("Bolt Art").transform;
                child.SetParent(host.transform, false);
            }
            var renderer = Ensure<SpriteRenderer>(child.gameObject);
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = source.sortingOrder;
            renderer.sprite = bolt;
            source.enabled = false;
            var projectile = new SerializedObject(host.GetComponent<Projectile>());
            RunSetup.Bind(projectile, "visual", child);
            projectile.ApplyModifiedProperties();
        });
        EditPrefab("Assets/Pickups/ExperienceGem.prefab", host =>
        {
            ApplySprite(host, gem);
            // This pickup has no collider. Match the previous crystal's visible footprint.
            host.transform.localScale = new Vector3(.70f, .90f, 1);
        });
        var sword = ImportSheet("EnchantedSword", 1)[0];
        var blades = new SerializedObject(Find<OrbitingBlades>()).FindProperty("blades");
        for (int i = 0; i < blades.arraySize; i++)
        {
            var blade = (SpriteRenderer)blades.GetArrayElementAtIndex(i).objectReferenceValue;
            ApplySprite(blade.gameObject, sword);
            Undo.RecordObject(blade.transform, "Fit sword to blade hit radius");
            blade.transform.localScale = Vector3.one * .68f;
        }
        var pulse = new SerializedObject(Find<ArcanePulse>());
        var ring = (LineRenderer)pulse.FindProperty("ring").objectReferenceValue;
        Undo.RecordObject(ring, "Color pulse");
        ring.startColor = ring.endColor = new Color32(255, 213, 101, 230);
        var runes = ring.transform.Find("Arcane Seal");
        if (!runes)
        {
            runes = new GameObject("Arcane Seal").transform;
            Undo.RegisterCreatedObjectUndo(runes.gameObject, "Create arcane seal");
            runes.SetParent(ring.transform, false);
        }
        var seal = Ensure<SpriteRenderer>(runes.gameObject);
        seal.sprite = ImportSheet("ArcaneSeal", 1)[0];
        seal.sharedMaterial = player.GetComponent<SpriteRenderer>().sharedMaterial;
        seal.sortingLayerID = ring.sortingLayerID;
        seal.sortingOrder = ring.sortingOrder;
        seal.enabled = false;
        runes.localScale = Vector3.one * (2f / seal.sprite.bounds.size.x);
        RunSetup.Bind(pulse, "seal", seal);
        pulse.ApplyModifiedProperties();
        var ground = Find<ArenaBounds>().transform.Find("Grid/Ground").GetComponent<Tilemap>();
        PaintForest(ground, ImportSheet("ForestFloor", 16));
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");
    }

    private static Sprite[] ImportSheet(string name, int count)
    {
        string path = Folder + name + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) throw new InvalidOperationException($"Missing {path}. Run Tools/generate_pixel_art.py.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = count == 1 ? SpriteImportMode.Single : SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = FrameSize;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);
        if (count > 1)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var data = factory.GetSpriteEditorDataProviderFromObject(importer);
            data.InitSpriteEditorDataProvider();
            var old = data.GetSpriteRects().ToDictionary(s => s.name);
            var slices = new SpriteRect[count];
            for (int i = 0; i < count; i++)
            {
                string key = $"{name}_{i:00}";
                slices[i] = new SpriteRect { name = key, spriteID = old.TryGetValue(key, out var previous) ? previous.spriteID : GUID.Generate(),
                    rect = new Rect(i * FrameSize, 0, FrameSize, FrameSize), pivot = Vector2.one * .5f, alignment = SpriteAlignment.Center };
            }
            data.SetSpriteRects(slices);
            data.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                slices.Select(s => new SpriteNameFileIdPair(s.name, s.spriteID)).ToArray());
            data.Apply();
        }
        importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
        if (sprites.Length != count) throw new InvalidOperationException($"Expected {count} sprites in {path}.");
        return sprites;
    }

    private static AnimatorController Controller(string name, Sprite[] frames)
    {
        AnimationClip Clip(string state, int offset, int fps)
        {
            string path = Folder + name + state + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip) return clip;
            clip = new AnimationClip { name = name + state, frameRate = fps };
            var keys = Enumerable.Range(0, 5).Select(i => new ObjectReferenceKeyframe
                { time = (float)i / fps, value = frames[offset + i % 4] }).ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var loop = AnimationUtility.GetAnimationClipSettings(clip);
            loop.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, loop);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        var idle = Clip("Idle", 0, 4);
        var walk = Clip("Walk", 4, 8);
        string controllerPath = Folder + name + ".controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller) return controller;
        controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("Walking", AnimatorControllerParameterType.Bool);
        var machine = controller.layers[0].stateMachine;
        var resting = machine.AddState("Idle", new Vector3(240, 50));
        var moving = machine.AddState("Walk", new Vector3(480, 50));
        resting.motion = idle;
        moving.motion = walk;
        machine.defaultState = resting;
        Transition(resting, moving, AnimatorConditionMode.If);
        Transition(moving, resting, AnimatorConditionMode.IfNot);
        return controller;
    }

    private static void Transition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode)
    {
        var change = from.AddTransition(to);
        change.hasExitTime = false;
        change.duration = 0f;
        change.AddCondition(mode, 0f, "Walking");
    }

    private static void ApplySprite(GameObject host, Sprite sprite)
    {
        var renderer = host.GetComponent<SpriteRenderer>();
        Undo.RecordObject(renderer, "Assign pixel art");
        renderer.sprite = sprite;
        renderer.color = Color.white;
    }

    private static T Ensure<T>(GameObject host) where T : Component
    {
        if (!host.TryGetComponent<T>(out var value)) value = Undo.AddComponent<T>(host);
        Undo.RecordObject(value, "Configure character animation");
        return value;
    }

    private static void EditPrefab(string path, Action<GameObject> edit)
    {
        using var scope = new PrefabUtility.EditPrefabContentsScope(path);
        edit(scope.prefabContentsRoot);
    }

    private static void PaintForest(Tilemap map, Sprite[] sprites)
    {
        var tiles = new Tile[sprites.Length];
        for (int i = 0; i < tiles.Length; i++)
        {
            string path = Folder + $"Forest{i:00}.asset";
            tiles[i] = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tiles[i]) continue;
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprites[i];
            tile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path);
            tiles[i] = tile;
        }

        int side = ArenaBounds.SideLength;
        var area = new BoundsInt(-side / 2, -side / 2, 0, side, side, 1);
        var cells = new TileBase[side * side];
        var random = new System.Random(1904);
        for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
        {
            bool n = y == side - 1, e = x == side - 1, s = y == 0, w = x == 0;
            int index;
            if (n && w) index = 12;
            else if (n && e) index = 13;
            else if (s && e) index = 14;
            else if (s && w) index = 15;
            else if (n) index = 8;
            else if (e) index = 9;
            else if (s) index = 10;
            else if (w) index = 11;
            else if (random.Next(14) == 0) index = random.Next(5, 8);
            else if (Mathf.PerlinNoise((x + 7) * .12f, (y + 3) * .12f) > .56f) index = random.Next(3, 5);
            else index = random.Next(3);
            cells[y * side + x] = tiles[index];
        }
        if (map.GetTilesBlock(area).SequenceEqual(cells)) return;
        Undo.RegisterCompleteObjectUndo(map, "Paint forest ruins");
        map.SetTilesBlock(area, cells);
    }
}
