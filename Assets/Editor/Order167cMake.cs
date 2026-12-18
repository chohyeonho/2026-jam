// 주문 167 2b단계 일회용 스크립트. 값 에셋 넷과 탑다운 프리팹 여섯을 만들고, 만든 파일을 작업 worktree(Mine)로 File.Copy해 되돌린다. 다음 커밋에서 지운다.
// 프리팹은 원본 villesepp/UnityGameJamTemplate @16aa09c3e52611fe6adddb87e8118a91aa6e2182의 Assets/_TopDownStarter/Prefabs 아래 파일을 글 그대로 베끼고,
// 원본 스크립트와 입력 에셋의 guid만 우리 파일의 guid로 바꾼 뒤, 값 에셋을 잇고 다시 저장한다.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
internal static class Order167cMake
{
    const string Mine = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-192447-24";
    const string Clone = @"C:\Users\robor\Documents\GitHub\DJ\tmp\clones\UnityGameJamTemplate";
    const string LogPath = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\167c_make.txt";
    const string Marker = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\167c_make.marker";
    const string SoDir = "Assets/ScriptableObjects/TopDown";
    const string PrefabDir = "Assets/Prefabs/TopDown";
    static readonly StringBuilder log = new StringBuilder();

    static readonly string[] Sources =
    {
        "Prefabs/Core/Core.prefab",
        "Prefabs/Player/Player.prefab",
        "Prefabs/Gameplay/ChaserEnemy.prefab",
        "Prefabs/Gameplay/DamageZone.prefab",
        "Prefabs/Gameplay/HealthPickup.prefab",
        "Prefabs/Gameplay/CoinPickup.prefab",
    };

    static Order167cMake()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.delayCall += Run;
    }

    static void L(string s) { log.AppendLine(s); }

    static void Run()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        try { Work(); }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LogPath, log.ToString(), new UTF8Encoding(false));
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        L("folder made " + path);
    }

    static Dictionary<string, string> GuidByName(string root, Dictionary<string, string> pathByName)
    {
        var result = new Dictionary<string, string>();
        if (!Directory.Exists(root)) { L("no folder " + root); return result; }
        foreach (var meta in Directory.GetFiles(root, "*.meta", SearchOption.AllDirectories))
        {
            var name = Path.GetFileName(meta).Substring(0, Path.GetFileName(meta).Length - 5);
            if (!name.EndsWith(".cs") && !name.EndsWith(".inputactions")) continue;
            var m = Regex.Match(File.ReadAllText(meta), @"guid: ([0-9a-f]{32})");
            if (!m.Success) continue;
            if (result.ContainsKey(name)) { L("same name twice under " + root + ": " + name); continue; }
            result[name] = m.Groups[1].Value;
            if (pathByName != null) pathByName[name] = meta;
        }
        return result;
    }

    static Dictionary<string, string> BuildMap()
    {
        var cloneNames = GuidByName(Path.Combine(Clone, "Assets/_TopDownStarter"), null);
        var ourPaths = new Dictionary<string, string>();
        var ours = GuidByName("Assets/Scripts", ourPaths);
        foreach (var kv in GuidByName("Assets/ScriptableObjects", ourPaths)) ours[kv.Key] = kv.Value;
        var renamed = new Dictionary<string, string>
        {
            { "Pickup.cs", "CoinPickup.cs" },
            { "Bootstrapper.cs", "TopDownBootstrap.cs" },
        };
        var map = new Dictionary<string, string>();
        foreach (var kv in cloneNames)
        {
            var ourName = renamed.TryGetValue(kv.Key, out var r) ? r : kv.Key;
            if (ours.TryGetValue(ourName, out var g)) { map[kv.Value] = g; L($"map {kv.Key} {kv.Value} -> {ourName} {g}"); }
            else L($"no our file for original {kv.Key} {kv.Value}");
        }
        return map;
    }

    static string Val(SerializedProperty p)
    {
        switch (p.propertyType)
        {
            case SerializedPropertyType.Integer: return p.intValue.ToString(CultureInfo.InvariantCulture);
            case SerializedPropertyType.Boolean: return p.boolValue ? "true" : "false";
            case SerializedPropertyType.Float: return p.floatValue.ToString("R", CultureInfo.InvariantCulture);
            case SerializedPropertyType.String: return "'" + p.stringValue + "'";
            case SerializedPropertyType.Enum:
                return p.enumValueIndex >= 0 && p.enumValueIndex < p.enumDisplayNames.Length ? p.enumDisplayNames[p.enumValueIndex] : p.intValue.ToString();
            case SerializedPropertyType.Color: return p.colorValue.ToString();
            case SerializedPropertyType.Vector2: return p.vector2Value.ToString("R");
            case SerializedPropertyType.Vector3: return p.vector3Value.ToString("R");
            case SerializedPropertyType.LayerMask: return p.intValue.ToString();
            case SerializedPropertyType.ObjectReference:
                if (p.objectReferenceValue != null) return p.objectReferenceValue.name + " (" + AssetDatabase.GetAssetPath(p.objectReferenceValue) + ")";
                return p.objectReferenceInstanceIDValue != 0 ? "MISSING REF" : "null";
            default: return null;
        }
    }

    static void Work()
    {
        L("order 167 2b make, " + DateTime.Now.ToString("s") + ", project " + Directory.GetCurrentDirectory());
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.isDirty)
        {
            L("dirty scene dropped without saving: " + scene.path);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        EnsureFolder(SoDir);
        EnsureFolder(PrefabDir);

        // 값 에셋: 클래스의 기본값이 원본 값 그대로다(docs/third-party.md 값의 출처 표).
        var settings = new Dictionary<string, ScriptableObject>();
        foreach (var n in new[] { "TopDownMoveSettings", "ChaserSettings", "PickupSettings", "CoreSettings" })
        {
            var p = SoDir + "/" + n + ".asset";
            var a = AssetDatabase.LoadAssetAtPath<ScriptableObject>(p);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance(n);
                if (a == null) { L("no type " + n); continue; }
                AssetDatabase.CreateAsset(a, p);
            }
            settings[n] = a;
        }
        AssetDatabase.SaveAssets();
        foreach (var kv in settings)
        {
            var p = AssetDatabase.GetAssetPath(kv.Value);
            L($"== asset {p} guid {AssetDatabase.AssetPathToGUID(p)}");
            L(File.ReadAllText(p));
        }

        // 프리팹: 원본 글 그대로, 스크립트와 입력 에셋의 guid만 바꾼다. 프리팹 .meta(GUID)는 원본 그대로.
        var map = BuildMap();
        var made = new List<string>();
        foreach (var s in Sources)
        {
            var src = Path.Combine(Clone, "Assets/_TopDownStarter", s);
            var dst = PrefabDir + "/" + Path.GetFileName(s);
            var text = File.ReadAllText(src);
            int replaced = 0;
            text = Regex.Replace(text, @"guid: ([0-9a-f]{32})", m =>
            {
                if (map.TryGetValue(m.Groups[1].Value, out var g)) { replaced++; return "guid: " + g; }
                return m.Value;
            });
            File.WriteAllText(dst, text, new UTF8Encoding(false));
            File.Copy(src + ".meta", dst + ".meta", true);
            L($"== copied {s} -> {dst}, guid refs replaced {replaced}");
            foreach (var g in Regex.Matches(text, @"guid: ([0-9a-f]{32})").Cast<Match>().Select(m => m.Groups[1].Value).Distinct())
            {
                var ap = AssetDatabase.GUIDToAssetPath(g);
                L($"  ref {g} -> {(string.IsNullOrEmpty(ap) ? "MISSING" : ap)}");
            }
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            made.Add(dst);
        }

        foreach (var dst in made)
        {
            var root = PrefabUtility.LoadPrefabContents(dst);
            if (root == null) { L("cannot load " + dst); continue; }
            int removed = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            if (removed > 0) L($"{dst}: removed missing scripts {removed}");
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                var so = new SerializedObject(mb);
                var it = so.GetIterator();
                bool enter = true;
                while (it.Next(enter))
                {
                    enter = it.propertyType != SerializedPropertyType.String;
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    foreach (var kv in settings)
                        if (it.type == "PPtr<$" + kv.Key + ">")
                        {
                            it.objectReferenceValue = kv.Value;
                            L($"{dst}: {mb.GetType().Name}.{it.propertyPath} = {kv.Key}");
                        }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, dst);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // 만든 프리팹을 읽어 컴포넌트와 값, 빠진 참조를 적는다.
        foreach (var dst in made)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(dst);
            L($"== prefab {dst} guid {AssetDatabase.AssetPathToGUID(dst)}");
            if (go == null) { L("  cannot load"); continue; }
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                var path = AnimationUtility.CalculateTransformPath(t, go.transform);
                L($"  [{(path == "" ? go.name : go.name + "/" + path)}] layer {LayerMask.LayerToName(t.gameObject.layer)} tag {t.gameObject.tag} active {t.gameObject.activeSelf} pos {t.localPosition.ToString("R")} scale {t.localScale.ToString("R")}");
                foreach (var c in t.GetComponents<Component>())
                {
                    if (c == null) { L("    MISSING SCRIPT"); continue; }
                    if (c is Transform) continue;
                    L("    " + c.GetType().Name);
                    var so = new SerializedObject(c);
                    var it = so.GetIterator();
                    bool enter = true;
                    while (it.NextVisible(enter))
                    {
                        enter = it.propertyType == SerializedPropertyType.Generic;
                        if (it.propertyPath == "m_Script") continue;
                        var v = Val(it);
                        if (v == null) continue;
                        if (c is MonoBehaviour || v == "MISSING REF" || it.propertyType == SerializedPropertyType.ObjectReference
                            || it.propertyPath.Contains("Trigger") || it.propertyPath.Contains("ravity") || it.propertyPath.Contains("BodyType")
                            || it.propertyPath.Contains("Radius") || it.propertyPath.Contains("Size") || it.propertyPath.Contains("Offset")
                            || it.propertyPath.Contains("Constraints") || it.propertyPath.Contains("Sorting") || it.propertyPath.Contains("Color")
                            || it.propertyPath.Contains("Loop") || it.propertyPath.Contains("PlayOnAwake") || it.propertyPath.Contains("Volume")
                            || it.propertyPath.Contains("Mass") || it.propertyPath.Contains("Interpolat") || it.propertyPath.Contains("Detection"))
                            L($"      {it.propertyPath} = {v}");
                    }
                }
            }
        }

        // 원본 02_Game.unity의 프리팹 인스턴스가 덮은 값(자리와 이름 말고).
        var guidToPrefab = new Dictionary<string, string>();
        foreach (var s in Sources)
        {
            var m = Regex.Match(File.ReadAllText(Path.Combine(Clone, "Assets/_TopDownStarter", s + ".meta")), @"guid: ([0-9a-f]{32})");
            if (m.Success) guidToPrefab[m.Groups[1].Value] = Path.GetFileNameWithoutExtension(s);
        }
        var lines = File.ReadAllLines(Path.Combine(Clone, "Assets/_TopDownStarter/Scenes/02_Game.unity"));
        L("== 02_Game.unity prefab instance overrides (not m_Local*, not m_RootOrder)");
        int blockStart = -1; string blockPrefab = null; string blockName = null; var blockMods = new List<string>();
        Action flush = () =>
        {
            if (blockPrefab != null) L($"  instance at line {blockStart + 1}: {blockPrefab} name '{blockName}' overrides: {(blockMods.Count == 0 ? "none" : string.Join("; ", blockMods))}");
            blockPrefab = null; blockName = null; blockMods.Clear();
        };
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.StartsWith("--- !u!")) { flush(); blockStart = line.StartsWith("--- !u!1001 ") ? i : -1; continue; }
            if (blockStart < 0) continue;
            var tm = Regex.Match(line, @"^\s*- target: \{fileID: -?\d+, guid: ([0-9a-f]{32})");
            if (tm.Success && i + 3 < lines.Length)
            {
                if (!guidToPrefab.TryGetValue(tm.Groups[1].Value, out var pf)) continue;
                blockPrefab = pf;
                var pp = lines[i + 1].Trim().Replace("propertyPath: ", "");
                var val = lines[i + 2].Trim().Replace("value:", "").Trim();
                var oref = lines[i + 3].Trim().Replace("objectReference: ", "");
                if (pp == "m_Name") { blockName = val; continue; }
                if (pp.StartsWith("m_Local") || pp == "m_RootOrder") continue;
                blockMods.Add($"line {i + 2}: {pp} = {val} {(oref == "{fileID: 0}" ? "" : oref)}".Trim());
            }
        }
        flush();

        // 만든 파일을 작업 worktree로 되돌린다.
        var copied = new List<string>();
        foreach (var dir in new[] { SoDir, PrefabDir })
            foreach (var f in Directory.GetFiles(dir)) copied.Add(f.Replace('\\', '/'));
        copied.Add(SoDir + ".meta");
        copied.Add(PrefabDir + ".meta");
        foreach (var parentMeta in new[] { "Assets/Prefabs.meta", "Assets/ScriptableObjects.meta" })
            if (!File.Exists(Path.Combine(Mine, parentMeta)) && File.Exists(parentMeta)) copied.Add(parentMeta);
        foreach (var rel in copied)
        {
            var to = Path.Combine(Mine, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            File.Copy(rel, to, true);
            L("copied back " + rel);
        }
        L("done");
    }
}
