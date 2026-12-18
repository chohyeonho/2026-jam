// temp: order 189. 커밋은 작업 가지 t189f에만, 끝나면 DJ/tmp/orders/nst-3f57ea23d5a1/189_temp3/ 으로 옮긴다.
// 바탕: DJ/tmp/orders/nst-3f57ea23d5a1/swept_left/consumer-worker-170955-43/Assets/Editor/BuildAliceScene.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Yarn.Unity;

static class Temp189fScene
{
    const string Mine = "C:/Users/robor/orca/workspaces/before-2026-jam/consumer-worker-193055-26";
    const string Out = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/189f_scene.txt";
    const string Marker = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/189f_scene.marker";
    const string ScenePath = "Assets/Scenes/Samples/VisualNovelAlice.unity";
    const string ProjectPath = "Assets/ScriptableObjects/Stage/Alice/Alice.yarnproject";
    const string AimPath = "Assets/ScriptableObjects/Stage/Alice/AliceClearingAim.asset";
    const string ArtDir = "Assets/Art/Stage/Alice/";
    static readonly StringBuilder Sb = new StringBuilder();
    static readonly List<string> Errors = new List<string>();

    static void L(string s) { Sb.AppendLine(DateTime.Now.ToString("HH:mm:ss") + " " + s); File.WriteAllText(Out, Sb.ToString()); }
    static Color C(string hex, float a = 1f) { ColorUtility.TryParseHtmlString(hex, out var c); c.a = a; return c; }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (File.Exists(Marker)) return;
        EditorApplication.delayCall += Run;
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception) Errors.Add(msg);
    }

    static void Run()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, DateTime.Now.ToString("o"));
        Application.logMessageReceived += OnLog;
        try { Build(); }
        catch (Exception e) { L("예외: " + e); }
        finally
        {
            Application.logMessageReceived -= OnLog;
            L("오류 기록 " + Errors.Count + "개" + (Errors.Count > 0 ? ": " + string.Join(" | ", Errors) : ""));
            L("끝");
        }
    }

    static void Back(string rel)
    {
        string src = Path.Combine(Application.dataPath, "..", rel);
        if (!File.Exists(src)) { L("되돌림 없음: " + rel); return; }
        string dst = Mine + "/" + rel;
        Directory.CreateDirectory(Path.GetDirectoryName(dst));
        File.Copy(src, dst, true);
        L("되돌림: " + rel);
    }

    static void Ref(UnityEngine.Object target, string prop, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(prop);
        if (p == null) { L("칸 없음: " + target.GetType().Name + "." + prop); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        L("연결: " + target.GetType().Name + "." + prop + " = " + (value != null ? value.name + " (" + value.GetType().Name + ")" : "null"));
    }

    static void Str(UnityEngine.Object target, string prop, string value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(prop);
        if (p == null) { L("칸 없음: " + target.GetType().Name + "." + prop); return; }
        p.stringValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        L("값: " + target.GetType().Name + "." + prop + " = " + value);
    }

    static void Bool(UnityEngine.Object target, string prop, bool value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(prop);
        if (p == null) { L("칸 없음: " + target.GetType().Name + "." + prop); return; }
        p.boolValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        L("값: " + target.GetType().Name + "." + prop + " = " + value);
    }

    static T Obj<T>(SerializedObject so, string prop) where T : UnityEngine.Object
    {
        var p = so.FindProperty(prop);
        return p == null ? null : p.objectReferenceValue as T;
    }

    static string PathOf(Transform t) { return t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name; }

    static void Scaler(CanvasScaler cs)
    {
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
    }

    static Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var im = go.GetComponent<Image>(); im.color = color; im.raycastTarget = false;
        return im;
    }

    static TextMeshProUGUI NewText(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; if (font != null) t.font = font; t.fontSize = size; t.color = color; t.raycastTarget = false;
        t.alignment = TextAlignmentOptions.Center;
        return t;
    }

    static void Stretch(RectTransform r, float l, float b, float rr, float t)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
        r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t);
    }

    static void Pairs(SerializedProperty list, params (string name, Sprite sprite)[] pairs)
    {
        list.arraySize = pairs.Length;
        for (int i = 0; i < pairs.Length; i++)
        {
            var e = list.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("name").stringValue = pairs[i].name;
            e.FindPropertyRelative("sprite").objectReferenceValue = pairs[i].sprite;
        }
    }

    static TMP_FontAsset FindFont(params string[] keys)
    {
        var paths = AssetDatabase.FindAssets("t:TMP_FontAsset").Select(AssetDatabase.GUIDToAssetPath).Where(p => p.StartsWith("Assets/")).ToList();
        foreach (var k in keys)
        {
            var hit = paths.Where(p => Path.GetFileName(p).IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(p => p.Contains("Bold") ? 1 : 0).FirstOrDefault();
            if (hit != null) { L("글꼴 " + k + ": " + hit); return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(hit); }
        }
        L("글꼴 못 찾음: " + string.Join(",", keys) + " / 있는 것: " + string.Join(", ", paths));
        return null;
    }

    static void Build()
    {
        L("시작, 확인 worktree " + Path.GetFullPath(Path.Combine(Application.dataPath, "..")));

        // 1. yarnproject 다시 임포트
        AssetDatabase.ImportAsset(ProjectPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var project = AssetDatabase.LoadAssetAtPath<YarnProject>(ProjectPath);
        L("yarnproject 로드: " + (project != null) + (project != null ? ", 노드: " + string.Join(",", project.NodeNames) : ""));
        Back(ProjectPath + ".meta");
        string meta = File.ReadAllText(Path.Combine(Application.dataPath, "..", ProjectPath + ".meta"));
        var scriptLine = meta.Split('\n').FirstOrDefault(x => x.Contains("script:"));
        L(".meta script 칸: " + (scriptLine ?? "(없음)").Trim());
        if (project == null) { L("yarnproject가 없어 그침"); return; }

        // 열린 씬이 dirty면 저장하지 않고 버린다
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) { L("열린 씬이 dirty: " + active.path + ", 버린다"); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }

        var alice = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "Alice_normal.png");
        var rabbit = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "WhiteRabbit_normal.png");
        var clearing = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "Bg_clearing.png");
        L("그림: Alice " + (alice != null) + ", 흰토끼 " + (rabbit != null) + ", 공터 " + (clearing != null));
        var body = FindFont("Galmuri11");
        var label = FindFont("NeoDunggeunmo", "DungGeunMo", "Neo둥근모", "둥근모", "Dunggeun");

        // 렌더러 전환: develop의 RasterRenderers 씬의 RasterRendererSwitch를 그대로 옮긴다
        Type switchType = TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(t => t.Name == "RasterRendererSwitch");
        string rasterScene = AssetDatabase.FindAssets("RasterRenderers t:Scene").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
        string switchJson = null;
        if (switchType != null && rasterScene != null)
        {
            EditorSceneManager.OpenScene(rasterScene, OpenSceneMode.Single);
            var src = (MonoBehaviour)UnityEngine.Object.FindFirstObjectByType(switchType, FindObjectsInactive.Include);
            if (src != null) switchJson = EditorJsonUtility.ToJson(src);
            L("RasterRendererSwitch: " + rasterScene + " 의 " + (src != null ? src.name : "없음"));
        }
        else L("RasterRendererSwitch 타입 " + (switchType != null) + ", 씬 " + rasterScene);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // 씬을 Single로 열면 쓰지 않는 에셋이 내려가므로 다시 읽는다
        project = AssetDatabase.LoadAssetAtPath<YarnProject>(ProjectPath);
        alice = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "Alice_normal.png");
        rabbit = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "WhiteRabbit_normal.png");
        clearing = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "Bg_clearing.png");
        body = FindFont("Galmuri11");
        label = FindFont("NeoDunggeunmo", "DungGeunMo", "Neo둥근모", "둥근모", "Dunggeun");
        L("다시 읽음: yarnproject " + (project != null) + ", 그림 " + (alice != null && rabbit != null && clearing != null) + ", 글꼴 " + (body != null && label != null));

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = C("#2A0A26");
        camGo.transform.position = new Vector3(0, 0, -10);
        camGo.AddComponent<AudioListener>();
        if (switchJson != null)
        {
            var sw = camGo.AddComponent(switchType);
            EditorJsonUtility.FromJsonOverwrite(switchJson, sw);
            L("Main Camera에 RasterRendererSwitch 붙임");
        }

        // 효과 안: 배경과 인물 (Screen Space - Camera)
        var stageCanvasGo = new GameObject("Stage Canvas (효과 안)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var stageCanvas = stageCanvasGo.GetComponent<Canvas>();
        stageCanvas.renderMode = RenderMode.ScreenSpaceCamera; stageCanvas.worldCamera = cam; stageCanvas.planeDistance = 5;
        Scaler(stageCanvasGo.GetComponent<CanvasScaler>());
        var bg = NewImage("Background", stageCanvasGo.transform, Color.white);
        Stretch(bg.rectTransform, 0, 0, 0, 0); bg.sprite = clearing; bg.enabled = false;
        var por = NewImage("Portrait", stageCanvasGo.transform, Color.white);
        var pr = por.rectTransform;
        pr.anchorMin = new Vector2(0.5f, 0); pr.anchorMax = new Vector2(0.5f, 1); pr.pivot = new Vector2(0.5f, 0);
        pr.sizeDelta = new Vector2(720, 0); pr.anchoredPosition = Vector2.zero;
        por.preserveAspect = true; por.enabled = false;

        // 효과 밖: Yarn Spinner의 Dialogue System 프리팹 (Screen Space - Overlay)
        string prefabPath = AssetDatabase.FindAssets("\"Dialogue System\" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.StartsWith("Packages/dev.yarnspinner.unity") && Path.GetFileNameWithoutExtension(p) == "Dialogue System");
        L("프리팹: " + prefabPath);
        var ds = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), scene);
        PrefabUtility.UnpackPrefabInstance(ds, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var runner = ds.GetComponentInChildren<DialogueRunner>(true);
        Ref(runner, "yarnProject", project);
        Bool(runner, "autoStart", false);
        Str(runner, "startNode", "Alice_001_A");
        Canvas dsCanvas = null;
        foreach (var cv in ds.GetComponentsInChildren<Canvas>(true)) { if (cv.isRootCanvas) { cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 5; dsCanvas = cv; } }
        foreach (var cs in ds.GetComponentsInChildren<CanvasScaler>(true)) Scaler(cs);
        foreach (var t in ds.GetComponentsInChildren<TMP_Text>(true)) { if (body != null) t.font = body; t.color = Color.white; EditorUtility.SetDirty(t); }

        var lp = ds.GetComponentInChildren<LinePresenter>(true);
        var lpRect = (RectTransform)lp.transform;
        lpRect.anchorMin = new Vector2(0, 0); lpRect.anchorMax = new Vector2(1, 0); lpRect.pivot = new Vector2(0.5f, 0);
        lpRect.offsetMin = new Vector2(16, 16); lpRect.offsetMax = new Vector2(-16, 296);
        // 프리팹의 세로 배치가 아래 자리를 덮지 않게 뺀다
        foreach (var lg in lp.GetComponents<LayoutGroup>()) UnityEngine.Object.DestroyImmediate(lg);
        foreach (var fit in lp.GetComponents<ContentSizeFitter>()) UnityEngine.Object.DestroyImmediate(fit);
        var lpBg = lp.transform.Find("Background") as RectTransform;
        if (lpBg != null) Stretch(lpBg, 0, 0, 0, 0);
        var btn = lp.transform.Find("Button Container") as RectTransform;
        if (btn != null) { btn.anchorMin = btn.anchorMax = new Vector2(1, 0); btn.pivot = new Vector2(1, 0); btn.sizeDelta = new Vector2(72, 72); btn.anchoredPosition = new Vector2(-12, 12); }
        L("Line Presenter 배치 끔, Background " + (lpBg != null) + ", Button Container " + (btn != null));
        var panel = lp.GetComponent<Image>();
        if (panel == null) panel = lp.gameObject.AddComponent<Image>();
        panel.sprite = null; panel.type = Image.Type.Simple; panel.color = C("#2A0A26", 0.75f);
        var outline = lp.gameObject.AddComponent<Outline>(); outline.effectColor = C("#E5168F"); outline.effectDistance = new Vector2(4, -4);
        foreach (var im in lp.GetComponentsInChildren<Image>(true)) if (im != panel && im.name.IndexOf("Background", StringComparison.OrdinalIgnoreCase) >= 0) im.color = C("#2A0A26", 0.75f);
        L("Line Presenter: " + lp.name + " 자식 " + string.Join(",", lp.GetComponentsInChildren<Transform>(true).Select(x => x.name)));

        // 얼굴 칸: 테두리 #E5168F, 바탕 #7A1F6E
        var faceFrame = NewImage("Face", lp.transform, C("#E5168F"));
        var ff = faceFrame.rectTransform;
        ff.anchorMin = new Vector2(0, 0); ff.anchorMax = new Vector2(0, 1); ff.pivot = new Vector2(0, 0.5f);
        ff.offsetMin = new Vector2(16, 16); ff.offsetMax = new Vector2(248, -16);
        var faceInner = NewImage("Face Inner", ff, C("#7A1F6E"));
        Stretch(faceInner.rectTransform, 6, 6, 6, 6);
        faceInner.gameObject.AddComponent<RectMask2D>();
        var facePic = NewImage("Face Picture", faceInner.rectTransform, Color.white);
        Stretch(facePic.rectTransform, 0, 0, 0, 0); facePic.preserveAspect = true; facePic.enabled = false;

        var lso = new SerializedObject(lp);
        var line = Obj<TMP_Text>(lso, "lineText");
        var nameText = Obj<TMP_Text>(lso, "characterNameText");
        var nameBox = Obj<GameObject>(lso, "characterNameContainer");
        L("LinePresenter 칸: lineText " + (line != null) + ", characterNameText " + (nameText != null) + ", characterNameContainer " + (nameBox != null));
        const float textLeft = 272;
        if (line != null)
        {
            var lr = line.rectTransform;
            lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(1, 1); lr.pivot = new Vector2(0.5f, 0.5f);
            lr.offsetMin = new Vector2(textLeft, 16); lr.offsetMax = new Vector2(-60, -92);
            if (body != null) line.font = body;
            line.fontSize = 44; line.color = Color.white; line.alignment = TextAlignmentOptions.TopLeft; line.enableAutoSizing = false;
            EditorUtility.SetDirty(line);
        }
        if (nameBox == null && nameText != null) nameBox = nameText.gameObject;
        if (nameBox != null)
        {
            var nr = (RectTransform)nameBox.transform;
            nr.anchorMin = new Vector2(0, 1); nr.anchorMax = new Vector2(0, 1); nr.pivot = new Vector2(0, 1);
            nr.anchoredPosition = new Vector2(textLeft, -16);
            var ni = nameBox.GetComponent<Image>();
            if (ni == null && (nameText == null || nameBox != nameText.gameObject)) ni = nameBox.AddComponent<Image>();
            if (ni != null) { ni.sprite = null; ni.color = C("#E5168F"); }
        }
        if (nameText != null)
        {
            if (label != null) nameText.font = label;
            nameText.fontSize = 40; nameText.color = Color.white; nameText.margin = new Vector4(44, 0, 44, 0);
            EditorUtility.SetDirty(nameText);
        }

        // 선택: 기본 Options Presenter를 빼고 AimChoicePresenter를 넣는다
        var settings = ScriptableObject.CreateInstance<Core.AimChoice.AimChoiceSettings>();
        if (AssetDatabase.LoadMainAssetAtPath(AimPath) != null) AssetDatabase.DeleteAsset(AimPath);
        AssetDatabase.CreateAsset(settings, AimPath);
        L("값 에셋 만듦: " + AimPath + " " + AssetDatabase.AssetPathToGUID(AimPath));

        var aimGo = new GameObject("Aim Choice Presenter", typeof(RectTransform));
        aimGo.transform.SetParent(dsCanvas != null ? dsCanvas.transform : ds.transform, false);
        Stretch((RectTransform)aimGo.transform, 0, 0, 0, 0);
        var aim = aimGo.AddComponent<UI.AimChoice.AimChoicePresenter>();
        var aimRoot = new GameObject("Aim Root", typeof(RectTransform));
        aimRoot.transform.SetParent(aimGo.transform, false);
        Stretch((RectTransform)aimRoot.transform, 0, 0, 0, 0);
        var fallArea = new GameObject("Fall Area", typeof(RectTransform));
        fallArea.transform.SetParent(aimRoot.transform, false);
        Stretch((RectTransform)fallArea.transform, 320, 320, 320, 80);
        var choiceArea = new GameObject("Choice Area", typeof(RectTransform));
        choiceArea.transform.SetParent(aimRoot.transform, false);
        var ca = (RectTransform)choiceArea.transform;
        ca.anchorMin = new Vector2(0, 0); ca.anchorMax = new Vector2(1, 0); ca.pivot = new Vector2(0.5f, 0);
        ca.offsetMin = new Vector2(288, 32); ca.offsetMax = new Vector2(-48, 280);
        var cross = NewImage("Crosshair", aimRoot.transform, C("#E5168F"));
        cross.rectTransform.sizeDelta = new Vector2(24, 24);
        aimRoot.SetActive(false);
        var templates = new GameObject("Aim Templates", typeof(RectTransform));
        templates.transform.SetParent(aimGo.transform, false);
        var tpl = NewImage("Aim Target", templates.transform, C("#7A1F6E"));
        tpl.rectTransform.sizeDelta = new Vector2(360, 72);
        tpl.gameObject.AddComponent<Outline>().effectColor = C("#E5168F");
        var tplText = NewText("Label", tpl.transform, "선택지", label, 36, Color.white);
        Stretch(tplText.rectTransform, 8, 4, 8, 4);
        var target = tpl.gameObject.AddComponent<UI.AimChoice.AimTarget>();
        Ref(target, "rect", tpl.rectTransform);
        Ref(target, "label", tplText);
        templates.SetActive(false);
        Ref(aim, "settings", settings);
        Ref(aim, "canvas", dsCanvas);
        Ref(aim, "root", aimRoot);
        Ref(aim, "fallArea", fallArea.transform);
        Ref(aim, "choiceArea", choiceArea.transform);
        Ref(aim, "crosshair", cross.rectTransform);
        Ref(aim, "targetPrefab", target);

        var rso = new SerializedObject(runner);
        var plist = rso.FindProperty("dialoguePresenters") ?? rso.FindProperty("dialogueViews");
        if (plist == null) L("DialogueRunner 발표자 목록 칸 없음");
        else
        {
            for (int i = plist.arraySize - 1; i >= 0; i--)
            {
                var o = plist.GetArrayElementAtIndex(i).objectReferenceValue;
                if (o != null && o.GetType().Name.Contains("Options")) { L("목록에서 뺌: " + o.GetType().Name + " (" + o.name + ")"); ((Component)o).gameObject.SetActive(false); plist.DeleteArrayElementAtIndex(i); if (i < plist.arraySize && plist.GetArrayElementAtIndex(i).objectReferenceValue == null) plist.DeleteArrayElementAtIndex(i); }
            }
            plist.arraySize++;
            plist.GetArrayElementAtIndex(plist.arraySize - 1).objectReferenceValue = aim;
            rso.ApplyModifiedPropertiesWithoutUndo();
            var names = new List<string>();
            for (int i = 0; i < plist.arraySize; i++) { var o = plist.GetArrayElementAtIndex(i).objectReferenceValue; names.Add(o != null ? o.GetType().Name : "null"); }
            L("DialogueRunner." + plist.name + ": " + string.Join(", ", names));
        }

        // 배경과 인물 명령 (<<background>>, <<portrait>>)
        var stageGo = new GameObject("Visual Novel Stage");
        var stage = stageGo.AddComponent<VisualNovelStage>();
        Ref(stage, "runner", runner);
        Ref(stage, "background", bg);
        Ref(stage, "portrait", por);
        Ref(stage, "face", facePic);
        var sso = new SerializedObject(stage);
        Pairs(sso.FindProperty("backgrounds"), ("clearing", clearing));
        Pairs(sso.FindProperty("portraits"), ("Alice normal", alice), ("WhiteRabbit normal", rabbit));
        sso.ApplyModifiedPropertiesWithoutUndo();
        L("Visual Novel Stage 짝: clearing, Alice normal, WhiteRabbit normal");

        // 효과 밖 HUD: 시계 창과 렌더러 안내
        var hudGo = new GameObject("Hud (효과 밖)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var hud = hudGo.GetComponent<Canvas>(); hud.renderMode = RenderMode.ScreenSpaceOverlay; hud.sortingOrder = 10;
        Scaler(hudGo.GetComponent<CanvasScaler>());
        var hint = NewText("Renderer Hint", hudGo.transform, "1 디더   2 픽셀   3 클레이 아스키   0 끔", body, 28, Color.white);
        var hr = hint.rectTransform;
        hr.anchorMin = new Vector2(0, 1); hr.anchorMax = new Vector2(1, 1); hr.pivot = new Vector2(0, 1);
        hr.sizeDelta = new Vector2(-48, 48); hr.anchoredPosition = new Vector2(24, -16); hint.alignment = TextAlignmentOptions.TopLeft;

        var cmdGo = new GameObject("Window Commands");
        var windows = cmdGo.AddComponent<UI.AimChoice.WindowCommands>();
        var clockGo = new GameObject("Clock Window", typeof(RectTransform));
        clockGo.transform.SetParent(hudGo.transform, false);
        var cr = (RectTransform)clockGo.transform;
        cr.anchorMin = cr.anchorMax = new Vector2(1, 1); cr.pivot = new Vector2(1, 1);
        cr.sizeDelta = new Vector2(220, 220); cr.anchoredPosition = new Vector2(-32, -80);
        var clock = clockGo.AddComponent<UI.AimChoice.ClockWindow>();
        var clockRoot = NewImage("Clock Root", clockGo.transform, C("#E5168F"));
        Stretch(clockRoot.rectTransform, 0, 0, 0, 0);
        var face = NewImage("Clock Face", clockRoot.transform, C("#2A0A26", 0.75f));
        Stretch(face.rectTransform, 8, 8, 8, 8);
        var hand = NewImage("Hand", clockRoot.transform, Color.white);
        var hrt = hand.rectTransform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0.5f); hrt.pivot = new Vector2(0.5f, 0f);
        hrt.sizeDelta = new Vector2(8, 90); hrt.anchoredPosition = Vector2.zero;
        Ref(clock, "windows", windows);
        Ref(clock, "aim", aim);
        Ref(clock, "root", clockRoot.gameObject);
        Ref(clock, "hand", hrt);
        Str(clock, "windowName", "clock");

        var bootGo = new GameObject("Alice Sample Bootstrap");
        var boot = bootGo.AddComponent<Bootstrap.AliceSampleBootstrap>();
        Ref(boot, "runner", runner);
        Ref(boot, "aim", aim);
        Ref(boot, "windows", windows);
        Str(boot, "startNode", "Alice_001_A");

        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            var module = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (module != null) es.AddComponent(module); else es.AddComponent<StandaloneInputModule>();
            L("EventSystem 더함: " + (module != null ? "InputSystemUIInputModule" : "StandaloneInputModule"));
        }

        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        L("씬 저장: " + saved + ", GUID " + AssetDatabase.AssetPathToGUID(ScenePath));
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                L("오브젝트: " + PathOf(t) + " [" + string.Join(",", t.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name)) + "]");

        Back(ScenePath); Back(ScenePath + ".meta");
        Back(AimPath); Back(AimPath + ".meta");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }
}
