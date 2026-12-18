// temp: order 216 2단계. 작업 가지 t216b에만 커밋하고, 끝나면 DJ/tmp/orders/nst-3f57ea23d5a1/216_temp/ 로 옮긴다.
// 바탕: DJ/tmp/orders/nst-3f57ea23d5a1/189_temp3/Temp189fScene.cs (order 189의 임시 스크립트)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BeforeJam.Flow;
using BeforeJam.VN;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Yarn.Unity;

[InitializeOnLoad]
static class Make216b
{
    const string Mine = "C:/Users/robor/orca/workspaces/before-2026-jam/consumer-worker-205045-44";
    const string Out = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/216b_make.txt";
    const string Marker = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/216b.marker";
    const string SettingsPath = "Assets/ScriptableObjects/Flow/BattleFlowSettings.asset";
    const string VnPath = "Assets/Scenes/VN/VNMain.unity";
    const string StubPath = "Assets/Scenes/VN/BattleStub.unity";
    const string ProjectPath = "Assets/Dialogue/VNMain.yarnproject";
    const string PrefabGuid = "52571f68872914e24837210513edea1d";

    static readonly StringBuilder Sb = new StringBuilder();
    static readonly List<string> Errors = new List<string>();
    static readonly List<string> Wired = new List<string>();
    static readonly List<string> Empty = new List<string>();
    static bool started;

    static Make216b()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.delayCall += Try;
        EditorApplication.update += FirstTick;
    }

    static void FirstTick()
    {
        EditorApplication.update -= FirstTick;
        Try();
    }

    static void Try()
    {
        if (started || File.Exists(Marker)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Try;
            return;
        }
        started = true;
        File.WriteAllText(Marker, DateTime.Now.ToString("o"));
        Application.logMessageReceived += OnLog;
        try { Build(); }
        catch (Exception e) { L("예외: " + e); }
        finally
        {
            Application.logMessageReceived -= OnLog;
            L("이은 칸: " + string.Join(" / ", Wired));
            L("빈 칸: " + (Empty.Count == 0 ? "없음" : string.Join(" / ", Empty)));
            L("오류 기록 " + Errors.Count + "개" + (Errors.Count > 0 ? ": " + string.Join(" | ", Errors) : ""));
            L("끝");
        }
    }

    static void L(string s) { Sb.AppendLine(DateTime.Now.ToString("HH:mm:ss") + " " + s); File.WriteAllText(Out, Sb.ToString()); }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception) Errors.Add(msg);
    }

    static string Root { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); } }

    static void Back(string rel, bool onlyIfMissing)
    {
        string src = Path.Combine(Root, rel);
        string dst = Mine + "/" + rel;
        if (!File.Exists(src)) { L("되돌림 없음: " + rel); return; }
        if (onlyIfMissing && File.Exists(dst)) { L("되돌림 건너뜀(이미 있음): " + rel); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(dst));
        File.Copy(src, dst, true);
        L("되돌림: " + rel);
    }

    static void BackMetas(string dirRel)
    {
        string dir = Path.Combine(Root, dirRel);
        if (!Directory.Exists(dir)) { L("폴더 없음: " + dirRel); return; }
        foreach (var f in Directory.GetFiles(dir, "*.meta", SearchOption.AllDirectories))
        {
            string rel = f.Substring(Root.Length + 1).Replace('\\', '/');
            Back(rel, false);
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        L("폴더 만듦: " + path);
    }

    static void Ref(UnityEngine.Object target, string prop, UnityEngine.Object value)
    {
        string key = target.GetType().Name + "." + prop;
        var so = new SerializedObject(target);
        var p = so.FindProperty(prop);
        if (p == null) { L("칸 없음: " + key); Empty.Add(key + "(칸 없음)"); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (value != null) Wired.Add(key + " = " + value.name + " (" + value.GetType().Name + ")");
        else Empty.Add(key);
    }

    static void RefArray(UnityEngine.Object target, string prop, UnityEngine.Object[] values)
    {
        string key = target.GetType().Name + "." + prop;
        var so = new SerializedObject(target);
        var p = so.FindProperty(prop);
        if (p == null || !p.isArray) { L("칸 없음: " + key); Empty.Add(key + "(칸 없음)"); return; }
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        Wired.Add(key + " = [" + string.Join(", ", values.Select(v => v != null ? v.name : "null")) + "]");
    }

    static void Str(UnityEngine.Object target, string prop, string value)
    {
        string key = target.GetType().Name + "." + prop;
        var so = new SerializedObject(target);
        var p = so.FindProperty(prop);
        if (p == null) { L("칸 없음: " + key); Empty.Add(key + "(칸 없음)"); return; }
        p.stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        Wired.Add(key + " = " + value);
    }

    static void Bool(UnityEngine.Object target, string prop, bool value)
    {
        string key = target.GetType().Name + "." + prop;
        var so = new SerializedObject(target);
        var p = so.FindProperty(prop);
        if (p == null) { L("칸 없음: " + key); Empty.Add(key + "(칸 없음)"); return; }
        p.boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        Wired.Add(key + " = " + value);
    }

    static T Obj<T>(SerializedObject so, string prop) where T : UnityEngine.Object
    {
        var p = so.FindProperty(prop);
        return p == null ? null : p.objectReferenceValue as T;
    }

    static string PathOf(Transform t) { return t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name; }

    static void Record(UnityEngine.Object o)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        EditorUtility.SetDirty(o);
    }

    static TMP_FontAsset FindFont(params string[] keys)
    {
        var paths = AssetDatabase.FindAssets("t:TMP_FontAsset").Select(AssetDatabase.GUIDToAssetPath).Where(p => p.StartsWith("Assets/Art/Core/Fonts/")).ToList();
        foreach (var k in keys)
        {
            var hit = paths.FirstOrDefault(p => Path.GetFileName(p).IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0);
            if (hit != null) { L("글꼴 " + k + ": " + hit + " " + AssetDatabase.AssetPathToGUID(hit)); return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(hit); }
        }
        L("글꼴 못 찾음: " + string.Join(",", keys) + " / 있는 것: " + string.Join(", ", paths));
        return null;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    static Canvas NewCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        return c;
    }

    static Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var im = go.GetComponent<Image>();
        im.color = color;
        return im;
    }

    static TextMeshProUGUI NewText(string name, Transform parent, string text, TMP_FontAsset font, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) { t.font = font; t.fontSharedMaterial = font.material; }
        t.text = text;
        t.fontSize = size;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        return t;
    }

    static Button NewButton(string name, Transform parent, string text, TMP_FontAsset font, Vector2 pos)
    {
        var im = NewImage(name, parent, new Color(0.25f, 0.25f, 0.32f, 1f));
        im.rectTransform.sizeDelta = new Vector2(360, 96);
        im.rectTransform.anchoredPosition = pos;
        var b = im.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        var t = NewText("Text", im.transform, text, font, 44);
        Stretch(t.rectTransform);
        return b;
    }

    static void Build()
    {
        L("시작, 확인 worktree " + Root);
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty)
        {
            L("열린 씬이 dirty: " + active.path + ", 저장하지 않고 버린다");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        EnsureFolder("Assets/ScriptableObjects/Flow");
        EnsureFolder("Assets/Scenes/VN");

        var settings = AssetDatabase.LoadAssetAtPath<BattleFlowSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<BattleFlowSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            L("값 에셋 만듦(기본값): " + SettingsPath);
        }
        else L("값 에셋 이미 있음: " + SettingsPath);

        BuildVn();
        BuildStub();
        BuildList();
        AssetDatabase.SaveAssets();

        L("만든 파일과 GUID:");
        foreach (var p in new[] { SettingsPath, VnPath, StubPath, "Assets/Scenes/VN", "Assets/ScriptableObjects/Flow" })
            L("  " + p + " " + AssetDatabase.AssetPathToGUID(p));
        L("쓰는 파일의 GUID:");
        foreach (var p in new[] { ProjectPath, "Assets/Dialogue/VNMain.yarn", "Assets/Scripts/Flow/BattleCommand.cs", "Assets/Scripts/Flow/BattleStub.cs", "Assets/Scripts/Flow/BattleFlowSettings.cs", "Assets/Scripts/Flow/BattleFlow.cs", "Assets/Scripts/VN/VisualNovelStage.cs" })
            L("  " + p + " " + AssetDatabase.AssetPathToGUID(p));

        Back(SettingsPath, false); Back(SettingsPath + ".meta", false);
        Back(VnPath, false); Back(VnPath + ".meta", false);
        Back(StubPath, false); Back(StubPath + ".meta", false);
        Back("Assets/Scenes/VN.meta", false);
        Back("Assets/ScriptableObjects/Flow.meta", false);
        Back("Assets/Scenes.meta", true);
        Back("Assets/ScriptableObjects.meta", true);
        Back("Assets/Scripts.meta", true);
        Back("Assets/Scripts/Flow.meta", false); BackMetas("Assets/Scripts/Flow");
        Back("Assets/Scripts/VN.meta", false); BackMetas("Assets/Scripts/VN");
        Back("Assets/Dialogue.meta", false); BackMetas("Assets/Dialogue");
        Back("ProjectSettings/EditorBuildSettings.asset", false);
    }

    static void BuildVn()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // 씬을 Single로 열면 쓰지 않는 에셋이 내려가므로 여기서 읽는다
        var settings = AssetDatabase.LoadAssetAtPath<BattleFlowSettings>(SettingsPath);
        var project = AssetDatabase.LoadMainAssetAtPath(ProjectPath) as YarnProject;
        L("yarnproject 주 에셋: " + (project != null) + (project != null ? ", 노드: " + string.Join(",", project.NodeNames) : ""));
        var body = FindFont("Galmuri11 Raster", "Galmuri11");
        var label = FindFont("NeoDunggeunmo Raster", "NeoDunggeunmo", "Neo둥근모", "DungGeunMo");

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.4f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGo.transform.position = new Vector3(0, 0, -10);
        camGo.AddComponent<AudioListener>();

        var stage = NewCanvas("VN Canvas", -1);
        var bg = NewImage("Background", stage.transform, Color.white);
        Stretch(bg.rectTransform);
        bg.enabled = false;
        var por = NewImage("Portrait", stage.transform, Color.white);
        var pr = por.rectTransform;
        pr.anchorMin = new Vector2(0.5f, 0); pr.anchorMax = new Vector2(0.5f, 1); pr.pivot = new Vector2(0.5f, 0);
        pr.sizeDelta = new Vector2(720, 0); pr.anchoredPosition = Vector2.zero;
        por.preserveAspect = true;
        por.enabled = false;

        new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        L("EventSystem: InputSystemUIInputModule");

        string prefabPath = AssetDatabase.GUIDToAssetPath(PrefabGuid);
        if (string.IsNullOrEmpty(prefabPath) || !prefabPath.StartsWith("Packages/dev.yarnspinner.unity"))
            prefabPath = AssetDatabase.FindAssets("Dialogue t:Prefab").Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.StartsWith("Packages/dev.yarnspinner.unity") && Path.GetFileNameWithoutExtension(p) == "Dialogue System");
        var prefab = string.IsNullOrEmpty(prefabPath) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        L("찾은 프리팹: " + (prefab != null ? prefabPath + " " + AssetDatabase.AssetPathToGUID(prefabPath) : "없음"));

        GameObject ds;
        DialogueRunner runner;
        if (prefab != null)
        {
            ds = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            L("프리팹 안 부품: " + string.Join(", ", ds.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m != null).Select(m => m.GetType().Name).Distinct()));
            foreach (var es in ds.GetComponentsInChildren<EventSystem>(true))
            {
                if (es.gameObject != ds)
                {
                    es.gameObject.SetActive(false);
                    Record(es.gameObject);
                }
                else
                {
                    es.enabled = false; Record(es);
                    foreach (var m in es.GetComponents<BaseInputModule>()) { m.enabled = false; Record(m); }
                }
                L("프리팹의 EventSystem 끔(씬의 것을 쓴다): " + PathOf(es.transform));
            }
            runner = ds.GetComponentInChildren<DialogueRunner>(true);
        }
        else
        {
            ds = new GameObject("Dialogue System");
            runner = ds.AddComponent<DialogueRunner>();
            var store = ds.AddComponent<InMemoryVariableStorage>();
            var dcv = NewCanvas("Dialogue Canvas", 0);
            dcv.transform.SetParent(ds.transform, false);
            var lpGo = new GameObject("Line Presenter", typeof(RectTransform), typeof(CanvasGroup));
            lpGo.transform.SetParent(dcv.transform, false);
            var lpNew = lpGo.AddComponent<LinePresenter>();
            var lineT = NewText("Line Text", lpGo.transform, "", body, 40);
            var nameT = NewText("Name Text", lpGo.transform, "", label, 36);
            Ref(lpNew, "lineText", lineT);
            Ref(lpNew, "characterNameText", nameT);
            var opGo = new GameObject("Options Presenter", typeof(RectTransform), typeof(CanvasGroup));
            opGo.transform.SetParent(dcv.transform, false);
            var opNew = opGo.AddComponent<OptionsPresenter>();
            Ref(runner, "variableStorage", store);
            RefArray(runner, "dialoguePresenters", new UnityEngine.Object[] { lpNew, opNew });
            L("프리팹이 없어 DialogueRunner, InMemoryVariableStorage, LinePresenter, OptionsPresenter를 직접 둠");
        }

        Ref(runner, "yarnProject", project);
        Str(runner, "startNode", "Start");
        Bool(runner, "autoStart", true);

        var lp = ds.GetComponentInChildren<LinePresenter>(true);
        TMP_Text nameText = null;
        if (lp != null) nameText = Obj<TMP_Text>(new SerializedObject(lp), "characterNameText");
        var op = ds.GetComponentInChildren<OptionsPresenter>(true);
        L("LinePresenter " + (lp != null ? PathOf(lp.transform) : "없음") + ", 이름표 " + (nameText != null ? PathOf(nameText.transform) : "없음") + ", OptionsPresenter " + (op != null ? PathOf(op.transform) : "없음"));
        foreach (var t in ds.GetComponentsInChildren<TMP_Text>(true))
        {
            bool isLabel = t == nameText || (op != null && t.transform.IsChildOf(op.transform));
            var f = isLabel ? label : body;
            if (f == null) continue;
            t.font = f;
            t.fontSharedMaterial = f.material;
            Record(t);
            L("글꼴 덮어씀: " + PathOf(t.transform) + " -> " + f.name);
        }
        if (op != null)
        {
            var item = Obj<UnityEngine.Object>(new SerializedObject(op), "optionViewPrefab");
            string itemPath = item != null ? AssetDatabase.GetAssetPath(item) : "";
            L("선택지 단추 원본: " + (item != null ? itemPath + " " + item.name : "없음"));
            if (item != null && itemPath.StartsWith("Packages/"))
                Empty.Add("선택지 단추 글꼴: 실행 중 패키지 원본 " + itemPath + "에서 만들어져 씬 덮어쓰기가 닿지 않는다");
        }

        var bcGo = new GameObject("Battle Command");
        var bc = bcGo.AddComponent<BattleCommand>();
        Ref(bc, "runner", runner);
        Ref(bc, "settings", settings);
        var canvases = scene.GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<Canvas>(true))
            .Where(c => c.transform.parent == null || c.transform.parent.GetComponentInParent<Canvas>(true) == null)
            .ToArray();
        RefArray(bc, "vnCanvases", canvases);
        RefArray(bc, "vnCameras", new UnityEngine.Object[] { cam });

        var stGo = new GameObject("Visual Novel Stage");
        var st = stGo.AddComponent<VisualNovelStage>();
        Ref(st, "runner", runner);
        Ref(st, "background", bg);
        Ref(st, "portrait", por);
        Empty.Add("VisualNovelStage.face (얼굴 칸을 두지 않음)");
        Empty.Add("VisualNovelStage.backgrounds, portraits 목록 (그림 없음)");

        bool ok = EditorSceneManager.SaveScene(scene, VnPath);
        L("씬 저장 " + VnPath + ": " + ok);
    }

    static void BuildStub()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var body = FindFont("Galmuri11 Raster", "Galmuri11");
        var label = FindFont("NeoDunggeunmo Raster", "NeoDunggeunmo", "Neo둥근모", "DungGeunMo");

        var camGo = new GameObject("Battle Camera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.4f;
        cam.depth = 1;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.08f, 0.12f, 1f);
        camGo.transform.position = new Vector3(0, 0, -10);

        var cv = NewCanvas("Battle Canvas", 10);
        var t = NewText("Label", cv.transform, "전투 자리 (층 N)", body, 72);
        t.rectTransform.sizeDelta = new Vector2(1400, 200);
        t.rectTransform.anchoredPosition = new Vector2(0, 160);
        var win = NewButton("Win Button", cv.transform, "이기기", label, new Vector2(-240, -160));
        var lose = NewButton("Lose Button", cv.transform, "지기", label, new Vector2(240, -160));

        var stubGo = new GameObject("Battle Stub");
        var stub = stubGo.AddComponent<BattleStub>();
        Ref(stub, "label", t);
        Ref(stub, "winButton", win);
        Ref(stub, "loseButton", lose);

        bool ok = EditorSceneManager.SaveScene(scene, StubPath);
        L("씬 저장 " + StubPath + ": " + ok);
    }

    static void BuildList()
    {
        L("빌드 목록 전: " + string.Join(", ", EditorBuildSettings.scenes.Select(s => s.path)));
        var list = EditorBuildSettings.scenes.Where(s => s.path != VnPath && s.path != StubPath).ToList();
        list.Insert(0, new EditorBuildSettingsScene(VnPath, true));
        list.Insert(1, new EditorBuildSettingsScene(StubPath, true));
        EditorBuildSettings.scenes = list.ToArray();
        L("빌드 목록 뒤: " + string.Join(", ", EditorBuildSettings.scenes.Select(s => s.path + (s.enabled ? "" : "(꺼짐)"))));
    }
}
