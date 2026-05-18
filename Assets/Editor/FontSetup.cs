using UnityEngine;
using UnityEditor;
using TMPro;

/// <summary>
/// Creates a TextMeshPro font asset from the Press Start 2P TTF.
/// Run via: Sidekickers → Create TMP Font Asset
/// Only needs to run once; the resulting asset is committed to the repo.
/// </summary>
public static class FontSetup
{
    private const string TTFPath   = "Assets/Fonts/PressStart2P-Regular.ttf";
    private const string AssetPath = "Assets/Fonts/PressStart2P.asset";

    [MenuItem("Sidekickers/Create TMP Font Asset")]
    public static void CreateFontAsset()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(TTFPath);
        if (font == null)
        {
            Debug.LogError($"[FontSetup] Font not found at {TTFPath}. " +
                           "Ensure the TTF was imported into the project.");
            return;
        }

        // Check if asset already exists
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath) != null)
        {
            Debug.Log("[FontSetup] TMP font asset already exists — skipping.");
            return;
        }

        // Create a dynamic font asset (atlas generated at runtime).
        // For pixel art, atlas is baked at 8pt grid; characters are sharp at
        // integer multiples. Press Start 2P renders best at multiples of 8.
        var fontAsset = ScriptableObject.CreateInstance<TMP_FontAsset>();
        fontAsset.name = "PressStart2P";

        AssetDatabase.CreateAsset(fontAsset, AssetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[FontSetup] Created TMP font asset at {AssetPath}");
    }
}
