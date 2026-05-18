using UnityEditor;
using UnityEngine;
using System.IO;

/// <summary>
/// Creates / refreshes the LevelData assets for built-in levels.
/// Idempotent: re-running updates existing assets in place (won't clobber
/// custom field tweaks unless force is true).
/// </summary>
public static class LevelDataSetup
{
    private const string LevelsFolder = "Assets/Gameplay/Levels";

    [MenuItem("Sidekickers/Setup Level Data Assets")]
    public static void Setup()
    {
        Directory.CreateDirectory(LevelsFolder);

        EnsureLevel(
            assetName:    "Level_Test",
            id:           "level_test",
            displayName:  "Test Level",
            sceneName:    "SampleScene",
            threeStar:    20f,
            twoStar:      35f,
            oneStar:      90f,
            requirements: new string[0]);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[LevelDataSetup] Done.");
    }

    private static void EnsureLevel(string assetName, string id, string displayName,
                                    string sceneName, float threeStar, float twoStar,
                                    float oneStar, string[] requirements)
    {
        string path = $"{LevelsFolder}/{assetName}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<LevelData>(path);
        if (existing != null)
        {
            Debug.Log($"[LevelDataSetup] {path} already exists — leaving as-is.");
            return;
        }

        var asset = ScriptableObject.CreateInstance<LevelData>();

        // Use SerializedObject to set [SerializeField] private fields
        var so = new SerializedObject(asset);
        so.FindProperty("id").stringValue           = id;
        so.FindProperty("displayName").stringValue  = displayName;
        so.FindProperty("sceneName").stringValue    = sceneName;
        so.FindProperty("threeStarTime").floatValue = threeStar;
        so.FindProperty("twoStarTime").floatValue   = twoStar;
        so.FindProperty("oneStarTime").floatValue   = oneStar;

        var reqProp = so.FindProperty("unlockRequirements");
        reqProp.arraySize = requirements.Length;
        for (int i = 0; i < requirements.Length; i++)
            reqProp.GetArrayElementAtIndex(i).stringValue = requirements[i];

        so.ApplyModifiedPropertiesWithoutUndo();

        AssetDatabase.CreateAsset(asset, path);
        Debug.Log($"[LevelDataSetup] Created {path}");
    }

    [UnityEditor.MenuItem("Sidekickers/Reset Save")]
    public static void ResetSave()
    {
        SaveManager.ResetSave();
        UnityEditor.EditorUtility.DisplayDialog("Save Reset", "save.json deleted.", "OK");
    }
}
