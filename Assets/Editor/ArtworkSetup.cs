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
    private const string CharacterMenu = "Tools/Survival Arena/Repair Character Artwork";
    private const float EnemyPixelsPerUnit = 24f;
    private const string Folder = "Assets/Art/Survival/";
    private const int FrameSize = 32;

    [MenuItem(CharacterMenu, true)]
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

        var player = Find<PlayerMovement>();
        ConfigureCharacters(player);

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
            host.transform.localScale = new Vector3(.47f, .58f, 1);
        });
        var sword = ImportSheet("EnchantedSword", 1)[0];
        var blades = new SerializedObject(Find<OrbitingBlades>()).FindProperty("blades");
        for (int i = 0; i < blades.arraySize; i++)
        {
            var blade = (SpriteRenderer)blades.GetArrayElementAtIndex(i).objectReferenceValue;
            ApplySprite(blade.gameObject, sword);
            Undo.RecordObject(blade.transform, "Fit sword to blade hit radius");
            blade.transform.localScale = Vector3.one * .54f;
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
        PaintForest(ground, ImportSheet("ForestFloor", 26));
        ApplyMobile();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");
    }

    [MenuItem("Tools/Survival Arena/Apply Mobile Proportions", true)]
    private static bool CanApplyMobile() => Available();

    [MenuItem("Tools/Survival Arena/Apply Mobile Proportions")]
    public static void ApplyMobile()
    {
        if (!Available()) throw new InvalidOperationException("Open GameScene in Edit Mode.");
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
        var collider = player.GetComponent<BoxCollider2D>();
        Undo.RecordObject(collider, "Fit mage body");
        collider.size = new Vector2(.56f, .70f);
        foreach (string name in new[] { "Grunt", "Runner", "Brute" })
            EditPrefab($"Assets/Enemies/{name}.prefab", host =>
            {
                host.GetComponent<CircleCollider2D>().radius = name == "Brute" ? .49f : name == "Runner" ? .34f : .36f;
            });
        EditPrefab("Assets/Weapons/MagicBoltProjectile.prefab", host =>
        {
            var config = new SerializedObject(host.GetComponent<Projectile>());
            config.FindProperty("hitRadius").floatValue = .055f;
            config.ApplyModifiedProperties();
        });
        EditPrefab("Assets/Pickups/ExperienceGem.prefab", host => host.transform.localScale = new Vector3(.47f, .58f, 1));
        var blades = new SerializedObject(player.GetComponent<OrbitingBlades>()).FindProperty("blades");
        for (int i = 0; i < blades.arraySize; i++)
        {
            var blade = ((SpriteRenderer)blades.GetArrayElementAtIndex(i).objectReferenceValue).transform;
            Undo.RecordObject(blade, "Fit orbiting blade");
            blade.localScale = Vector3.one * .54f;
        }
        var pulse = new SerializedObject(player.GetComponent<ArcanePulse>());
        var ring = (LineRenderer)pulse.FindProperty("ring").objectReferenceValue;
        Undo.RecordObject(ring, "Fit pulse line");
        ring.startWidth = ring.endWidth = .037f;
        var seal = (SpriteRenderer)pulse.FindProperty("seal").objectReferenceValue;
        Undo.RecordObject(seal, "Soften pulse boundary");
        seal.color = new Color(1, 1, 1, .56f);
        var follow = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<CameraFollow>());
        follow.FindProperty("preferredOrthographicSize").floatValue = 9;
        follow.ApplyModifiedProperties();
        MobileJoystickSetup.SetUp();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }

    [MenuItem(CharacterMenu)]
    public static void RepairCharacters()
    {
        if (!Available()) throw new InvalidOperationException("Open GameScene in Edit Mode.");
        var scene = SceneManager.GetActiveScene();
        var player = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerMovement>(true)).Single();
        ConfigureCharacters(player);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GameScene.");
    }

    private static void ConfigureCharacters(PlayerMovement player)
    {
        void Character(string name, GameObject host, float pixelsPerUnit)
        {
            // The renderer animates full frames. Changing PPU scales the opaque silhouette
            // and its padding together, without scaling the rigidbody or its collider.
            var frames = ImportSheet(name, 8, pixelsPerUnit);
            var controller = Controller(name, frames);
            ApplySprite(host, frames[0]);
            if (host == player.gameObject)
            {
                var renderer = host.GetComponent<SpriteRenderer>();
                renderer.enabled = true;
                renderer.drawMode = SpriteDrawMode.Simple;
                renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
            }
            var animator = Ensure<Animator>(host);
            animator.enabled = true;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.keepAnimatorStateOnDisable = false;
            Ensure<CharacterAnimation>(host).enabled = true;
        }

        Character("Mage", player.gameObject, FrameSize);
        foreach (string name in new[] { "Grunt", "Runner", "Brute" })
            EditPrefab($"Assets/Enemies/{name}.prefab", host => Character(name, host, EnemyPixelsPerUnit));
    }

    internal static void ConfigureLandscapeAndSize(ArenaBounds arena)
    {
        // A PPU-only reimport preserves the animator's existing sprite IDs and physics roots.
        foreach (var name in new[] { "Mage", "Grunt", "Runner", "Brute" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + name + ".png");
            float ppu = name == "Mage" ? FrameSize : EnemyPixelsPerUnit;
            if (Mathf.Approximately(importer.spritePixelsPerUnit, ppu)) continue;
            importer.spritePixelsPerUnit = ppu;
            importer.SaveAndReimport();
        }
        var map = arena.transform.Find("Grid/Ground").GetComponent<Tilemap>();
        PaintForest(map, ImportSheet("ForestFloor", 26));
        AssetDatabase.SaveAssets();
    }

    private static Sprite[] ImportSheet(string name, int count, float pixelsPerUnit = FrameSize)
    {
        string path = Folder + name + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) throw new InvalidOperationException($"Missing {path}. Run Tools/generate_pixel_art.py.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = count == 1 ? SpriteImportMode.Single : SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = pixelsPerUnit;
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
            bool create = !clip;
            if (!create && name != "Mage") return clip;
            if (create) clip = new AnimationClip { name = name + state, frameRate = fps };
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = Enumerable.Range(0, 5).Select(i => new ObjectReferenceKeyframe
                { time = (float)i / fps, value = frames[offset + i % 4] }).ToArray();
            var current = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            if (!create && current != null && current.Length == keys.Length &&
                current.Zip(keys, (a, b) => a.time == b.time && a.value == b.value).All(match => match) &&
                clip.frameRate == fps && clip.isLooping) return clip;
            if (!create) Undo.RecordObject(clip, "Repair mage animation frames");
            clip.frameRate = fps;
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var loop = AnimationUtility.GetAnimationClipSettings(clip);
            loop.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, loop);
            if (create) AssetDatabase.CreateAsset(clip, path);
            else EditorUtility.SetDirty(clip);
            return clip;
        }

        var idle = Clip("Idle", 0, 4);
        var walk = Clip("Walk", 4, 8);
        string controllerPath = Folder + name + ".controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller)
        {
            if (name == "Mage")
            {
                foreach (var child in controller.layers[0].stateMachine.states)
                {
                    var expected = child.state.name == "Idle" ? idle : child.state.name == "Walk" ? walk : null;
                    if (expected && child.state.motion != expected)
                    {
                        Undo.RecordObject(child.state, "Repair mage state motion");
                        child.state.motion = expected;
                        EditorUtility.SetDirty(child.state);
                    }
                }
            }
            return controller;
        }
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
            else
            {
                // Two winding ancient roads link four fallen shrines. The surrounding groves
                // form patches several cells wide, with open grass between landmarks.
                float road = Mathf.Min(Mathf.Abs(y - 39 - 5 * Mathf.Sin(x * .12f)),
                    Mathf.Abs(x - 39 - 6 * Mathf.Sin(y * .1f)));
                float grove = Mathf.PerlinNoise((x + 17) * .11f, (y + 7) * .11f);
                int dx = (x + 12) % 26 - 13, dy = (y + 10) % 27 - 13;
                if (Mathf.Abs(dx) == 2 && Mathf.Abs(dy) == 2) index = 21;
                else if (dx == 0 && dy == 0) index = 22;
                else if (Mathf.Abs(dx) <= 2 && Mathf.Abs(dy) <= 2) index = random.Next(5) == 0 ? 20 : 16;
                else if (road < 1.05f) index = random.Next(6) == 0 ? 24 : 16;
                else if (road < 1.8f || grove < .31f) index = random.Next(24,26);
                else if (grove > .62f && random.Next(3) == 0) index = random.Next(17,20);
                else if (grove > .54f && random.Next(9) == 0) index = random.Next(2) == 0 ? 5 : 23;
                else index = random.Next(3);
            }
            cells[y * side + x] = tiles[index];
        }
        if (map.GetTilesBlock(area).SequenceEqual(cells)) return;
        Undo.RegisterCompleteObjectUndo(map, "Paint forest ruins");
        map.SetTilesBlock(area, cells);
    }
}
