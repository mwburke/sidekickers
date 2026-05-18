using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;

/// <summary>
/// Recreates the Godot TestScene tile layout in the Unity Ground tilemap.
///
/// Run via: Sidekickers → Setup Level
///
/// Coordinate conversion from Godot to Unity:
///   Godot cell (cx, cy)  →  Unity cell (cx, -cy - 1)
///   Godot pixel (px, py) →  Unity world (px / 16,  -py / 16)
///
/// StartArea:  Godot pixel (299, 184)  →  Unity world (18.69, -11.0)
/// EndArea:    Godot pixel (275, 260)  →  Unity world (17.19, -16.0)
/// Floor row:  Godot cy=17            →  Unity cell y=-18, world top=-17.0
/// </summary>
public static class LevelSetup
{
    [MenuItem("Sidekickers/Setup Level")]
    public static void Run()
    {
        // ── Find or create the Grid / Ground tilemap ──────────────────────────
        var gridGO = GameObject.Find("Grid");
        if (gridGO == null)
        {
            gridGO = new GameObject("Grid");
            gridGO.AddComponent<Grid>();
        }

        // Find first Tilemap child; create one named "Ground" if none exists
        var tilemap = gridGO.GetComponentInChildren<Tilemap>();
        if (tilemap == null)
        {
            var groundGO = new GameObject("Ground");
            groundGO.transform.SetParent(gridGO.transform);
            tilemap = groundGO.AddComponent<Tilemap>();
            groundGO.AddComponent<TilemapRenderer>();

            // Solid collider for Ground physics
            var col = groundGO.AddComponent<TilemapCollider2D>();
            col.compositeOperation = Collider2D.CompositeOperation.Merge;
            var rb = groundGO.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            groundGO.AddComponent<CompositeCollider2D>();
        }

        // ── Get or create a tile asset ────────────────────────────────────────
        TileBase tile = FindOrCreateTile();
        if (tile == null)
        {
            Debug.LogError("[LevelSetup] Could not find or create a tile asset. " +
                           "Import a tile sprite to Assets/Tiles/ and re-run.");
            return;
        }

        // ── Clear existing tiles then paint the Godot layout ─────────────────
        tilemap.ClearAllTiles();

        var cells = GetTileCells();
        foreach (var cell in cells)
            tilemap.SetTile(cell, tile);

        Debug.Log($"[LevelSetup] Painted {cells.Length} tiles onto '{tilemap.gameObject.name}'.");

        // ── Spikes tilemap ────────────────────────────────────────────────────
        SetupSpikeTilemap(gridGO);

        // ── Move scene markers to match ───────────────────────────────────────
        RepositionMarkers();

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("[LevelSetup] Done. Run Sidekickers → Wire Scene to re-wire references.");
    }

    // ── Tile asset ────────────────────────────────────────────────────────────
    private static TileBase FindOrCreateTile()
    {
        // 1. Try any existing tile in the project
        var guids = AssetDatabase.FindAssets("t:TileBase");
        if (guids.Length > 0)
        {
            var path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var found = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            if (found != null)
            {
                Debug.Log($"[LevelSetup] Using existing tile: {path}");
                return found;
            }
        }

        // 2. Try a RuleTile
        var ruleGuids = AssetDatabase.FindAssets("t:RuleTile");
        if (ruleGuids.Length > 0)
        {
            var path = AssetDatabase.GUIDToAssetPath(ruleGuids[0]);
            var found = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            if (found != null) return found;
        }

        // 3. Create a plain white Tile so the level is always runnable
        const string fallbackPath = "Assets/Tiles/GroundTile.asset";
        System.IO.Directory.CreateDirectory(
            System.IO.Path.Combine(Application.dataPath, "..", "Assets/Tiles"));

        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.color = new Color(0.45f, 0.35f, 0.25f);  // earthy brown placeholder
        AssetDatabase.CreateAsset(tile, fallbackPath);
        AssetDatabase.SaveAssets();
        Debug.LogWarning($"[LevelSetup] Created placeholder tile at {fallbackPath}. " +
                         "Replace with your real tile sprite when ready.");
        return tile;
    }

    // ── Spike tilemap ─────────────────────────────────────────────────────────
    /// <summary>
    /// Creates (or reuses) a "Spikes" tilemap child of the Grid.
    /// Paints the 8 spike positions from the Godot TestScene SpikeLayer.
    /// Uses tile index 55 from the morning_adventures tileset
    /// (atlas col=5, row=5 in a 10-wide sheet → index 5*10+5=55).
    /// The tilemap has a trigger TilemapCollider2D and a SpikeZone component.
    /// </summary>
    private static void SetupSpikeTilemap(GameObject gridGO)
    {
        // Find or create "Spikes" child tilemap
        Tilemap spikeTilemap = null;
        foreach (Transform child in gridGO.transform)
        {
            if (child.name == "Spikes")
            {
                spikeTilemap = child.GetComponent<Tilemap>();
                break;
            }
        }

        if (spikeTilemap == null)
        {
            var spikeGO = new GameObject("Spikes");
            spikeGO.transform.SetParent(gridGO.transform);
            spikeTilemap = spikeGO.AddComponent<Tilemap>();

            var renderer = spikeGO.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = 1;   // render above ground

            // Trigger collider — does NOT use composite (stays as individual triggers)
            var col       = spikeGO.AddComponent<TilemapCollider2D>();
            col.isTrigger = true;

            // Rigidbody2D static is required for OnTriggerEnter2D to fire
            var rb = spikeGO.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;

            spikeGO.AddComponent<SpikeZone>();

            // Move to Ground layer so it can collide with players
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) spikeGO.layer = groundLayer;
        }

        // Load spike tile (morning_adventures index 55 = atlas col=5, row=5).
        // This tile visually contains upward-pointing spike shapes.
        TileBase spikeTile = AssetDatabase.LoadAssetAtPath<TileBase>(
            "Assets/Stage/BasicTiles/morning_adventures_tileset_16x16_55.asset");

        if (spikeTile == null)
        {
            Debug.LogWarning("[LevelSetup] Spike tile not found at index 55 — " +
                             "spikes painted with ground tile as fallback.");
            spikeTile = FindOrCreateTile();
        }

        // Get the ground tilemap so we can detect adjacency
        Tilemap groundTilemap = null;
        foreach (Transform child in gridGO.transform)
        {
            if (child.name == "Ground")
            {
                groundTilemap = child.GetComponent<Tilemap>();
                break;
            }
        }

        spikeTilemap.ClearAllTiles();

        var spikeCells = GetSpikeCells();
        foreach (var cell in spikeCells)
        {
            spikeTilemap.SetTile(cell, spikeTile);

            // Rotate spike to face away from the adjacent ground tile.
            // Tile 55 base orientation = spikes pointing UP (+Y).
            float angle = GetSpikeAngle(cell, groundTilemap);
            var matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, angle), Vector3.one);
            spikeTilemap.SetTransformMatrix(cell, matrix);
        }

        Debug.Log($"[LevelSetup] Painted {spikeCells.Length} spike tiles.");
    }

    // ── Marker repositioning ──────────────────────────────────────────────────
    private static void RepositionMarkers()
    {
        // StartPoint — Godot pixel (299,184) → Unity world (18.69, -11.0)
        var sp = GameObject.Find("StartPoint");
        if (sp != null)
            sp.transform.position = new Vector3(18.69f, -11.0f, 0f);

        // EndArea — Godot pixel (275,260) → Unity world (17.19, -16.0)
        var ea = GameObject.Find("EndArea");
        if (ea != null)
            ea.transform.position = new Vector3(17.19f, -16.0f, 0f);

        // KillPlane — below floor (floor bottom ≈ -18.5)
        var kp = GameObject.Find("KillPlane");
        if (kp != null)
        {
            kp.transform.position = new Vector3(18f, -22f, 0f);
            if (kp.TryGetComponent<BoxCollider2D>(out var col))
                col.size = new Vector2(80f, 2f);  // wide enough to catch all tiles
        }

        Debug.Log("[LevelSetup] Scene markers repositioned.");
    }

    // ── Spike rotation helper ─────────────────────────────────────────────────
    /// <summary>
    /// Returns the Z rotation (degrees) so the spike faces away from
    /// whichever neighbour has a ground tile. Tile 55 base = spikes pointing UP.
    ///   ground below  → UP   = 0°
    ///   ground above  → DOWN = 180°
    ///   ground left   → RIGHT = -90°
    ///   ground right  → LEFT  = 90°
    /// </summary>
    private static float GetSpikeAngle(Vector3Int cell, Tilemap ground)
    {
        if (ground == null) return 0f;

        bool below = ground.GetTile(cell + Vector3Int.down) != null;
        bool above = ground.GetTile(cell + Vector3Int.up)   != null;
        bool left  = ground.GetTile(cell + Vector3Int.left) != null;
        bool right = ground.GetTile(cell + Vector3Int.right)!= null;

        // Priority: below > above > left > right
        if (below) return   0f;   // spikes point up
        if (above) return 180f;   // spikes point down
        if (left)  return -90f;   // spikes point right
        if (right) return  90f;   // spikes point left
        return 0f;                // fallback: up
    }

    // ── Tile cell positions ───────────────────────────────────────────────────
    /// <summary>
    /// 118 tiles converted from the Godot TestScene.tscn tile_map_data.
    /// Conversion: Unity cell = (godot_cx,  -godot_cy - 1)
    /// </summary>
    private static Vector3Int[] GetTileCells() => new Vector3Int[]
    {
        // Left wall / pillar (godot x=5, y=5..13)
        new Vector3Int(  5,   -6, 0),
        new Vector3Int(  5,   -7, 0),
        new Vector3Int(  5,   -8, 0),
        new Vector3Int(  5,   -9, 0),
        new Vector3Int(  5,  -10, 0),
        new Vector3Int(  5,  -11, 0),
        new Vector3Int(  5,  -12, 0),
        new Vector3Int(  5,  -13, 0),
        new Vector3Int(  5,  -14, 0),

        // Left upper ledge (godot x=6)
        new Vector3Int(  6,   -5, 0),
        new Vector3Int(  6,   -6, 0),
        new Vector3Int(  6,  -13, 0),
        new Vector3Int(  6,  -14, 0),
        new Vector3Int(  6,  -15, 0),

        // Steps/slope (godot x=7)
        new Vector3Int(  7,  -14, 0),
        new Vector3Int(  7,  -15, 0),

        // Top-left arch (godot x=8)
        new Vector3Int(  8,   -1, 0),
        new Vector3Int(  8,   -9, 0),
        new Vector3Int(  8,  -10, 0),
        new Vector3Int(  8,  -11, 0),
        new Vector3Int(  8,  -14, 0),
        new Vector3Int(  8,  -15, 0),

        // Upper platforms and columns (godot x=9)
        new Vector3Int(  9,    0, 0),
        new Vector3Int(  9,   -1, 0),
        new Vector3Int(  9,   -9, 0),
        new Vector3Int(  9,  -11, 0),
        new Vector3Int(  9,  -14, 0),
        new Vector3Int(  9,  -15, 0),
        new Vector3Int(  9,  -16, 0),
        new Vector3Int(  9,  -18, 0),

        // Upper cliff (godot x=10)
        new Vector3Int( 10,    1, 0),
        new Vector3Int( 10,    0, 0),
        new Vector3Int( 10,   -1, 0),
        new Vector3Int( 10,   -9, 0),
        new Vector3Int( 10,  -10, 0),
        new Vector3Int( 10,  -11, 0),
        new Vector3Int( 10,  -15, 0),
        new Vector3Int( 10,  -16, 0),
        new Vector3Int( 10,  -18, 0),

        // Upper cliff continued (godot x=11)
        new Vector3Int( 11,    1, 0),
        new Vector3Int( 11,    0, 0),
        new Vector3Int( 11,   -1, 0),
        new Vector3Int( 11,   -9, 0),
        new Vector3Int( 11,  -10, 0),
        new Vector3Int( 11,  -11, 0),
        new Vector3Int( 11,  -15, 0),
        new Vector3Int( 11,  -16, 0),
        new Vector3Int( 11,  -18, 0),

        // (godot x=12)
        new Vector3Int( 12,    0, 0),
        new Vector3Int( 12,   -1, 0),
        new Vector3Int( 12,   -9, 0),
        new Vector3Int( 12,  -10, 0),
        new Vector3Int( 12,  -11, 0),
        new Vector3Int( 12,  -18, 0),

        // (godot x=13)
        new Vector3Int( 13,    0, 0),
        new Vector3Int( 13,   -1, 0),
        new Vector3Int( 13,  -10, 0),
        new Vector3Int( 13,  -11, 0),
        new Vector3Int( 13,  -18, 0),

        // (godot x=14)
        new Vector3Int( 14,  -10, 0),
        new Vector3Int( 14,  -11, 0),
        new Vector3Int( 14,  -18, 0),

        // Tall tower + EndArea column (godot x=15)
        new Vector3Int( 15,  -11, 0),
        new Vector3Int( 15,  -15, 0),
        new Vector3Int( 15,  -16, 0),
        new Vector3Int( 15,  -17, 0),
        new Vector3Int( 15,  -18, 0),

        // Start zone walls (godot x=16)
        new Vector3Int( 16,  -12, 0),
        new Vector3Int( 16,  -18, 0),

        // Start zone / mid platform (godot x=17)
        new Vector3Int( 17,   -4, 0),
        new Vector3Int( 17,  -12, 0),
        new Vector3Int( 17,  -13, 0),
        new Vector3Int( 17,  -18, 0),

        // (godot x=18)
        new Vector3Int( 18,   -4, 0),
        new Vector3Int( 18,  -13, 0),
        new Vector3Int( 18,  -18, 0),

        // (godot x=19)
        new Vector3Int( 19,   -4, 0),
        new Vector3Int( 19,  -13, 0),
        new Vector3Int( 19,  -18, 0),

        // (godot x=20)
        new Vector3Int( 20,   -4, 0),
        new Vector3Int( 20,  -13, 0),
        new Vector3Int( 20,  -14, 0),
        new Vector3Int( 20,  -18, 0),

        // (godot x=21)
        new Vector3Int( 21,   -4, 0),
        new Vector3Int( 21,  -14, 0),
        new Vector3Int( 21,  -18, 0),

        // Mid-level formations (godot x=22)
        new Vector3Int( 22,  -10, 0),
        new Vector3Int( 22,  -14, 0),
        new Vector3Int( 22,  -18, 0),

        // (godot x=23)
        new Vector3Int( 23,  -10, 0),
        new Vector3Int( 23,  -14, 0),
        new Vector3Int( 23,  -15, 0),

        // Upper-right platforms (godot x=24)
        new Vector3Int( 24,    0, 0),
        new Vector3Int( 24,  -15, 0),

        // (godot x=25)
        new Vector3Int( 25,    0, 0),
        new Vector3Int( 25,  -14, 0),
        new Vector3Int( 25,  -15, 0),

        // Right wall and column (godot x=26)
        new Vector3Int( 26,    0, 0),
        new Vector3Int( 26,   -1, 0),
        new Vector3Int( 26,   -7, 0),
        new Vector3Int( 26,   -8, 0),
        new Vector3Int( 26,  -13, 0),
        new Vector3Int( 26,  -14, 0),

        // Right tall column (godot x=27)
        new Vector3Int( 27,    0, 0),
        new Vector3Int( 27,   -1, 0),
        new Vector3Int( 27,   -6, 0),
        new Vector3Int( 27,   -7, 0),
        new Vector3Int( 27,   -9, 0),
        new Vector3Int( 27,  -10, 0),
        new Vector3Int( 27,  -11, 0),
        new Vector3Int( 27,  -12, 0),
        new Vector3Int( 27,  -13, 0),

        // Right upper ledge (godot x=28,29,30)
        new Vector3Int( 28,   -6, 0),
        new Vector3Int( 29,   -6, 0),
        new Vector3Int( 29,   -7, 0),
        new Vector3Int( 30,   -8, 0),
        new Vector3Int( 30,   -9, 0),
        new Vector3Int( 30,  -10, 0),
    };

    // ── Spike cell positions ──────────────────────────────────────────────────
    /// <summary>
    /// 8 spike positions from the Godot TestScene SpikeLayer.
    /// Same coordinate conversion as ground tiles: Unity cell = (godot_cx, -godot_cy - 1)
    /// </summary>
    private static Vector3Int[] GetSpikeCells() => new Vector3Int[]
    {
        new Vector3Int( 16, -11, 0),  // godot (16,10) — left of start column
        new Vector3Int( 26,  -9, 0),  // godot (26,8)  — right mid wall
        new Vector3Int( 17,  -5, 0),  // godot (17,4)  — top platform
        new Vector3Int( 18,  -5, 0),  // godot (18,4)  — top platform
        new Vector3Int( 19,  -5, 0),  // godot (19,4)  — top platform
        new Vector3Int(  6,  -7, 0),  // godot (6,6)   — left wall
        new Vector3Int(  6,  -8, 0),  // godot (6,7)   — left wall
        new Vector3Int(  7,  -6, 0),  // godot (7,5)   — left wall corner
    };
}
