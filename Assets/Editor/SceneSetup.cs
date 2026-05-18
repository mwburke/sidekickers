using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Tilemaps;
using TMPro;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.Animations;

/// <summary>
/// One-shot scene setup. Run via: Sidekickers → Setup Scene
/// Creates and wires all manager GameObjects, positions stage markers,
/// and creates default PlayerStats ScriptableObject assets.
/// Safe to re-run — deletes and recreates player prefabs each time.
/// </summary>
public static class SceneSetup
{
    [MenuItem("Sidekickers/Configure Build Scenes")]
    public static void ConfigureBuildScenes()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity",   true),
            new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true),
        };
        Debug.Log("[SceneSetup] Build scenes set: index 0 = MainMenu, index 1 = SampleScene");
    }

    [MenuItem("Sidekickers/Setup Scene")]
    public static void Run()
    {
        Try("StatsAssets",    CreateStatsAssets);
        Try("FixSprites",     FixItemSpriteImports);
        Try("Camera",         SetupCamera);
        Try("GameManager",    SetupGameManager);
        Try("StageMarkers",   SetupStageMarkers);
        Try("PlayerPrefabs",  SetupPlayerPrefabs);
        Try("WireRefs",       WireSceneReferences);
        Try("GroundLayer",    SetupGroundLayer);
        Try("InventorySlots", SetupInventorySlots);
        Try("GameCanvas",     SetupGameCanvas);

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("[SceneSetup] Done! Check the Inspector to wire prefab references on LevelController.");
    }

    private static void Try(string section, System.Action action)
    {
        try   { action(); }
        catch (System.Exception e) { Debug.LogError($"[SceneSetup] {section} failed: {e.Message}\n{e.StackTrace}"); }
    }

    // ── PlayerStats assets ────────────────────────────────────────────────────
    // Values derived from Godot source ÷ 16 (PPU scaling)
    // Sidekicker: maxSpeed=150/16≈9.38, accel=400/16=25, friction=300/16=18.75 (air = same values)
    //             jump=100/16=6.25, gravity=250/16≈15.6, maxFall=450/16≈28.1
    // Hero:       maxSpeed=100/16=6.25, jump=80/16=5.0, gravity same
    // groundCheckOffset: capsule half-height=0.75, so check point = -0.75 + slight margin → -0.8
    private static void CreateStatsAssets()
    {
        UpsertStats(
            "Assets/Player/Data/SidekickerStats.asset",
            maxSpeed: 9.375f, accel: 25f, friction: 18.75f, airFriction: 1.0f,
            jumpSpeed: 6.25f, jumpHold: 0.3f, coyote: 0.2f,
            gravity: 15.625f, maxFall: 28.125f,
            groundCheckRadius: 0.15f, groundCheckOffset: new Vector2(0f, -0.8f)
        );
        UpsertStats(
            "Assets/Player/Data/HeroStats.asset",
            maxSpeed: 6.25f,  accel: 18.75f, friction: 15f, airFriction: 1.0f,
            jumpSpeed: 5.0f,  jumpHold: 0.2f, coyote: 0.2f,
            gravity: 15.625f, maxFall: 28.125f,
            groundCheckRadius: 0.15f, groundCheckOffset: new Vector2(0f, -0.8f)
        );
    }

    private static void UpsertStats(string path,
        float maxSpeed, float accel, float friction, float airFriction,
        float jumpSpeed, float jumpHold, float coyote,
        float gravity, float maxFall,
        float groundCheckRadius, Vector2 groundCheckOffset)
    {
        var stats = AssetDatabase.LoadAssetAtPath<PlayerStats>(path);
        if (stats == null)
        {
            stats = ScriptableObject.CreateInstance<PlayerStats>();
            System.IO.Directory.CreateDirectory(
                System.IO.Path.GetDirectoryName(
                    System.IO.Path.Combine(Application.dataPath, "..", path)));
            AssetDatabase.CreateAsset(stats, path);
        }

        stats.maxHorizontalSpeed    = maxSpeed;
        stats.horizontalAcceleration = accel;
        stats.frictionDeceleration  = friction;
        stats.airFrictionMultiplier = airFriction;
        stats.jumpSpeed             = jumpSpeed;
        stats.maxJumpHoldTime       = jumpHold;
        stats.coyoteTime            = coyote;
        stats.gravity               = gravity;
        stats.maxFallSpeed          = maxFall;
        stats.groundCheckRadius     = groundCheckRadius;
        stats.groundCheckOffset     = groundCheckOffset;
        // groundLayer set manually in Inspector (Layer 6 = "Ground")

        EditorUtility.SetDirty(stats);
        AssetDatabase.SaveAssets();
        Debug.Log($"[SceneSetup] Upserted stats: {path}");
    }

    // ── Fix item sprite imports ───────────────────────────────────────────────
    /// <summary>
    /// Sets all item PNGs in Assets/Items/Visuals/ to Point filtering and PPU=16
    /// so they look crisp in-game instead of blurry.
    /// </summary>
    [MenuItem("Sidekickers/Fix Sprite Imports")]
    public static void FixItemSpriteImports()
    {
        string[] folders = { "Assets/Items/Visuals" };
        var guids = AssetDatabase.FindAssets("t:Texture2D", folders);
        int fixed_ = 0;
        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;

            bool dirty = false;
            if (imp.filterMode != FilterMode.Point)
            { imp.filterMode = FilterMode.Point; dirty = true; }
            if (imp.spritePixelsPerUnit != 16f)
            { imp.spritePixelsPerUnit = 16f; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed)
            { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.mipmapEnabled)
            { imp.mipmapEnabled = false; dirty = true; }

            if (dirty) { imp.SaveAndReimport(); fixed_++; }
        }
        Debug.Log($"[SceneSetup] Fixed sprite imports: {fixed_} texture(s) updated.");
    }

    // ── Camera ────────────────────────────────────────────────────────────────
    private static void SetupCamera()
    {
        var camGO = GameObject.FindWithTag("MainCamera");
        if (camGO == null) { Debug.LogWarning("[SceneSetup] No MainCamera found."); return; }

        if (!camGO.TryGetComponent<FollowCamera>(out _))
            camGO.AddComponent<FollowCamera>();

        Debug.Log("[SceneSetup] FollowCamera added to Main Camera.");
    }

    // ── GameManager ───────────────────────────────────────────────────────────
    private static void SetupGameManager()
    {
        var go = GetOrCreate("GameManager");
        if (!go.TryGetComponent<LevelController>(out _)) go.AddComponent<LevelController>();
        if (!go.TryGetComponent<GameManager>(out _))     go.AddComponent<GameManager>();
        Debug.Log("[SceneSetup] LevelController + GameManager on GameManager.");
    }

    // ── Stage markers ─────────────────────────────────────────────────────────
    private static void SetupStageMarkers()
    {
        // StartPoint — converted from Godot pixel (299,184): Unity world = (299/16, -184/16)
        var start = GetOrCreate("StartPoint");
        start.transform.position = new Vector3(18.69f, -11.0f, 0f);
        AddFlagSprite(start, new Color(0.1f, 0.85f, 0.1f), "StartFlag");   // green

        // EndArea — converted from Godot pixel (275,260): Unity world = (275/16, -260/16)
        var endGO = GetOrCreate("EndArea");
        endGO.transform.position = new Vector3(17.19f, -16.0f, 0f);
        AddFlagSprite(endGO, new Color(0.9f, 0.15f, 0.15f), "EndFlag");    // red
        if (!endGO.TryGetComponent<EndArea>(out _))
            endGO.AddComponent<EndArea>();
        EnsureTriggerBox(endGO, new Vector2(1.5f, 2f));

        // KillPlane — well below the floor tiles (floor bottom ≈ -18.5 Unity world)
        var kpGO = GetOrCreate("KillPlane");
        kpGO.transform.position = new Vector3(18f, -22f, 0f);
        if (!kpGO.TryGetComponent<KillPlane>(out _))
            kpGO.AddComponent<KillPlane>();
        EnsureTriggerBox(kpGO, new Vector2(60f, 2f));

        // PlacedItemsContainer (empty transform holder)
        GetOrCreate("PlacedItemsContainer");

        // PlacementManager
        var pmGO = GetOrCreate("PlacementManager");
        if (!pmGO.TryGetComponent<PlacementManager>(out _))
            pmGO.AddComponent<PlacementManager>();

        // InventoryUI canvas
        SetupInventoryCanvas();

        Debug.Log("[SceneSetup] Stage markers placed.");
    }

    private static void EnsureTriggerBox(GameObject go, Vector2 size)
    {
        if (!go.TryGetComponent<BoxCollider2D>(out var col))
            col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size      = size;
    }

    // ── Inventory UI canvas ───────────────────────────────────────────────────
    private static void SetupInventoryCanvas()
    {
        // Ensure an EventSystem exists — UI buttons require one to receive clicks
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<StandaloneInputModule>();
            Debug.Log("[SceneSetup] Created EventSystem.");
        }

        // Always destroy and recreate canvas so hierarchy is clean
        var existing = GameObject.Find("InventoryCanvas");
        if (existing != null) Object.DestroyImmediate(existing);

        var canvasGO = new GameObject("InventoryCanvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        // InventoryUI panel (HorizontalLayoutGroup)
        var panelGO = GetOrCreateChild(canvasGO, "InventoryUI");
        var rect    = panelGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot     = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 20f);
        rect.sizeDelta = new Vector2(300f, 80f);

        if (!panelGO.TryGetComponent<HorizontalLayoutGroup>(out var hlg))
            hlg = panelGO.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing           = 8f;
        hlg.childAlignment    = TextAnchor.MiddleCenter;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;

        if (!panelGO.TryGetComponent<InventoryUI>(out _))
            panelGO.AddComponent<InventoryUI>();

        // Global placement count label (top-left)
        var countGO   = GetOrCreateChild(canvasGO, "PlacementCountLabel");
        var countRect = countGO.GetComponent<RectTransform>();
        countRect.anchorMin = new Vector2(0f, 1f);
        countRect.anchorMax = new Vector2(0f, 1f);
        countRect.pivot     = new Vector2(0f, 1f);
        countRect.anchoredPosition = new Vector2(10f, -10f);
        countRect.sizeDelta = new Vector2(250f, 36f);
        if (!countGO.TryGetComponent<TextMeshProUGUI>(out _))
        {
            var ct       = countGO.AddComponent<TextMeshProUGUI>();
            ct.text      = "10 / 10 placements left";
            ct.fontSize  = 18;
            ct.alignment = TextAlignmentOptions.MidlineLeft;
            ct.color     = Color.white;
        }

        // Timer label
        var timerGO   = GetOrCreateChild(canvasGO, "TimerLabel");
        var timerRect = timerGO.GetComponent<RectTransform>();
        timerRect.anchorMin = new Vector2(0.5f, 1f);
        timerRect.anchorMax = new Vector2(0.5f, 1f);
        timerRect.pivot     = new Vector2(0.5f, 1f);
        timerRect.anchoredPosition = new Vector2(0f, -10f);
        timerRect.sizeDelta = new Vector2(200f, 40f);
        if (!timerGO.TryGetComponent<TextMeshProUGUI>(out _))
        {
            var t        = timerGO.AddComponent<TextMeshProUGUI>();
            t.text       = "0:00.000";
            t.fontSize   = 24;
            t.alignment  = TextAlignmentOptions.Midline;
            t.color      = Color.white;
        }
    }

    // ── Player prefabs ────────────────────────────────────────────────────────
    private static void SetupPlayerPrefabs()
    {
        EnsureTag("Sidekicker");
        EnsureTag("Hero");
        AssetDatabase.Refresh();

        // Sidekicker: idle frame = col1, controller = Sidekicker.controller
        CreatePlayerPrefab(
            prefabPath:      "Assets/Player/Sidekickers/Sidekicker.prefab",
            tag:             "Sidekicker",
            statsPath:       "Assets/Player/Data/SidekickerStats.asset",
            sheetPath:       "Assets/Player/Sidekickers/sidekicker_01_sheet.png",
            idleSpriteIndex: 1,                          // col1 = idle frame
            controllerPath:  "Assets/Player/Sidekickers/Animations/Sidekicker.controller"
        );

        // Hero: idle frame = col5, controller = Hero.controller
        CreatePlayerPrefab(
            prefabPath:      "Assets/Player/Hero/Hero.prefab",
            tag:             "Hero",
            statsPath:       "Assets/Player/Data/HeroStats.asset",
            sheetPath:       "Assets/Player/Hero/hero_01.png",
            idleSpriteIndex: 5,                          // col5 = idle frame
            controllerPath:  "Assets/Player/Hero/Animations/Hero.controller"
        );
    }

    private static void EnsureTag(string tag)
    {
        var tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) return;

        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
        Debug.Log($"[SceneSetup] Registered tag: {tag}");
    }

    /// <summary>
    /// Builds a player prefab with:
    ///   Root: Rigidbody2D, CapsuleCollider2D, SpriteRenderer, Animator,
    ///         PlayerController, PlayerHealth, PlayerAnimator
    /// The SpriteRenderer is on the root so animation clips (path="") bind correctly.
    /// transform.localScale flipping in PlayerAnimator also works on root.
    /// </summary>
    private static void CreatePlayerPrefab(
        string prefabPath, string tag,
        string statsPath, string sheetPath,
        int idleSpriteIndex, string controllerPath)
    {
        // Delete stale prefab so we always rebuild with fresh settings
        string fullPath = System.IO.Path.Combine(Application.dataPath, "..", prefabPath);
        if (System.IO.File.Exists(fullPath))
        {
            AssetDatabase.DeleteAsset(prefabPath);
            Debug.Log($"[SceneSetup] Deleted stale prefab: {prefabPath}");
        }

        string goName = System.IO.Path.GetFileNameWithoutExtension(prefabPath);
        var go = new GameObject(goName);
        go.tag = tag;

        // ── Physics ───────────────────────────────────────────────────────────
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale            = 0f;   // PlayerController applies gravity manually
        rb.freezeRotation          = true;
        rb.collisionDetectionMode  = CollisionDetectionMode2D.Continuous;
        rb.sleepMode               = RigidbodySleepMode2D.NeverSleep;

        // CapsuleCollider2D matching Godot CapsuleShape2D radius=5px, height=24px at PPU=16
        // Unity CapsuleCollider2D size = (diameter, total_height) = (0.625, 1.5)
        var cap = go.AddComponent<CapsuleCollider2D>();
        cap.direction = CapsuleDirection2D.Vertical;
        cap.size      = new Vector2(0.625f, 1.5f);
        cap.offset    = Vector2.zero;

        // ── SpriteRenderer on root (path="" in animation clips) ───────────────
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite   = LoadSprite(sheetPath, idleSpriteIndex);
        sr.drawMode = SpriteDrawMode.Simple;

        // ── Animator on root ──────────────────────────────────────────────────
        var animator    = go.AddComponent<Animator>();
        var controller  = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
        if (controller != null)
            animator.runtimeAnimatorController = controller;
        else
            Debug.LogWarning($"[SceneSetup] Animator controller not found: {controllerPath}. " +
                             "Run Sidekickers → Setup Animations first.");

        // ── Player scripts ────────────────────────────────────────────────────
        var pc = go.AddComponent<PlayerController>();
        go.AddComponent<PlayerHealth>();
        go.AddComponent<PlayerAnimator>();

        // Assign stats & sprite-renderer reference via SerializedObject
        var stats = AssetDatabase.LoadAssetAtPath<PlayerStats>(statsPath);
        if (stats != null)
        {
            var so = new SerializedObject(pc);
            var statsProp = so.FindProperty("stats");
            var srProp    = so.FindProperty("spriteRenderer");
            if (statsProp != null) statsProp.objectReferenceValue = stats;
            if (srProp    != null) srProp.objectReferenceValue    = sr;
            so.ApplyModifiedProperties();
        }
        else
        {
            Debug.LogWarning($"[SceneSetup] Stats asset not found: {statsPath}");
        }

        // ── Save prefab ───────────────────────────────────────────────────────
        string dir = System.IO.Path.GetDirectoryName(prefabPath);
        if (!AssetDatabase.IsValidFolder(dir))
            System.IO.Directory.CreateDirectory(
                System.IO.Path.Combine(Application.dataPath, "..", dir));

        PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);

        Debug.Log($"[SceneSetup] Created prefab: {prefabPath}");
    }

    /// <summary>Load a specific sprite by index from a sliced sprite sheet.</summary>
    private static Sprite LoadSprite(string sheetPath, int index)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
        var sprites = new System.Collections.Generic.List<Sprite>();
        foreach (var a in all)
            if (a is Sprite s) sprites.Add(s);

        if (sprites.Count == 0)
        {
            Debug.LogWarning($"[SceneSetup] No sprites found in {sheetPath}. " +
                             "Run Sidekickers → Setup Animations first.");
            return null;
        }

        // Sort by trailing index in name (sheet sliced as name_0, name_1, …)
        sprites.Sort((a, b) =>
        {
            int ia = ExtractTrailingIndex(a.name);
            int ib = ExtractTrailingIndex(b.name);
            return ia.CompareTo(ib);
        });

        return index < sprites.Count ? sprites[index] : sprites[0];
    }

    private static int ExtractTrailingIndex(string name)
    {
        int last = name.LastIndexOf('_');
        if (last >= 0 && int.TryParse(name.Substring(last + 1), out int idx))
            return idx;
        return 0;
    }

    // ── Wire scene object references ─────────────────────────────────────────
    /// <summary>
    /// Separate menu item — useful if you already ran Setup Scene and just need to
    /// re-wire after a domain reload or undo cleared the Inspector references.
    /// Also called automatically at the end of Setup Scene.
    /// </summary>
    [MenuItem("Sidekickers/Wire Scene")]
    public static void WireSceneReferences()
    {
        // Locate key objects
        var levelCtrlGO = GameObject.Find("GameManager");
        var placeMgrGO  = GameObject.Find("PlacementManager");
        var startPt     = GameObject.Find("StartPoint");
        var endAreaGO   = GameObject.Find("EndArea");
        var containerGO = GameObject.Find("PlacedItemsContainer");
        var camGO       = GameObject.FindWithTag("MainCamera");

        // Tilemap: child of Grid named "Ground"
        Tilemap groundTilemap = null;
        var gridGO = GameObject.Find("Grid");
        if (gridGO != null)
            groundTilemap = gridGO.GetComponentInChildren<Tilemap>();

        // ── Wire LevelController ──────────────────────────────────────────────
        if (levelCtrlGO != null && levelCtrlGO.TryGetComponent<LevelController>(out var lc))
        {
            var so = new SerializedObject(lc);

            SetRef(so, "sidekickerPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Player/Sidekickers/Sidekicker.prefab"));
            SetRef(so, "heroPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Player/Hero/Hero.prefab"));
            SetRef(so, "startPoint",           startPt?.transform);
            SetRef(so, "endArea",              endAreaGO?.GetComponent<EndArea>());
            SetRef(so, "placedItemsContainer", containerGO?.transform);
            SetRef(so, "placementManager",     placeMgrGO?.GetComponent<PlacementManager>());
            SetRef(so, "followCamera",         camGO?.GetComponent<FollowCamera>());

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(lc);
            Debug.Log("[SceneSetup] Wired LevelController.");
        }
        else Debug.LogWarning("[SceneSetup] GameManager/LevelController not found.");

        // Wire GameManager.currentLevel
        if (levelCtrlGO != null && levelCtrlGO.TryGetComponent<GameManager>(out var gm))
        {
            var so = new SerializedObject(gm);
            SetRef(so, "currentLevel",
                AssetDatabase.LoadAssetAtPath<LevelData>("Assets/Gameplay/Levels/Level_Test.asset"));
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(gm);
            Debug.Log("[SceneSetup] Wired GameManager.currentLevel.");
        }

        // ── Wire PlacementManager ─────────────────────────────────────────────
        TMP_Text placementCountLabel = null;
        var countLabelGO = GameObject.Find("PlacementCountLabel");
        if (countLabelGO != null) countLabelGO.TryGetComponent(out placementCountLabel);

        var inventoryUIComp = GameObject.Find("InventoryUI")?.GetComponent<InventoryUI>();

        if (placeMgrGO != null && placeMgrGO.TryGetComponent<PlacementManager>(out var pm))
        {
            var so = new SerializedObject(pm);
            SetRef(so, "groundTilemap",        groundTilemap);
            SetRef(so, "placedItemsContainer", containerGO?.transform);
            SetRef(so, "globalCountLabel",     placementCountLabel);
            SetRef(so, "inventoryUI",          inventoryUIComp);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(pm);
            Debug.Log("[SceneSetup] Wired PlacementManager.");
        }
        else Debug.LogWarning("[SceneSetup] PlacementManager not found.");

        // ── Wire InventoryUI ──────────────────────────────────────────────────
        var inventoryUIGO = GameObject.Find("InventoryUI");
        if (inventoryUIGO != null && inventoryUIGO.TryGetComponent<InventoryUI>(out var invUI))
        {
            var so = new SerializedObject(invUI);
            SetRef(so, "placementManager", placeMgrGO?.GetComponent<PlacementManager>());
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(invUI);
            Debug.Log("[SceneSetup] Wired InventoryUI.placementManager.");
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("[SceneSetup] Wire Scene complete.");
    }

    private static void SetRef(SerializedObject so, string propName, Object value)
    {
        var prop = so.FindProperty(propName);
        if (prop != null)
            prop.objectReferenceValue = value;
        else
            Debug.LogWarning($"[SceneSetup] Property '{propName}' not found on {so.targetObject.GetType().Name}");
    }

    // ── Ground physics layer ──────────────────────────────────────────────────
    /// <summary>
    /// Creates a "Ground" layer (index 6), moves the tilemap to it,
    /// and sets groundLayer on both PlayerStats assets.
    /// Also callable as a standalone: Sidekickers → Setup Ground Layer
    /// </summary>
    [MenuItem("Sidekickers/Setup Ground Layer")]
    public static void SetupGroundLayer()
    {
        const int GroundLayerIndex = 6;
        const string LayerName = "Ground";

        // 1. Register the layer in TagManager
        var tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layersProp = tagManager.FindProperty("layers");
        bool layerExists = false;
        for (int i = 0; i < layersProp.arraySize; i++)
        {
            if (layersProp.GetArrayElementAtIndex(i).stringValue == LayerName)
            { layerExists = true; break; }
        }
        if (!layerExists)
        {
            var layerProp = layersProp.GetArrayElementAtIndex(GroundLayerIndex);
            layerProp.stringValue = LayerName;
            tagManager.ApplyModifiedProperties();
            Debug.Log($"[SceneSetup] Registered layer '{LayerName}' at index {GroundLayerIndex}.");
        }

        // 2. Move Ground tilemap to the layer
        var gridGO = GameObject.Find("Grid");
        if (gridGO != null)
        {
            foreach (Transform child in gridGO.transform)
                child.gameObject.layer = GroundLayerIndex;
            Debug.Log("[SceneSetup] Moved tilemap to Ground layer.");
        }

        // 3. Set groundLayer on both PlayerStats assets
        int layerMask = 1 << GroundLayerIndex;
        SetStatsGroundLayer("Assets/Player/Data/SidekickerStats.asset", layerMask);
        SetStatsGroundLayer("Assets/Player/Data/HeroStats.asset",       layerMask);

        AssetDatabase.SaveAssets();
        Debug.Log("[SceneSetup] Ground layer setup complete.");
    }

    // ── Inventory slots ───────────────────────────────────────────────────────
    /// <summary>
    /// Creates one InventorySlot child per item inside the InventoryUI panel.
    /// Idempotent — clears existing slots before rebuilding.
    /// </summary>
    private static void SetupInventorySlots()
    {
        var inventoryUIGO = GameObject.Find("InventoryUI");
        if (inventoryUIGO == null)
        { Debug.LogWarning("[SceneSetup] InventoryUI not found — run Setup Scene first."); return; }

        // Clear any existing slots
        for (int i = inventoryUIGO.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(inventoryUIGO.transform.GetChild(i).gameObject);

        // Items to add: (data asset path, starting count)
        var items = new (string path, int count)[]
        {
            ("Assets/Items/Data/BoostData.asset",  3),
            ("Assets/Items/Data/SpringData.asset", 3),
            ("Assets/Items/Data/BlockData.asset",  5),
        };

        foreach (var (path, count) in items)
        {
            var itemData = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (itemData == null) { Debug.LogWarning($"[SceneSetup] ItemData not found: {path}"); continue; }

            BuildInventorySlot(inventoryUIGO, itemData, count);
        }

        EditorUtility.SetDirty(inventoryUIGO);
        Debug.Log($"[SceneSetup] Created {items.Length} inventory slots.");
    }

    private static void BuildInventorySlot(GameObject parent, ItemData data, int count)
    {
        // Root slot GO with RectTransform + Button + InventorySlot
        var slotGO = new GameObject(data.displayName + "Slot", typeof(RectTransform));
        slotGO.transform.SetParent(parent.transform, false);
        var slotRect = slotGO.GetComponent<RectTransform>();
        slotRect.sizeDelta = new Vector2(64f, 64f);

        // Background image (acts as the button visual)
        if (!slotGO.TryGetComponent<Image>(out var bgImg))
            bgImg = slotGO.AddComponent<Image>();
        bgImg.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);

        var btn = slotGO.AddComponent<Button>();

        // Icon child
        var iconGO   = new GameObject("Icon", typeof(RectTransform));
        iconGO.transform.SetParent(slotGO.transform, false);
        var iconRect = iconGO.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.1f, 0.3f);
        iconRect.anchorMax = new Vector2(0.9f, 0.9f);
        iconRect.offsetMin = iconRect.offsetMax = Vector2.zero;
        var iconImg  = iconGO.AddComponent<Image>();
        if (data.icon != null) iconImg.sprite = data.icon;

        // Count label child
        var countGO   = new GameObject("Count", typeof(RectTransform));
        countGO.transform.SetParent(slotGO.transform, false);
        var countRect = countGO.GetComponent<RectTransform>();
        countRect.anchorMin = new Vector2(0f, 0f);
        countRect.anchorMax = new Vector2(1f, 0.35f);
        countRect.offsetMin = countRect.offsetMax = Vector2.zero;
        var lbl      = countGO.AddComponent<TextMeshProUGUI>();
        lbl.text      = count.ToString();
        lbl.fontSize  = 14;
        lbl.alignment = TextAlignmentOptions.Midline;
        lbl.color     = Color.white;

        // Wire InventorySlot component
        var slot = slotGO.AddComponent<InventorySlot>();
        var so   = new SerializedObject(slot);
        SetRef(so, "itemIcon",      iconImg);
        SetRef(so, "countLabel",    lbl);
        SetRef(so, "button",        btn);
        SetRef(so, "itemData",      data);
        so.FindProperty("startingCount").intValue = count;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(slot);
    }

    private static void SetStatsGroundLayer(string path, int layerMask)
    {
        var stats = AssetDatabase.LoadAssetAtPath<PlayerStats>(path);
        if (stats == null) { Debug.LogWarning($"[SceneSetup] Stats not found: {path}"); return; }
        var so   = new SerializedObject(stats);
        var prop = so.FindProperty("groundLayer");
        if (prop != null) { prop.intValue = layerMask; so.ApplyModifiedProperties(); }
        EditorUtility.SetDirty(stats);
        Debug.Log($"[SceneSetup] Set groundLayer on {path}");
    }

    // ── Flag sprites for stage markers ───────────────────────────────────────
    /// <summary>
    /// Creates (or reuses) a small flag PNG in Assets/Stage/Sprites/ and
    /// attaches it as a SpriteRenderer to the marker GameObject.
    /// The flag is 8×24 px @ PPU=16 — a 1-px pole with a 7×8 px flag on top.
    /// </summary>
    private static void AddFlagSprite(GameObject markerGO, Color flagColor, string assetName)
    {
        const string dir = "Assets/Stage/Sprites";
        string pngPath = $"{dir}/{assetName}.png";
        string fullPng = System.IO.Path.Combine(Application.dataPath, "..", pngPath);

        if (!AssetDatabase.IsValidFolder(dir))
            System.IO.Directory.CreateDirectory(
                System.IO.Path.Combine(Application.dataPath, "..", dir));

        if (!System.IO.File.Exists(fullPng))
        {
            // 8 wide × 24 tall pixels (at PPU=16 → 0.5 × 1.5 world units)
            const int W = 8, H = 24;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var pixels = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    bool isPole = (x == 0);
                    bool isFlag = (x > 0 && y >= H / 2);   // top half = flag
                    pixels[y * W + x] = isPole ? Color.white
                                       : isFlag ? flagColor
                                       : Color.clear;
                }
            tex.SetPixels(pixels);
            tex.Apply();
            System.IO.File.WriteAllBytes(fullPng, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(pngPath);

            var imp = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType         = TextureImporterType.Sprite;
                imp.spritePixelsPerUnit = 16f;
                imp.filterMode          = FilterMode.Point;
                imp.mipmapEnabled       = false;
                imp.textureCompression  = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
        }

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        if (!markerGO.TryGetComponent<SpriteRenderer>(out var sr))
            sr = markerGO.AddComponent<SpriteRenderer>();
        sr.sprite       = sprite;
        sr.sortingOrder = 5;
    }

    // ── Main Menu scene builder ───────────────────────────────────────────────
    [MenuItem("Sidekickers/Create Main Menu Scene")]
    public static void CreateMainMenuScene()
    {
        // Create and save a new scene
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
            UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
            UnityEditor.SceneManagement.NewSceneMode.Single);

        // Camera
        var camGO = new GameObject("Main Camera");
        var cam   = camGO.AddComponent<Camera>();
        cam.clearFlags      = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.1f, 0.15f, 1f);
        cam.orthographic    = true;
        camGO.tag           = "MainCamera";

        // Canvas
        var canvasGO = new GameObject("Canvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        // Title label
        var titleGO  = new GameObject("TitleLabel", typeof(RectTransform));
        titleGO.transform.SetParent(canvasGO.transform, false);
        var titleRT  = titleGO.GetComponent<RectTransform>();
        titleRT.anchorMin = titleRT.anchorMax = new Vector2(0.5f, 0.5f);
        titleRT.pivot     = new Vector2(0.5f, 0.5f);
        titleRT.anchoredPosition = new Vector2(0f, 80f);
        titleRT.sizeDelta        = new Vector2(400f, 60f);
        var titleTxt = titleGO.AddComponent<TextMeshProUGUI>();
        titleTxt.text      = "SIDEKICKERS";
        titleTxt.fontSize  = 42;
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.color     = Color.white;

        // Play button
        var playBtn = MakeButton(canvasGO, "PlayButton", "PLAY",
            new Vector2(0f, -10f), new Vector2(200f, 55f));

        // Quit button
        var quitBtn = MakeButton(canvasGO, "QuitButton", "QUIT",
            new Vector2(0f, -80f), new Vector2(200f, 55f));

        // EventSystem
        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
        esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        // MainMenuUI component
        var uiComp = canvasGO.AddComponent<MainMenuUI>();
        {
            var so = new SerializedObject(uiComp);
            SetRef(so, "playButton", playBtn);
            SetRef(so, "quitButton", quitBtn);
            so.ApplyModifiedProperties();
        }

        // Save
        const string path = "Assets/Scenes/MainMenu.unity";
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, path);
        AssetDatabase.Refresh();
        Debug.Log($"[SceneSetup] Created Main Menu scene at {path}");
    }

    // ── Game Canvas (UI) ──────────────────────────────────────────────────────
    private static void SetupGameCanvas()
    {
        // Destroy and recreate for idempotency
        var existing = GameObject.Find("GameCanvas");
        if (existing != null) Object.DestroyImmediate(existing);

        var canvasGO = new GameObject("GameCanvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        // ── DeathFlash panel ──────────────────────────────────────────────────────
        var flashGO   = new GameObject("DeathFlashPanel", typeof(RectTransform));
        flashGO.transform.SetParent(canvasGO.transform, false);
        StretchFull(flashGO);
        var flashImg  = flashGO.AddComponent<Image>();
        flashImg.color = new Color(1f, 0f, 0f, 1f);
        var flashCG   = flashGO.AddComponent<CanvasGroup>();
        flashCG.alpha = 0f; flashCG.blocksRaycasts = false;
        var flash     = flashGO.AddComponent<DeathFlash>();
        {
            var so = new SerializedObject(flash);
            SetRef(so, "canvasGroup", flashCG);
            so.ApplyModifiedProperties();
        }

        // ── Pause overlay ─────────────────────────────────────────────────────────
        var pauseGO  = new GameObject("PauseMenuPanel", typeof(RectTransform));
        pauseGO.transform.SetParent(canvasGO.transform, false);
        StretchFull(pauseGO);
        var pauseImg = pauseGO.AddComponent<Image>();
        pauseImg.color = new Color(0f, 0f, 0f, 0.7f);
        var pauseCG  = pauseGO.AddComponent<CanvasGroup>();
        pauseCG.alpha = 0f; pauseCG.blocksRaycasts = false;

        // Title
        var pauseTitle = MakeTMPLabel(pauseGO, "PauseTitle", "PAUSED", 36,
            new Vector2(0f, 80f), new Vector2(300f, 50f));

        // Resume button
        var resumeBtn = MakeButton(pauseGO, "ResumeButton", "RESUME",
            new Vector2(0f, 20f), new Vector2(200f, 50f));

        // Restart button
        var restartBtn1 = MakeButton(pauseGO, "RestartButton", "RESTART",
            new Vector2(0f, -50f), new Vector2(200f, 50f));

        // Main Menu button
        var mainMenuBtn = MakeButton(pauseGO, "MainMenuButton", "MAIN MENU",
            new Vector2(0f, -120f), new Vector2(200f, 50f));

        var pauseUI = pauseGO.AddComponent<PauseMenuUI>();
        {
            var so = new SerializedObject(pauseUI);
            SetRef(so, "canvasGroup",    pauseCG);
            SetRef(so, "resumeButton",   resumeBtn);
            SetRef(so, "restartButton",  restartBtn1);
            SetRef(so, "mainMenuButton", mainMenuBtn);
            so.ApplyModifiedProperties();
        }

        // ── Complete overlay ──────────────────────────────────────────────────────
        var completeGO  = new GameObject("CompletePanel", typeof(RectTransform));
        completeGO.transform.SetParent(canvasGO.transform, false);
        StretchFull(completeGO);
        var completeBG  = completeGO.AddComponent<Image>();
        completeBG.color = new Color(0f, 0f, 0f, 0.75f);
        var completeCG  = completeGO.AddComponent<CanvasGroup>();
        completeCG.alpha = 0f; completeCG.blocksRaycasts = false;

        var timeLbl   = MakeTMPLabel(completeGO, "TimeLabel",  "0:00.000", 32, new Vector2(0f,  60f), new Vector2(300f, 50f));
        var starsLbl  = MakeTMPLabel(completeGO, "StarsLabel", "★★★",     48, new Vector2(0f,   0f), new Vector2(300f, 60f));
        var restartBtn2 = MakeButton(completeGO, "RestartButton", "RESTART", new Vector2(-70f, -80f), new Vector2(120f, 44f));
        var nextBtn     = MakeButton(completeGO, "NextButton",    "NEXT",    new Vector2( 70f, -80f), new Vector2(120f, 44f));

        var completeUI = completeGO.AddComponent<LevelCompleteUI>();
        {
            var so = new SerializedObject(completeUI);
            SetRef(so, "canvasGroup",   completeCG);
            SetRef(so, "timeLabel",     timeLbl);
            SetRef(so, "starsLabel",    starsLbl);
            SetRef(so, "restartButton", restartBtn2);
            SetRef(so, "nextButton",    nextBtn);
            so.ApplyModifiedProperties();
        }

        // ── Add LevelTimerUI to existing TimerLabel in InventoryCanvas ────────────
        var timerGO = GameObject.Find("TimerLabel");
        if (timerGO != null)
        {
            if (!timerGO.TryGetComponent<LevelTimerUI>(out var timerUI))
                timerUI = timerGO.AddComponent<LevelTimerUI>();
            var so = new SerializedObject(timerUI);
            if (timerGO.TryGetComponent<TMP_Text>(out var tmp))
                SetRef(so, "label", tmp);
            so.ApplyModifiedProperties();
        }

        Debug.Log("[SceneSetup] GameCanvas created.");
    }

    private static void StretchFull(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static TMP_Text MakeTMPLabel(GameObject parent, string name, string text,
        float fontSize, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go   = GetOrCreateChild(parent, name);
        var rt   = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta        = sizeDelta;
        if (!go.TryGetComponent<TextMeshProUGUI>(out var lbl))
            lbl = go.AddComponent<TextMeshProUGUI>();
        lbl.text      = text;
        lbl.fontSize  = fontSize;
        lbl.alignment = TextAlignmentOptions.Midline;
        lbl.color     = Color.white;
        return lbl;
    }

    private static Button MakeButton(GameObject parent, string name, string label,
        Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go  = GetOrCreateChild(parent, name);
        var rt  = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta        = sizeDelta;
        if (!go.TryGetComponent<Image>(out var img))
            img = go.AddComponent<Image>();
        img.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
        if (!go.TryGetComponent<Button>(out var btn))
            btn = go.AddComponent<Button>();

        // Label child
        var lblGO = GetOrCreateChild(go, "Label");
        var lrt   = lblGO.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;
        if (!lblGO.TryGetComponent<TextMeshProUGUI>(out var txt))
            txt = lblGO.AddComponent<TextMeshProUGUI>();
        txt.text      = label;
        txt.fontSize  = 20;
        txt.alignment = TextAlignmentOptions.Midline;
        txt.color     = Color.white;
        return btn;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static GameObject GetOrCreate(string name)
    {
        var go = GameObject.Find(name);
        if (go == null) go = new GameObject(name);
        return go;
    }

    private static GameObject GetOrCreateChild(GameObject parent, string childName)
    {
        var existing = parent.transform.Find(childName);
        if (existing != null) return existing.gameObject;

        var child = new GameObject(childName, typeof(RectTransform));
        child.transform.SetParent(parent.transform, false);
        return child;
    }
}
