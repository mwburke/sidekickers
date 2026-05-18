using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class LevelRecord
{
    public string id;
    public float  bestTime;
    public int    stars;
    public bool   completed;
}

[Serializable]
public class SaveData
{
    public List<LevelRecord> levels = new List<LevelRecord>();
}

/// <summary>
/// Flat JSON save via JsonUtility. Auto-loaded on first access.
/// </summary>
public static class SaveManager
{
    private static SaveData _data;
    private static string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

    private static SaveData Data { get { if (_data == null) Load(); return _data; } }

    public static void Load()
    {
        if (File.Exists(SavePath))
        {
            try   { _data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath)); }
            catch { _data = new SaveData(); }
        }
        else _data = new SaveData();
    }

    public static void Save() =>
        File.WriteAllText(SavePath, JsonUtility.ToJson(Data, prettyPrint: true));

    public static LevelRecord GetRecord(string id) =>
        Data.levels.Find(r => r.id == id);

    /// <summary>Update best time + stars if improved. Always sets completed=true.</summary>
    public static void RecordFinish(string id, float time, int stars)
    {
        if (string.IsNullOrEmpty(id)) return;
        var rec = Data.levels.Find(r => r.id == id);
        if (rec == null) { rec = new LevelRecord { id = id }; Data.levels.Add(rec); }
        rec.completed = true;
        if (rec.bestTime == 0f || time < rec.bestTime) rec.bestTime = time;
        if (stars > rec.stars) rec.stars = stars;
        Save();
    }

    public static void ResetSave()
    {
        _data = new SaveData();
        if (File.Exists(SavePath)) File.Delete(SavePath);
        Debug.Log("[SaveManager] Save reset.");
    }
}
