using UnityEngine;
using UnityEditor;

/// <summary>
/// Creates item prefabs and matching ItemData ScriptableObjects.
/// Run via: Sidekickers → Setup Items
///
/// Items created:
///   Boost  — horizontal directional boost (reusable)
///   Spring — vertical launch (one-shot)
///   Block  — solid obstacle platform (one-shot, passthrough for sidekicker)
/// </summary>
public static class ItemSetup
{
    private const string PrefabFolder = "Assets/Items/Prefabs";
    private const string DataFolder   = "Assets/Items/Data";

    [MenuItem("Sidekickers/Setup Items")]
    public static void Run()
    {
        AssetDatabase.Refresh();

        EnsureFolder(PrefabFolder);
        EnsureFolder(DataFolder);

        Try("Boost",  BuildBoost);
        Try("Spring", BuildSpring);
        Try("Block",  BuildBlock);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ItemSetup] Done — Boost, Spring, and Block created.");
    }

    private static void Try(string name, System.Action action)
    {
        try   { action(); }
        catch (System.Exception e) { Debug.LogError($"[ItemSetup] {name} failed: {e.Message}\n{e.StackTrace}"); }
    }

    // ── Boost ─────────────────────────────────────────────────────────────────
    private static void BuildBoost()
    {
        var sprite = LoadSprite("Assets/Items/Visuals/boost.png");
        var data   = UpsertItemData($"{DataFolder}/BoostData.asset", "Boost", sprite,
                                    allowedRotations: new[] { 0, 1, 2, 3 });

        var prefabPath = $"{PrefabFolder}/Boost.prefab";
        if (System.IO.File.Exists(FullPath(prefabPath))) AssetDatabase.DeleteAsset(prefabPath);

        var go = new GameObject("Boost");
        AddSpriteRenderer(go, sprite);

        var col       = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size      = Vector2.one;

        var boost         = go.AddComponent<Boost>();
        // boostAmount exposed via SerializedObject — keep script default (10f)

        data.prefab = SavePrefab(go, prefabPath);
        EditorUtility.SetDirty(data);
        Debug.Log($"[ItemSetup] Built {prefabPath}");
    }

    // ── Spring ────────────────────────────────────────────────────────────────
    private static void BuildSpring()
    {
        var sprite = LoadSprite("Assets/Items/Visuals/spring.png");
        var data   = UpsertItemData($"{DataFolder}/SpringData.asset", "Spring", sprite,
                                    allowedRotations: new[] { 0, 1, 2, 3 },
                                    autoRotateToGround: true);

        var prefabPath = $"{PrefabFolder}/Spring.prefab";
        if (System.IO.File.Exists(FullPath(prefabPath))) AssetDatabase.DeleteAsset(prefabPath);

        var go = new GameObject("Spring");
        AddSpriteRenderer(go, sprite);

        var col       = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size      = new Vector2(1f, 0.5f);

        go.AddComponent<Spring>();
        // springAmount exposed via SerializedObject — keep script default (20f)

        data.prefab = SavePrefab(go, prefabPath);
        EditorUtility.SetDirty(data);
        Debug.Log($"[ItemSetup] Built {prefabPath}");
    }

    // ── Block ─────────────────────────────────────────────────────────────────
    // Solid 1×1 tile platform. No Powerup script — just a collider.
    // Sidekicker places it; Hero stands on it. Both can collide.
    private static void BuildBlock()
    {
        var sprite = LoadSprite("Assets/Items/Visuals/block.png");
        var data   = UpsertItemData($"{DataFolder}/BlockData.asset", "Block", sprite,
                                    allowedRotations: new[] { 0 }); // rotation doesn't matter for a square

        var prefabPath = $"{PrefabFolder}/Block.prefab";
        if (System.IO.File.Exists(FullPath(prefabPath))) AssetDatabase.DeleteAsset(prefabPath);

        var go = new GameObject("Block");
        AddSpriteRenderer(go, sprite);

        var col      = go.AddComponent<BoxCollider2D>();
        col.size     = Vector2.one;
        // NOT a trigger — solid platform both players can stand on

        go.AddComponent<Block>(); // IPlaceableItem — needed for right-click refund

        data.prefab = SavePrefab(go, prefabPath);
        EditorUtility.SetDirty(data);
        Debug.Log($"[ItemSetup] Built {prefabPath}");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static Sprite LoadSprite(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning($"[ItemSetup] Sprite not found: {path}");
        return sprite;
    }

    private static void AddSpriteRenderer(GameObject go, Sprite sprite)
    {
        var sr   = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        // PPU=16 means 1 world unit per tile; keep simple draw mode
        sr.drawMode = SpriteDrawMode.Simple;
    }

    private static ItemData UpsertItemData(string path, string displayName, Sprite icon,
                                            int[] allowedRotations,
                                            bool autoRotateToGround = false)
    {
        var data = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(data, path);
        }
        data.displayName        = displayName;
        data.icon               = icon;
        data.allowedRotations   = allowedRotations;
        data.autoRotateToGround = autoRotateToGround;
        EditorUtility.SetDirty(data);
        return data;
    }

    private static GameObject SavePrefab(GameObject go, string prefabPath)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (!AssetDatabase.IsValidFolder(folderPath))
            System.IO.Directory.CreateDirectory(FullPath(folderPath));
    }

    private static string FullPath(string assetPath) =>
        System.IO.Path.Combine(Application.dataPath, "..", assetPath);
}
