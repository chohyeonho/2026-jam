// temp: order 216 2단계 두 번째 손질. 작업 가지 t216b에만 커밋하고, 끝나면 DJ/tmp/orders/nst-3f57ea23d5a1/216_temp/ 로 옮긴다.
// 선택지 단추는 실행 중 패키지의 Option Item 프리팹에서 만들어지므로, Assets 안에 그 변형을 두어 글꼴을 바꾸고
// VNMain의 OptionsPresenter.optionViewPrefab을 그 변형으로 씬 안에서 덮어쓴다. 패키지 파일은 고치지 않는다.
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Yarn.Unity;

[InitializeOnLoad]
static class Make216c
{
    const string Mine = "C:/Users/robor/orca/workspaces/before-2026-jam/consumer-worker-205045-44";
    const string Out = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/216b_make.txt";
    const string Marker = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/216c.marker";
    const string VnPath = "Assets/Scenes/VN/VNMain.unity";
    const string ItemSource = "Packages/dev.yarnspinner.unity/Prefabs/Option Item.prefab";
    const string ItemPath = "Assets/Prefabs/VN/Option Item NeoDunggeunmo.prefab";
    static bool started;
    static int errors;

    static Make216c()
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
            L("216c 오류 기록 " + errors + "개");
            L("216c 끝");
        }
    }

    static void L(string s) { File.AppendAllText(Out, DateTime.Now.ToString("HH:mm:ss") + " " + s + Environment.NewLine); }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception) { errors++; L("오류: " + msg); }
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

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        L("폴더 만듦: " + path);
    }

    static string PathOf(Transform t) { return t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name; }

    static TMP_FontAsset Font(string path)
    {
        var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        L("글꼴 " + path + ": " + (f != null));
        return f;
    }

    static void SetFont(TMP_Text t, TMP_FontAsset f)
    {
        t.font = f;
        t.fontSharedMaterial = f.material;
        if (PrefabUtility.IsPartOfPrefabInstance(t)) PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        EditorUtility.SetDirty(t);
        L("글꼴 덮어씀: " + PathOf(t.transform) + " -> " + f.name);
    }

    static void Build()
    {
        L("216c 시작: 선택지 단추 글꼴");
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty)
        {
            L("열린 씬이 dirty: " + active.path + ", 저장하지 않고 버린다");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        // 1. 패키지 Option Item의 변형을 Assets 안에 만든다
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var body = Font("Assets/Art/Core/Fonts/Galmuri11 Raster.asset");
        var label = Font("Assets/Art/Core/Fonts/NeoDunggeunmo Raster.asset");
        if (body == null || label == null) { L("글꼴이 없어 그침"); return; }
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(ItemSource);
        L("원본 프리팹 " + ItemSource + ": " + (source != null) + " " + AssetDatabase.AssetPathToGUID(ItemSource));
        if (source == null) return;
        EnsureFolder("Assets/Prefabs/VN");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
        foreach (var t in inst.GetComponentsInChildren<TMP_Text>(true)) SetFont(t, label);
        bool saved;
        PrefabUtility.SaveAsPrefabAsset(inst, ItemPath, out saved);
        UnityEngine.Object.DestroyImmediate(inst);
        var variant = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPath);
        L("변형 저장 " + ItemPath + ": " + saved + ", 종류 " + (variant != null ? PrefabUtility.GetPrefabAssetType(variant).ToString() : "없음") + ", GUID " + AssetDatabase.AssetPathToGUID(ItemPath));
        var item = variant != null ? variant.GetComponent<OptionItem>() : null;
        L("변형의 OptionItem: " + (item != null));
        if (item == null) return;

        // 2. VNMain의 OptionsPresenter가 그 변형을 쓰게 하고, Last Line은 대사 글꼴로 둔다
        var scene = EditorSceneManager.OpenScene(VnPath, OpenSceneMode.Single);
        body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Core/Fonts/Galmuri11 Raster.asset");
        item = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPath).GetComponent<OptionItem>();
        var op = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<OptionsPresenter>(true)).FirstOrDefault();
        L("OptionsPresenter: " + (op != null ? PathOf(op.transform) : "없음"));
        if (op == null) return;
        var so = new SerializedObject(op);
        var p = so.FindProperty("optionViewPrefab");
        if (p == null) { L("칸 없음: OptionsPresenter.optionViewPrefab"); return; }
        p.objectReferenceValue = item;
        so.ApplyModifiedPropertiesWithoutUndo();
        L("이음: OptionsPresenter.optionViewPrefab = " + ItemPath);
        foreach (var t in op.GetComponentsInChildren<TMP_Text>(true))
            if (t.name == "Last Line") SetFont(t, body);
        bool ok = EditorSceneManager.SaveScene(scene, VnPath);
        L("씬 저장 " + VnPath + ": " + ok);
        AssetDatabase.SaveAssets();

        Back(ItemPath, false); Back(ItemPath + ".meta", false);
        Back("Assets/Prefabs/VN.meta", false);
        Back("Assets/Prefabs.meta", true);
        Back(VnPath, false); Back(VnPath + ".meta", false);
    }
}
