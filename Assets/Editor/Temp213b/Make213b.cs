// 임시(order 213b): 털난 공 씬, 재질 셋, 값 에셋을 편집기에서 한 번 만들고 작업 worktree로 되돌린다.
// t213b 가지에만 있고 기능 가지에는 넣지 않는다. 표지 파일이 있으면 다시 돌지 않는다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BeforeJam.HairyBall;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
static class Make213b
{
    const string Mine = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-202941-38";
    const string OrderDir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
    const string MarkerPath = OrderDir + @"\213b_scene.marker";
    const string LogPath = OrderDir + @"\213b_make.txt";

    const string SettingsPath = "Assets/ScriptableObjects/HairyBall/HairyBallSettings.asset";
    const string HairPath = "Assets/Materials/HairyBall/Hair.mat";
    const string BodyPath = "Assets/Materials/HairyBall/Body.mat";
    const string MarkerMatPath = "Assets/Materials/HairyBall/Marker.mat";
    const string ScenePath = "Assets/Scenes/HairyBallSandbox.unity";

    static readonly StringBuilder log = new StringBuilder();
    static readonly List<string> made = new List<string>();
    static readonly List<string> madeFolders = new List<string>();
    static readonly List<string> linked = new List<string>();
    static readonly List<string> empty = new List<string>();

    const string DiagPath = OrderDir + @"\213b_diag.txt";
    static string lastWait = "";
    static bool exitAsked;

    static void Diag(string what)
    {
        try
        {
            File.AppendAllText(DiagPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + what
                + " playing=" + EditorApplication.isPlaying
                + " willChange=" + EditorApplication.isPlayingOrWillChangePlaymode
                + " paused=" + EditorApplication.isPaused
                + " compiling=" + EditorApplication.isCompiling
                + " updating=" + EditorApplication.isUpdating
                + " scene=" + SceneManager.GetActiveScene().path
                + " marker=" + File.Exists(MarkerPath) + Environment.NewLine);
        }
        catch (Exception e)
        {
            Debug.LogError("[213b] diag write failed: " + e.Message);
        }
    }

    static Make213b()
    {
        Diag("load");
        EditorApplication.delayCall += Run;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    static void OnPlayMode(PlayModeStateChange change)
    {
        Diag("playmode " + change);
        if (change == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        if (File.Exists(MarkerPath)) return;
        string wait = EditorApplication.isPlayingOrWillChangePlaymode ? "playmode"
            : EditorApplication.isCompiling ? "compiling"
            : EditorApplication.isUpdating ? "updating" : "";
        if (wait.Length > 0)
        {
            if (wait != lastWait) Diag("wait " + wait);
            lastWait = wait;
            // 확인 편집기가 앞 일에서 플레이 모드에 남아 있었다(213b_diag.txt). 지금은 이 차례이므로 플레이 모드를 끝내고,
            // 편집 모드로 돌아오면 playModeStateChanged나 다시 읽힌 정적 생성자가 Run을 부른다.
            if (wait == "playmode")
            {
                if (EditorApplication.isPlaying && !exitAsked)
                {
                    exitAsked = true;
                    Diag("exit playmode asked");
                    EditorApplication.ExitPlaymode();
                }
                return;
            }
            EditorApplication.delayCall += Run;
            return;
        }
        Diag("run");
        File.WriteAllText(MarkerPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        log.AppendLine("213b make, project " + ProjectRoot());
        try
        {
            Make();
            CopyBack();
        }
        catch (Exception e)
        {
            log.AppendLine("exception: " + e);
            Debug.LogException(e);
        }
        log.AppendLine();
        log.AppendLine("made:");
        foreach (var m in made) log.AppendLine("  " + m);
        log.AppendLine("made folders:");
        foreach (var m in madeFolders) log.AppendLine("  " + m);
        log.AppendLine("linked:");
        foreach (var m in linked) log.AppendLine("  " + m);
        log.AppendLine("empty:");
        if (empty.Count == 0) log.AppendLine("  (none)");
        foreach (var m in empty) log.AppendLine("  " + m);
        File.WriteAllText(LogPath, log.ToString());
        Debug.Log("[213b] make done");
    }

    static string ProjectRoot() => Path.GetDirectoryName(Application.dataPath);

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        madeFolders.Add(path);
    }

    static Shader FindShader(string name)
    {
        Shader s = Shader.Find(name);
        log.AppendLine("shader " + name + ": " + (s != null ? "found" : "NOT FOUND"));
        return s;
    }

    static Material MakeMaterial(string path, string shaderName, string fallback)
    {
        Shader shader = FindShader(shaderName);
        if (shader == null && fallback != null) shader = FindShader(fallback);
        if (shader == null)
        {
            empty.Add(path + " (no shader)");
            return null;
        }
        var mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, path);
        made.Add(path);
        return mat;
    }

    static void Link(UnityEngine.Object owner, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(owner);
        var p = so.FindProperty(field);
        string name = owner.GetType().Name + "." + field;
        if (p == null)
        {
            empty.Add(name + " (no such field)");
            return;
        }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (value == null) empty.Add(name);
        else linked.Add(name + " = " + value.name);
    }

    static void Make()
    {
        EnsureFolder("Assets/ScriptableObjects/HairyBall");
        EnsureFolder("Assets/Materials/HairyBall");
        EnsureFolder("Assets/Scenes");

        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        AssetDatabase.CreateAsset(settings, SettingsPath);
        made.Add(SettingsPath);

        Material hair = MakeMaterial(HairPath, "Universal Render Pipeline/Particles/Unlit", null);
        if (hair != null)
        {
            if (hair.HasProperty("_ColorMode")) hair.SetFloat("_ColorMode", 0f); // 정점 색을 곱한다
            if (hair.HasProperty("_Cull")) hair.SetFloat("_Cull", 0f); // 양면
            else log.AppendLine("Hair.mat: no _Cull property");
            if (hair.HasProperty("_BaseColor")) hair.SetColor("_BaseColor", Color.white);
            hair.doubleSidedGI = true;
            EditorUtility.SetDirty(hair);
        }
        Material body = MakeMaterial(BodyPath, "Universal Render Pipeline/Lit", null);
        if (body != null)
        {
            var brown = new Color(0.20f, 0.12f, 0.07f, 1f);
            if (body.HasProperty("_BaseColor")) body.SetColor("_BaseColor", brown);
            if (body.HasProperty("_Smoothness")) body.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(body);
        }
        Material marker = MakeMaterial(MarkerMatPath, "Universal Render Pipeline/Unlit", null);
        if (marker != null)
        {
            if (marker.HasProperty("_BaseColor")) marker.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(marker);
        }
        AssetDatabase.SaveAssets();

        Scene open = SceneManager.GetActiveScene();
        if (open.isDirty) log.AppendLine("open scene " + open.path + " was dirty, discarded unsaved");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 카메라
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = false;
        cam.fieldOfView = 40f;
        camGo.transform.position = new Vector3(0f, 0f, -4f);
        camGo.transform.LookAt(Vector3.zero);
        camGo.AddComponent<AudioListener>();
        var camData = cam.GetUniversalAdditionalCameraData();
        camData.SetRenderer(0);
        var orbit = camGo.AddComponent<OrbitCamera>();

        // 빛
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // 공
        var ball = new GameObject("Ball");
        ball.transform.position = Vector3.zero;
        var col = ball.AddComponent<SphereCollider>();
        col.radius = 1f;
        var field = ball.AddComponent<SphereField>();
        var hairRenderer = ball.AddComponent<HairRenderer>();
        var finder = ball.AddComponent<ZeroFinder>();
        var brush = ball.AddComponent<HairyBallBrush>();
        var boot = ball.AddComponent<HairyBallBootstrap>();

        var bodyGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bodyGo.name = "Body";
        bodyGo.transform.SetParent(ball.transform, false);
        bodyGo.transform.localScale = Vector3.one * 2f;
        var bodyCol = bodyGo.GetComponent<Collider>();
        if (bodyCol != null) UnityEngine.Object.DestroyImmediate(bodyCol);
        bodyGo.GetComponent<MeshRenderer>().sharedMaterial = body;

        // 화면 글
        var canvasGo = new GameObject("Canvas");
        canvasGo.layer = 5;
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        var hud = canvasGo.AddComponent<ZeroHud>();

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        log.AppendLine("default font: " + (font != null ? font.name : "NONE"));
        var label = MakeText(canvasGo.transform, "ZeroLabel", new Vector2(40f, -40f), new Vector2(1000f, 60f), 36f, font, ZeroHud.Format(0, 0));
        MakeText(canvasGo.transform, "ControlsLabel", new Vector2(40f, -100f), new Vector2(1400f, 40f), 24f, font, "왼쪽 끌기: 빗기 / 오른쪽 끌기: 돌기 / 휠: 가깝게");

        // 칸 잇기
        Link(orbit, "target", ball.transform);
        Link(hairRenderer, "hairMaterial", hair);
        Link(finder, "markerMaterial", marker);
        Link(brush, "field", field);
        Link(brush, "settings", settings);
        Link(brush, "sphereCollider", col);
        Link(brush, "viewCamera", cam);
        Link(boot, "settings", settings);
        Link(boot, "field", field);
        Link(boot, "hair", hairRenderer);
        Link(boot, "zeroFinder", finder);
        Link(boot, "brush", brush);
        Link(boot, "hud", hud);
        Link(boot, "sphereCollider", col);
        Link(boot, "viewCamera", cam);
        Link(hud, "label", label);
        Link(hud, "finder", finder);

        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        log.AppendLine("scene saved: " + saved);
        if (saved) made.Add(ScenePath);
        AssetDatabase.SaveAssets();

        foreach (var p in made) log.AppendLine("guid " + p + " " + AssetDatabase.AssetPathToGUID(p));
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, TMP_FontAsset font, string text)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.text = text;
        return tmp;
    }

    static void CopyBack()
    {
        string root = ProjectRoot();
        var files = new List<string>();
        foreach (var p in made) { files.Add(p); files.Add(p + ".meta"); }
        foreach (var f in madeFolders) files.Add(f + ".meta");
        foreach (var rel in files)
        {
            string from = Path.Combine(root, rel.Replace('/', '\\'));
            string to = Path.Combine(Mine, rel.Replace('/', '\\'));
            if (!File.Exists(from))
            {
                log.AppendLine("copy missing: " + from);
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            File.Copy(from, to, true);
            log.AppendLine("copied " + rel);
        }
    }
}
