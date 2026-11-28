using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class ArenaSetup
{
    private const string Command = "Tools/Survival Arena/Set Up Arena and Camera";
    private const string Label = "Set Up Arena and Camera";
    private const string TilesFolder = "Assets/ArenaTiles";
    private const string SquarePath =
        "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png";

    [MenuItem(Command, true)]
    private static bool CanSetUp() =>
        !EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage() == null &&
        SceneManager.GetActiveScene().path == "Assets/Scenes/GameScene.unity";

    [MenuItem(Command)]
    private static void SetUp()
    {
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var player = roots.SelectMany(root => root.GetComponentsInChildren<PlayerMovement>()).Single();
        var camera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>())
            .Single(candidate => candidate.CompareTag("MainCamera"));
        var sprite = player.GetComponent<SpriteRenderer>();
        if (!sprite)
            throw new InvalidOperationException("The Player needs a SpriteRenderer for arena setup.");

        var tiles = LoadGroundTiles();
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Label);
        try
        {
            var arenaObject = roots.SingleOrDefault(root => root.name == "Arena");
            if (!arenaObject)
                arenaObject = NewObject("Arena", null);
            var arena = Configure<ArenaBounds>(arenaObject);
            SetLocalPose(arena.transform, Vector2.zero);

            var grid = Configure<Grid>(Child(arena.transform, "Grid"));
            grid.cellSize = Vector3.one;
            var ground = Configure<Tilemap>(Child(grid.transform, "Ground"));
            var renderer = Configure<TilemapRenderer>(ground.gameObject);
            renderer.sortingLayerID = sprite.sortingLayerID;
            renderer.sortingOrder = sprite.sortingOrder - 1;
            renderer.sharedMaterial = sprite.sharedMaterial;
            FillGround(ground, tiles);

            var walls = Child(arena.transform, "Walls").transform;
            Vector2 size = arena.WorldRect.size;
            Wall(walls, "West", Vector2.left * ((size.x + 1) / 2), new Vector2(1, size.y + 2));
            Wall(walls, "East", Vector2.right * ((size.x + 1) / 2), new Vector2(1, size.y + 2));
            Wall(walls, "South", Vector2.down * ((size.y + 1) / 2), new Vector2(size.x, 1));
            Wall(walls, "North", Vector2.up * ((size.y + 1) / 2), new Vector2(size.x, 1));

            if (!player.GetComponentsInChildren<Collider2D>().Any(c => c.enabled && !c.isTrigger &&
                    c.attachedRigidbody == player.GetComponent<Rigidbody2D>()))
                Undo.AddComponent<BoxCollider2D>(player.gameObject);

            Undo.RecordObject(camera, Label);
            var follow = Configure<CameraFollow>(camera.gameObject);
            var settings = new SerializedObject(follow);
            settings.FindProperty("player").objectReferenceValue = player.transform;
            settings.FindProperty("arena").objectReferenceValue = arena;
            settings.ApplyModifiedProperties();
            camera.orthographic = true;
            camera.orthographicSize = settings.FindProperty("preferredOrthographicSize").floatValue;

            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity could not save GameScene.");
            Undo.CollapseUndoOperations(group);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    private static Tile[] LoadGroundTiles()
    {
        if (!AssetDatabase.IsValidFolder(TilesFolder))
            AssetDatabase.CreateFolder("Assets", "ArenaTiles");
        var square = AssetDatabase.LoadAllAssetsAtPath(SquarePath).OfType<Sprite>().Single();
        Color32[] colors = { new(87, 132, 85, 255), new(82, 126, 80, 255), new(94, 139, 89, 255) };
        var tiles = new Tile[colors.Length];
        for (int i = 0; i < tiles.Length; i++)
        {
            string path = $"{TilesFolder}/Grass{i + 1}.asset";
            tiles[i] = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tiles[i]) continue;
            if (AssetDatabase.LoadMainAssetAtPath(path))
                throw new InvalidOperationException($"Expected a Tile at {path}.");
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = square;
            tile.color = colors[i];
            tile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path);
            tiles[i] = tile;
        }
        return tiles;
    }

    private static void FillGround(Tilemap ground, Tile[] palette)
    {
        int side = ArenaBounds.SideLength;
        var cells = new TileBase[side * side];
        var random = new System.Random(104);
        for (int i = 0; i < cells.Length; i++)
            cells[i] = palette[random.Next(palette.Length)];
        var bounds = new BoundsInt(-side / 2, -side / 2, 0, side, side, 1);
        Undo.RegisterCompleteObjectUndo(ground, Label);
        ground.SetTilesBlock(bounds, cells);
        ground.CompressBounds();
    }

    private static void Wall(Transform parent, string name, Vector2 center, Vector2 size)
    {
        var wall = Configure<BoxCollider2D>(Child(parent, name));
        SetLocalPose(wall.transform, center);
        wall.size = size;
        wall.offset = Vector2.zero;
        wall.isTrigger = false;
    }

    private static void SetLocalPose(Transform target, Vector2 position)
    {
        Undo.RecordObject(target, Label);
        target.SetLocalPositionAndRotation(position, Quaternion.identity);
        target.localScale = Vector3.one;
    }

    private static GameObject Child(Transform parent, string name)
    {
        var child = parent.Find(name);
        return child ? child.gameObject : NewObject(name, parent);
    }

    private static GameObject NewObject(string name, Transform parent)
    {
        var child = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(child, Label);
        if (parent) Undo.SetTransformParent(child.transform, parent, Label);
        SetLocalPose(child.transform, Vector2.zero);
        return child;
    }

    private static T Configure<T>(GameObject target) where T : Component
    {
        if (!target.TryGetComponent<T>(out var component))
            component = Undo.AddComponent<T>(target);
        Undo.RecordObject(component, Label);
        return component;
    }
}
