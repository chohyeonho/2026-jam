// temp: 주문 166 2단계 횡스크롤 샘플 씬을 만드는 일회용 편집기 스크립트. 끝에 지운다.
using System;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
static class Temp166Scene
{
    const string Clone = "C:/Users/robor/Documents/GitHub/DJ/tmp/clones/Game-Side-Mobile";
    const string Mine = "C:/Users/robor/orca/workspaces/before-2026-jam/consumer-worker-183327-7";
    const string Report = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/166c_scene.txt";
    const string ScenePath = "Assets/Scenes/Samples/SideScroll.unity";
    const string TilePath = "Assets/Art/Samples/SideScroll/GroundTile.asset";
    const int GroundLayer = 3;
    static readonly StringBuilder sb = new StringBuilder();
    static string root;

    // 땅 조각: x, y(아래 왼쪽 칸), 너비, 높이. 칸 하나가 1유닛이다.
    static readonly int[][] Spans =
    {
        new[] { -20, -5, 41, 1 },  // 바닥
        new[] { -21, -5, 1, 14 },  // 왼쪽 끝 벽
        new[] { 21, -5, 1, 14 },   // 오른쪽 끝 벽
        new[] { -6, -2, 4, 1 },    // 발판
        new[] { 0, 0, 3, 1 },      // 발판
        new[] { 8, -4, 1, 7 },     // 벽 점프용 벽
        new[] { 12, -4, 1, 7 },    // 벽 점프용 벽
    };

    static Temp166Scene() { EditorApplication.delayCall += Run; }

    static void CopyBack(string rel)
    {
        foreach (var f in new[] { rel, rel + ".meta" })
        {
            string src = root + "/" + f, dst = Mine + "/" + f;
            if (!File.Exists(src)) { sb.AppendLine("missing " + f); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.Copy(src, dst, true); sb.AppendLine("copied " + f);
        }
        string dir = Path.GetDirectoryName(rel).Replace('\\', '/');
        while (dir.Length > "Assets".Length)
        {
            string src = root + "/" + dir + ".meta", dst = Mine + "/" + dir + ".meta";
            if (File.Exists(src) && !File.Exists(dst)) { File.Copy(src, dst); sb.AppendLine("copied " + dir + ".meta"); }
            dir = Path.GetDirectoryName(dir).Replace('\\', '/');
        }
        sb.AppendLine("guid " + rel + " " + AssetDatabase.AssetPathToGUID(rel));
    }

    static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { sb.AppendLine("no field " + field); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        sb.AppendLine("set " + field + " = " + (value != null ? value.name : "null"));
    }

    static float CloneOrthoSize()
    {
        var f = Directory.GetFiles(Clone + "/Assets", "Main Camera.prefab", SearchOption.AllDirectories).FirstOrDefault();
        if (f == null) { sb.AppendLine("no Main Camera.prefab in clone"); return 5f; }
        var lines = File.ReadAllLines(f);
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim().StartsWith("orthographic:")) sb.AppendLine("clone " + f + ":" + (i + 1) + " " + lines[i].Trim());
            if (lines[i].Trim().StartsWith("orthographic size:"))
            {
                sb.AppendLine("clone " + f + ":" + (i + 1) + " " + lines[i].Trim());
                return float.Parse(lines[i].Trim().Substring("orthographic size:".Length).Trim(), System.Globalization.CultureInfo.InvariantCulture);
            }
        }
        return 5f;
    }

    static void Run()
    {
        root = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');
        try
        {
            if (File.Exists(Report) && File.ReadAllText(Report).Contains("run 3")) { sb.AppendLine("run 3 done already, nothing made"); return; }
            sb.AppendLine("run 3");
            Make();
        }
        catch (Exception e) { sb.AppendLine("error " + e); }
        File.WriteAllText(Report, sb.ToString());
    }

    static void Make()
    {
        // 새 씬을 먼저 연다. Single로 열면 앞서 읽은 에셋이 내려가므로 에셋은 그 뒤에 읽는다.
        // 같은 경로의 씬이 열려 있으면 그 위에 저장할 수 없으므로 빈 씬 하나만 남기고 닫는다.
        bool pathOpen = false;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var open = SceneManager.GetSceneAt(i);
            sb.AppendLine("open scene " + i + " '" + open.path + "' loaded " + open.isLoaded);
            if (open.path == ScenePath) pathOpen = true;
        }
        var before = SceneManager.GetActiveScene();
        Scene scene;
        if (pathOpen) { scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); sb.AppendLine("scene path was open, new scene single"); }
        else try { scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); sb.AppendLine("new scene additive"); }
        catch (Exception e) { sb.AppendLine("additive failed " + e.Message); scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        SceneManager.SetActiveScene(scene);

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Samples/SideScroll/PlayerPlaceholder.png");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab");
        var move = AssetDatabase.LoadAssetAtPath<PlayerMoveSettings>("Assets/ScriptableObjects/Player/PlayerMoveSettings.asset");
        var health = AssetDatabase.LoadAssetAtPath<PlayerHealthSettings>("Assets/ScriptableObjects/Player/PlayerHealthSettings.asset");
        sb.AppendLine("loaded sprite " + (sprite != null) + " prefab " + (prefab != null) + " move " + (move != null) + " health " + (health != null));

        var tile = AssetDatabase.LoadAssetAtPath<Tile>(TilePath);
        if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, TilePath); }
        tile.sprite = sprite; tile.colliderType = Tile.ColliderType.Grid;
        EditorUtility.SetDirty(tile);
        sb.AppendLine("tile " + (tile != null) + " sprite " + (tile.sprite != null));

        // 숨긴 충돌 Tilemap
        var grid = new GameObject("Grid");
        grid.AddComponent<Grid>().cellSize = new Vector3(1, 1, 0);
        var coll = new GameObject("GroundCollision");
        coll.layer = GroundLayer;
        coll.transform.SetParent(grid.transform, false);
        var tm = coll.AddComponent<Tilemap>();
        var tr = coll.AddComponent<TilemapRenderer>(); tr.enabled = false;
        var rb = coll.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Static;
        var tc = coll.AddComponent<TilemapCollider2D>(); tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        var cc = coll.AddComponent<CompositeCollider2D>(); cc.geometryType = CompositeCollider2D.GeometryType.Polygons;

        // 보이는 스프라이트 땅
        var view = new GameObject("GroundView");
        int n = 0;
        foreach (var s in Spans)
        {
            for (int x = s[0]; x < s[0] + s[2]; x++)
                for (int y = s[1]; y < s[1] + s[3]; y++)
                    tm.SetTile(new Vector3Int(x, y, 0), tile);
            var g = new GameObject("Ground" + (n++));
            g.transform.SetParent(view.transform, false);
            g.transform.position = new Vector3(s[0] + s[2] / 2f, s[1] + s[3] / 2f, 0);
            g.transform.localScale = new Vector3(s[2], s[3], 1);
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = sprite; r.color = new Color(0.35f, 0.3f, 0.28f, 1f);
        }
        tc.ProcessTilemapChanges();
        cc.GenerateGeometry();
        sb.AppendLine("tiles " + tm.GetUsedTilesCount() + " paths " + cc.pathCount);

        // 플레이어(원본 Lv3.unity:411-422의 위치)
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        player.transform.position = new Vector3(-13.39f, -2.52f, 0f);
        var keyType = Type.GetType("PlayerKeyboardInput, Assembly-CSharp");
        sb.AppendLine("keyboard type " + (keyType != null ? keyType.BaseType.Name : "none") + " on prefab " + (keyType != null && typeof(Component).IsAssignableFrom(keyType) && player.GetComponent(keyType) != null));

        // 카메라(docs/samples.md 카메라 표)
        float ortho = CloneOrthoSize();
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0, 0, -10);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = ortho;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.1f, 0.12f, 0.16f, 1f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CinemachineBrain>();
        var vcGo = new GameObject("CinemachineCamera");
        var vc = vcGo.AddComponent<CinemachineCamera>();
        var lens = vc.Lens; lens.OrthographicSize = ortho; vc.Lens = lens;
        vc.Follow = player.transform;
        var pc = vcGo.AddComponent<CinemachinePositionComposer>();
        pc.CameraDistance = 10f;
        pc.TargetOffset = new Vector3(0, -0.5f, 0);
        pc.Damping = new Vector3(0.58f, 0.58f, pc.Damping.z);
        pc.Lookahead.Enabled = false;
        sb.AppendLine("ortho " + ortho + " damping " + pc.Damping + " offset " + pc.TargetOffset);

        // 부트스트랩
        var boot = new GameObject("SideScrollBootstrap").AddComponent<SideScrollBootstrap>();
        Set(boot, "player", player.GetComponent<PlayerMovement>());
        Set(boot, "playerHealth", player.GetComponent<PlayerHealthManager>());
        Set(boot, "followCamera", vc);
        Set(boot, "moveSettings", move);
        Set(boot, "healthSettings", health);

        sb.AppendLine("pixel perfect " + scene.GetRootGameObjects().Any(o => o.GetComponentsInChildren<Component>(true).Any(c => c != null && c.GetType().Name.Contains("PixelPerfect"))));
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        sb.AppendLine("saved " + saved);
        AssetDatabase.SaveAssets();
        if (before.IsValid() && before.isLoaded && before != scene) { SceneManager.SetActiveScene(before); EditorSceneManager.CloseScene(scene, true); }

        CopyBack(TilePath);
        CopyBack(ScenePath);
    }
}
