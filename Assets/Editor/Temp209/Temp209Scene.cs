// temp: order 209 phase 2b. Builds Assets/Scenes/Samples/ChickxelAnimationSample.unity, its ground sprite and
// collision tile, and the 2D renderer data when develop has none, in the check worktree, then copies them back to Mine.
// Removed before the branch ends.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BeforeJam.Samples.ChickxelHero;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
static class Temp209Scene
{
    const string Tag = "b";
    const string Mine = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-184923-12";
    const string Report = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\209_scene.txt";
    const string ScenePath = "Assets/Scenes/Samples/ChickxelAnimationSample.unity";
    const string ArtDir = "Assets/Art/Samples/ChickxelAnimationSample";
    const string GroundPng = ArtDir + "/Ground.png";
    const string TileAsset = ArtDir + "/CollisionTile.asset";
    const string Renderer2DPath = "Assets/Settings/Renderer2D.asset";
    const string HeroPng = "Assets/Art/Samples/ChickxelHero/JamHero.png";
    const string HeroController = "Assets/Art/Samples/ChickxelHero/JamHero.controller";
    const string SpriteLit = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

    static Temp209Scene() { EditorApplication.delayCall += Run; }

    static string Root => Directory.GetParent(Application.dataPath).FullName;
    static string Marker => Path.Combine(Root, "Library", "Temp209Scene_" + Tag + ".done");
    static readonly List<string> Changed = new List<string>();

    static void Run()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        { EditorApplication.delayCall += Run; return; }
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, DateTime.Now.ToString("o"));
        var log = new StringBuilder();
        log.AppendLine("== Temp209Scene " + Tag + " " + DateTime.Now.ToString("o") + " root " + Root);
        Flush(log, "start");
        try { Build(log); }
        catch (Exception e) { log.AppendLine("ERROR " + e); }
        Flush(log, "end");
    }

    static void Flush(StringBuilder log, string step)
    {
        log.AppendLine("-- step " + step + " " + DateTime.Now.ToString("HH:mm:ss.fff"));
        try { Directory.CreateDirectory(Path.GetDirectoryName(Report)); File.WriteAllText(Report, log.ToString()); }
        catch (Exception e) { log.AppendLine("report write failed: " + e.Message); }
        try { var p = Path.Combine(Mine, "Temp", "Temp209_scene_log.txt"); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p, log.ToString()); }
        catch (Exception e) { log.AppendLine("fallback write failed: " + e.Message); }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void Build(StringBuilder log)
    {
        EnsureFolder("Assets/Scenes/Samples");
        EnsureFolder(ArtDir);
        Flush(log, "folders");

        var ground = MakeGroundSprite(log);
        Flush(log, "ground sprite");

        var tile = AssetDatabase.LoadAssetAtPath<Tile>(TileAsset);
        bool newTile = tile == null;
        if (newTile) tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = ground;
        tile.colliderType = Tile.ColliderType.Grid;
        if (newTile) AssetDatabase.CreateAsset(tile, TileAsset); else EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        log.AppendLine("tile new " + newTile);
        Changed.Add(TileAsset);
        log.AppendLine("tile " + TileAsset + " guid " + AssetDatabase.AssetPathToGUID(TileAsset));
        Flush(log, "tile");

        int rendererIndex = SetUpRenderer2D(log);
        Flush(log, "renderer");

        // a new scene unloads assets nothing in the old scene holds, so every asset is loaded again after it
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ground = AssetDatabase.LoadAssetAtPath<Sprite>(GroundPng);
        tile = AssetDatabase.LoadAssetAtPath<Tile>(TileAsset);
        log.AppendLine("after new scene: ground " + (ground != null) + " tile " + (tile != null) + " tile sprite " + (tile != null && tile.sprite != null) + " collider " + (tile != null ? tile.colliderType.ToString() : "-"));
        var lit = AssetDatabase.LoadAssetAtPath<Material>(SpriteLit);
        log.AppendLine("Sprite-Lit-Default " + (lit != null ? "found" : "MISSING at " + SpriteLit));
        var heroSprites = AssetDatabase.LoadAllAssetsAtPath(HeroPng).OfType<Sprite>().ToArray();
        var idle0 = heroSprites.FirstOrDefault(s => s.name == "JamHero_idle_0");
        var anim = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HeroController);
        log.AppendLine("hero sprites " + heroSprites.Length + ", idle_0 " + (idle0 != null) + ", controller " + (anim != null));

        // camera: one 480x270 screen at 32 PPU, 2D renderer, no pixel perfect camera
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0, 0, -10);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 4.21875f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(36, 40, 56, 255);
        camGo.AddComponent<AudioListener>();
        var camData = cam.GetUniversalAdditionalCameraData();
        if (rendererIndex >= 0) camData.SetRenderer(rendererIndex);
        log.AppendLine("camera renderer index " + rendererIndex);

        // lights
        var globalGo = new GameObject("Global Light 2D");
        var global = globalGo.AddComponent<Light2D>();
        global.lightType = Light2D.LightType.Global;
        global.color = Color.white;
        global.intensity = 0.35f;
        AllSortingLayers(global);
        var spotGo = new GameObject("Spot Light 2D");
        spotGo.transform.position = new Vector3(4.5f, 2.5f, 0);
        spotGo.transform.rotation = Quaternion.Euler(0, 0, 180);
        var spot = spotGo.AddComponent<Light2D>();
        spot.lightType = Light2D.LightType.Point;
        spot.color = new Color(1f, 0.92f, 0.75f);
        spot.intensity = 0.6f;
        spot.pointLightInnerRadius = 1f;
        spot.pointLightOuterRadius = 6.5f;
        spot.pointLightInnerAngle = 40f;
        spot.pointLightOuterAngle = 80f;
        AllSortingLayers(spot);

        // visible level: SpriteRenderer, Point (the ground sprite's import)
        var level = new GameObject("Level");
        MakeBlock("Ground", level.transform, ground, lit, new Vector2(0f, -3.75f), new Vector2(15f, 1.5f));
        MakeBlock("Platform", level.transform, ground, lit, new Vector2(2f, -1.875f), new Vector2(4f, 0.25f));

        // collision: Tilemap with its renderer off (order 196)
        var gridGo = new GameObject("CollisionGrid");
        var grid = gridGo.AddComponent<Grid>();
        grid.cellSize = new Vector3(0.25f, 0.25f, 0f);
        var tmGo = new GameObject("CollisionTilemap");
        tmGo.transform.SetParent(gridGo.transform, false);
        var tm = tmGo.AddComponent<Tilemap>();
        var tr = tmGo.AddComponent<TilemapRenderer>();
        tr.enabled = false;
        var tc = tmGo.AddComponent<TilemapCollider2D>();
        var rb = tmGo.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var comp = tmGo.AddComponent<CompositeCollider2D>();
        comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
        tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        for (int x = -30; x <= 29; x++) for (int y = -18; y <= -13; y++) tm.SetTile(new Vector3Int(x, y, 0), tile);
        for (int x = 0; x <= 15; x++) tm.SetTile(new Vector3Int(x, -8, 0), tile);
        log.AppendLine("after SetTile: HasTile(0,-13) " + tm.HasTile(new Vector3Int(0, -13, 0)) + " HasTile(0,-8) " + tm.HasTile(new Vector3Int(0, -8, 0)) + " count " + tm.GetUsedTilesCount());
        tm.RefreshAllTiles();
        tc.ProcessTilemapChanges();
        comp.GenerateGeometry();
        Physics2D.SyncTransforms();
        log.AppendLine("collision tiles " + tm.GetUsedTilesCount() + " cells bounds " + tm.cellBounds + " composite paths " + comp.pathCount + " bounds " + comp.bounds);
        log.AppendLine("overlap ground (0,-3.1) " + (Physics2D.OverlapPoint(new Vector2(0, -3.1f)) != null)
            + " platform (2,-1.8) " + (Physics2D.OverlapPoint(new Vector2(2, -1.8f)) != null)
            + " under platform (2,-2.5) " + (Physics2D.OverlapPoint(new Vector2(2, -2.5f)) != null)
            + " above ground (0,-2.9) " + (Physics2D.OverlapPoint(new Vector2(0, -2.9f)) != null));

        // target
        var targetGo = new GameObject("Target");
        targetGo.transform.position = new Vector3(6f, -2.375f, 0);
        var tsr = targetGo.AddComponent<SpriteRenderer>();
        tsr.sprite = ground;
        tsr.sharedMaterial = lit;
        tsr.drawMode = SpriteDrawMode.Tiled;
        tsr.size = new Vector2(0.75f, 1.25f);
        tsr.color = new Color32(220, 90, 90, 255);
        tsr.sortingOrder = 1;
        var target = targetGo.AddComponent<ChickxelTarget>();
        target.SetRenderer(tsr);

        // player
        var player = new GameObject("Player");
        player.transform.position = new Vector3(-5f, -3f, 0);
        var prb = player.AddComponent<Rigidbody2D>();
        prb.interpolation = RigidbodyInterpolation2D.Interpolate;
        prb.constraints = RigidbodyConstraints2D.FreezeRotation;
        prb.gravityScale = 3f;
        prb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var cap = player.AddComponent<CapsuleCollider2D>();
        cap.direction = CapsuleDirection2D.Vertical;
        cap.size = new Vector2(0.5f, 0.8f);
        cap.offset = new Vector2(0f, 0.4f);
        var visual = new GameObject("Visual");
        visual.transform.SetParent(player.transform, false);
        var vsr = visual.AddComponent<SpriteRenderer>();
        vsr.sprite = idle0;
        vsr.sharedMaterial = lit;
        vsr.sortingOrder = 2;
        var animator = visual.AddComponent<Animator>();
        animator.runtimeAnimatorController = anim;
        var ctl = player.AddComponent<ChickxelHeroController>();
        ctl.ResetInputDefaults();
        ctl.SetParts(vsr, animator);
        EditorUtility.SetDirty(ctl);

        Flush(log, "scene built");
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.ImportAsset(ScenePath);
        log.AppendLine("scene save " + saved + " path " + ScenePath + " guid " + AssetDatabase.AssetPathToGUID(ScenePath));
        Changed.Add(ScenePath);
        foreach (var go in scene.GetRootGameObjects()) ListObj(go.transform, 0, log);
        log.AppendLine("script ChickxelHeroController guid " + AssetDatabase.AssetPathToGUID("Assets/Scripts/Samples/ChickxelHero/ChickxelHeroController.cs")
            + " ChickxelTarget guid " + AssetDatabase.AssetPathToGUID("Assets/Scripts/Samples/ChickxelHero/ChickxelTarget.cs"));
        var lines = File.ReadAllLines(Path.Combine(Root, ScenePath));
        log.AppendLine("scene text: lines " + lines.Length + ", PixelPerfect " + lines.Any(l => l.Contains("PixelPerfect"))
            + ", " + string.Join(",", lines.Where(l => l.Contains("m_RendererIndex")).Select(l => l.Trim()))
            + ", <Keyboard>/a " + lines.Any(l => l.Contains("<Keyboard>/a")) + ", <Keyboard>/j " + lines.Any(l => l.Contains("<Keyboard>/j")));
        Flush(log, "saved");

        CopyBack(log);
    }

    static void AllSortingLayers(Light2D light)
    {
        var so = new SerializedObject(light);
        var p = so.FindProperty("m_ApplyToSortingLayers");
        if (p == null || !p.isArray) return;
        var layers = SortingLayer.layers;
        p.arraySize = layers.Length;
        for (int i = 0; i < layers.Length; i++) p.GetArrayElementAtIndex(i).intValue = layers[i].id;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void MakeBlock(string name, Transform parent, Sprite sprite, Material mat, Vector2 center, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = mat;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = size;
    }

    static Sprite MakeGroundSprite(StringBuilder log)
    {
        var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        var grass = new Color32(86, 170, 64, 255);
        var grassDark = new Color32(52, 120, 44, 255);
        var dirt = new Color32(122, 82, 48, 255);
        var dirtDark = new Color32(96, 62, 36, 255);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                Color32 c = y >= 28 ? grass : y == 27 ? grassDark : dirt;
                if (y < 26 && ((x * 7 + y * 13) % 23 == 0)) c = dirtDark;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        File.WriteAllBytes(Path.Combine(Root, GroundPng), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(GroundPng, ImportAssetOptions.ForceSynchronousImport);
        var ti = (TextureImporter)AssetImporter.GetAtPath(GroundPng);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 32;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Repeat;
        var st = new TextureImporterSettings();
        ti.ReadTextureSettings(st);
        st.spriteMeshType = SpriteMeshType.FullRect;
        st.spriteAlignment = (int)SpriteAlignment.Center;
        ti.SetTextureSettings(st);
        ti.SaveAndReimport();
        Changed.Add(GroundPng);
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(GroundPng);
        log.AppendLine("ground " + GroundPng + " guid " + AssetDatabase.AssetPathToGUID(GroundPng) + " sprite " + (s != null) + " filter " + ti.filterMode + " ppu " + ti.spritePixelsPerUnit);
        return s;
    }

    // Uses the 2D renderer data develop has, else makes Assets/Settings/Renderer2D.asset; appends it at the end of each
    // URP asset's renderer list that lacks it, leaving the default index as it is. Returns its index in the current URP asset.
    static int SetUpRenderer2D(StringBuilder log)
    {
        var wrong = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(Renderer2DPath);
        log.AppendLine("left from run a at " + Renderer2DPath + ": " + (wrong != null ? wrong.GetType().Name : "none"));
        if (wrong != null && !(wrong is Renderer2DData))
        {
            foreach (var path in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                var so = new SerializedObject(asset);
                var list = so.FindProperty("m_RendererDataList");
                var kept = new List<UnityEngine.Object>();
                for (int i = 0; i < list.arraySize; i++)
                {
                    var o = list.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (o == wrong || (i > 0 && o == null)) continue;
                    kept.Add(o);
                }
                int was = list.arraySize;
                list.arraySize = kept.Count;
                for (int i = 0; i < kept.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = kept[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
                log.AppendLine("cleaned " + path + " renderers " + was + " -> " + kept.Count);
            }
            log.AppendLine("deleted wrong " + Renderer2DPath + " " + AssetDatabase.DeleteAsset(Renderer2DPath));
        }
        var existing = AssetDatabase.FindAssets("t:Renderer2DData", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        log.AppendLine("2D renderer data on develop: " + (existing.Length == 0 ? "none" : string.Join(", ", existing)));
        ScriptableRendererData data = null;
        if (existing.Length > 0)
        {
            data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(existing[0]);
        }
        else
        {
            EnsureFolder("Assets/Settings");
            try
            {
                var m = typeof(UniversalRenderPipelineAsset).GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                    .FirstOrDefault(x => x.Name == "CreateRendererData_gives_UniversalRendererData" && x.GetParameters().Length == 1 && x.GetParameters()[0].ParameterType.IsEnum);
                if (m != null)
                {
                    var et = m.GetParameters()[0].ParameterType;
                    var name = Enum.GetNames(et).FirstOrDefault(n => n.Contains("2D"));
                    if (name != null) data = m.Invoke(null, new[] { Enum.Parse(et, name) }) as ScriptableRendererData;
                    log.AppendLine("CreateRendererData(" + name + ") " + (data != null ? data.GetType().Name : "null"));
                }
                else log.AppendLine("CreateRendererData not found");
            }
            catch (Exception e) { log.AppendLine("CreateRendererData failed " + e.Message); }
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<Renderer2DData>();
                var so = new SerializedObject(data);
                var pp = so.FindProperty("m_PostProcessData");
                var ppd = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                if (pp != null && ppd != null) { pp.objectReferenceValue = ppd; so.ApplyModifiedPropertiesWithoutUndo(); }
                log.AppendLine("fallback CreateInstance<Renderer2DData>, post process data " + (pp != null && ppd != null));
            }
            AssetDatabase.CreateAsset(data, Renderer2DPath);
            AssetDatabase.SaveAssets();
            Changed.Add(Renderer2DPath);
            log.AppendLine("made " + Renderer2DPath + " guid " + AssetDatabase.AssetPathToGUID(Renderer2DPath) + " type " + data.GetType().FullName);
        }

        var current = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        log.AppendLine("current URP asset " + (current != null ? AssetDatabase.GetAssetPath(current) : "none"));
        int currentIndex = -1;
        foreach (var path in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            var so = new SerializedObject(asset);
            var list = so.FindProperty("m_RendererDataList");
            var def = so.FindProperty("m_DefaultRendererIndex");
            int index = -1;
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == data) index = i;
            int before = list.arraySize;
            if (index < 0)
            {
                list.arraySize = before + 1;
                list.GetArrayElementAtIndex(before).objectReferenceValue = data;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
                index = before;
                Changed.Add(path);
            }
            log.AppendLine("URP asset " + path + " renderers before " + before + " now " + list.arraySize + ", 2D at " + index + ", default index " + (def != null ? def.intValue.ToString() : "?"));
            if (asset == current) currentIndex = index;
        }
        return currentIndex;
    }

    static void ListObj(Transform t, int depth, StringBuilder log)
    {
        var comps = t.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name);
        var sr = t.GetComponent<SpriteRenderer>();
        var srText = sr != null ? " sprite " + (sr.sprite != null ? sr.sprite.name : "NONE") + " mat " + (sr.sharedMaterial != null ? sr.sharedMaterial.name : "NONE") + " size " + sr.size + " draw " + sr.drawMode : "";
        log.AppendLine("obj " + new string(' ', depth * 2) + t.name + " pos " + t.position + " [" + string.Join(", ", comps) + "]" + srText);
        foreach (Transform c in t) ListObj(c, depth + 1, log);
    }

    static void CopyBack(StringBuilder log)
    {
        var files = new List<string>();
        foreach (var a in Changed.Distinct()) { files.Add(a); files.Add(a + ".meta"); }
        foreach (var dir in new[] { "Assets/Scenes", "Assets/Scenes/Samples", "Assets/Art", "Assets/Art/Samples", ArtDir, "Assets/Settings",
                     "Assets/Scripts", "Assets/Scripts/Samples", "Assets/Scripts/Samples/ChickxelHero" })
            if (!File.Exists(Path.Combine(Mine, dir + ".meta")) && File.Exists(Path.Combine(Root, dir + ".meta"))) files.Add(dir + ".meta");
        foreach (var f in files)
        {
            var src = Path.Combine(Root, f);
            var dst = Path.Combine(Mine, f);
            if (!File.Exists(src)) { log.AppendLine("copy skip missing " + f); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.Copy(src, dst, true);
            log.AppendLine("copied " + f + " (" + new FileInfo(dst).Length + " bytes) same " + File.ReadAllBytes(src).SequenceEqual(File.ReadAllBytes(dst)));
        }
        Flush(log, "copied");
    }
}
