using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

/// <summary>
/// Slices sprite sheets and builds animation clips + Animator Controllers
/// for Sidekicker and Hero, matching Godot atlas rects exactly.
///
/// Run via: Sidekickers → Setup Animations
/// </summary>
public static class AnimationSetup
{
    // Sprite sheet config: all frames are 24x24, single row, PPU=16
    private const int FrameSize = 24;
    private const int PPU       = 16;

    // ── Godot atlas x-offsets → Unity sprite index (x / FrameSize) ───────────
    // sidekicker_01_sheet.png columns: 0,1,2,3,4,5,6  (x = col*24)
    // Sidekicker animations (from sidekicker.tscn):
    //   Idle:  [col1]
    //   Jump:  [col5]
    //   Run:   [col1,col2,col3,col2,col1,col4,col5,col4]  speed=10
    //   Stop:  [col6]
    private static readonly int[] SK_Idle = { 1 };
    private static readonly int[] SK_Jump = { 5 };
    private static readonly int[] SK_Run  = { 1, 2, 3, 2, 1, 4, 5, 4 };
    private static readonly int[] SK_Stop = { 6 };

    // hero_01.png columns: 0,1,2,3,4,5  (x = col*24)
    // Hero animations (from hero.tscn):
    //   Idle:  [col5]
    //   Jump:  [col2]
    //   Run:   [col5,col1,col2,col1,col5,col3,col4,col3]  speed=5
    //   Stop:  [col0]
    private static readonly int[] HR_Idle = { 5 };
    private static readonly int[] HR_Jump = { 2 };
    private static readonly int[] HR_Run  = { 5, 1, 2, 1, 5, 3, 4, 3 };
    private static readonly int[] HR_Stop = { 0 };

    [MenuItem("Sidekickers/Setup Animations")]
    public static void Run()
    {
        AssetDatabase.Refresh();

        SliceSheet("Assets/Player/Sidekickers/sidekicker_01_sheet.png", 7);
        SliceSheet("Assets/Player/Hero/hero_01.png", 6);

        AssetDatabase.Refresh(); // ensure sprites are imported before building clips

        BuildCharacter(
            sheetPath:      "Assets/Player/Sidekickers/sidekicker_01_sheet.png",
            animFolder:     "Assets/Player/Sidekickers/Animations",
            controllerPath: "Assets/Player/Sidekickers/Animations/Sidekicker.controller",
            idleCols:  SK_Idle, runCols:  SK_Run,
            jumpCols:  SK_Jump, stopCols: SK_Stop,
            runFps: 10f, otherFps: 5f
        );

        BuildCharacter(
            sheetPath:      "Assets/Player/Hero/hero_01.png",
            animFolder:     "Assets/Player/Hero/Animations",
            controllerPath: "Assets/Player/Hero/Animations/Hero.controller",
            idleCols:  HR_Idle, runCols:  HR_Run,
            jumpCols:  HR_Jump, stopCols: HR_Stop,
            runFps: 5f, otherFps: 5f
        );

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AnimationSetup] Done — Sidekicker and Hero controllers built.");
    }

    // ── Sprite sheet slicing ──────────────────────────────────────────────────
    private static void SliceSheet(string path, int frameCount)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogError($"[AnimationSetup] Cannot find importer for {path}"); return; }

        ti.textureType         = TextureImporterType.Sprite;
        ti.spriteImportMode    = SpriteImportMode.Multiple;
        ti.filterMode          = FilterMode.Point;
        ti.textureCompression  = TextureImporterCompression.Uncompressed;
        ti.spritePixelsPerUnit = PPU;

        var metas = new List<SpriteMetaData>();
        for (int i = 0; i < frameCount; i++)
        {
            metas.Add(new SpriteMetaData
            {
                name   = $"{System.IO.Path.GetFileNameWithoutExtension(path)}_{i}",
                rect   = new Rect(i * FrameSize, 0, FrameSize, FrameSize),
                pivot  = new Vector2(0.5f, 0.5f),
                alignment = (int)SpriteAlignment.Center
            });
        }

        #pragma warning disable CS0618
        ti.spritesheet = metas.ToArray();
        #pragma warning restore CS0618
        EditorUtility.SetDirty(ti);
        ti.SaveAndReimport();

        Debug.Log($"[AnimationSetup] Sliced {frameCount} frames: {path}");
    }

    // ── Build clips + controller ──────────────────────────────────────────────
    private static void BuildCharacter(
        string sheetPath, string animFolder, string controllerPath,
        int[] idleCols, int[] runCols, int[] jumpCols, int[] stopCols,
        float runFps, float otherFps)
    {
        System.IO.Directory.CreateDirectory(
            System.IO.Path.Combine(Application.dataPath, "..", animFolder));
        AssetDatabase.Refresh();

        var sprites = LoadSprites(sheetPath);
        if (sprites == null || sprites.Length == 0)
        {
            Debug.LogError($"[AnimationSetup] No sprites found at {sheetPath}");
            return;
        }

        var idle = BuildClip(animFolder, "Idle", sprites, idleCols, otherFps, loop: true);
        var run  = BuildClip(animFolder, "Run",  sprites, runCols,  runFps,   loop: true);
        var jump = BuildClip(animFolder, "Jump", sprites, jumpCols, otherFps, loop: true);
        var stop = BuildClip(animFolder, "Stop", sprites, stopCols, otherFps, loop: false);

        BuildController(controllerPath, idle, run, jump, stop);
    }

    private static Sprite[] LoadSprites(string sheetPath)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
        var list = new List<Sprite>();
        foreach (var a in all)
            if (a is Sprite s) list.Add(s);
        list.Sort((a, b) =>
        {
            int ia = int.Parse(a.name.Split('_')[^1]);
            int ib = int.Parse(b.name.Split('_')[^1]);
            return ia.CompareTo(ib);
        });
        return list.ToArray();
    }

    private static AnimationClip BuildClip(
        string folder, string clipName, Sprite[] sprites,
        int[] cols, float fps, bool loop)
    {
        string path = $"{folder}/{clipName}.anim";

        // Overwrite if exists
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);

        var clip    = new AnimationClip { frameRate = fps };
        var binding = new EditorCurveBinding
        {
            type         = typeof(SpriteRenderer),
            path         = "",   // component is on the same GameObject
            propertyName = "m_Sprite"
        };

        var keyframes = new ObjectReferenceKeyframe[cols.Length];
        for (int i = 0; i < cols.Length; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time  = i / fps,
                value = cols[i] < sprites.Length ? sprites[cols[i]] : sprites[0]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        var settings    = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);
        Debug.Log($"[AnimationSetup] Created {path}");
        return clip;
    }

    // ── Animator Controller ───────────────────────────────────────────────────
    // Simple controller: 4 states driven by a string parameter "State"
    // transitions: AnyState → target when State == clipName
    private static void BuildController(
        string path,
        AnimationClip idle, AnimationClip run,
        AnimationClip jump, AnimationClip stop)
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("State", AnimatorControllerParameterType.Int);

        var root = ctrl.layers[0].stateMachine;
        root.anyStatePosition  = new Vector3(0, 0);
        root.entryPosition     = new Vector3(0, 50);

        // State indices: 0=Idle, 1=Run, 2=Jump, 3=Stop
        var stateIdle = AddState(ctrl, root, idle, new Vector3(250, 0));
        var stateRun  = AddState(ctrl, root, run,  new Vector3(250, 60));
        var stateJump = AddState(ctrl, root, jump, new Vector3(250, 120));
        var stateStop = AddState(ctrl, root, stop, new Vector3(250, 180));

        root.defaultState = stateIdle;

        AddAnyTransition(ctrl, root, stateIdle, 0);
        AddAnyTransition(ctrl, root, stateRun,  1);
        AddAnyTransition(ctrl, root, stateJump, 2);
        AddAnyTransition(ctrl, root, stateStop, 3);

        EditorUtility.SetDirty(ctrl);
        Debug.Log($"[AnimationSetup] Created controller: {path}");
    }

    private static AnimatorState AddState(
        AnimatorController ctrl, AnimatorStateMachine sm,
        AnimationClip clip, Vector3 pos)
    {
        var state  = sm.AddState(clip.name, pos);
        state.motion = clip;
        return state;
    }

    private static void AddAnyTransition(
        AnimatorController ctrl, AnimatorStateMachine sm,
        AnimatorState dest, int stateValue)
    {
        var t = sm.AddAnyStateTransition(dest);
        t.AddCondition(AnimatorConditionMode.Equals, stateValue, "State");
        t.hasExitTime        = false;
        t.duration           = 0f;
        t.canTransitionToSelf = false;
    }
}
