// 주문 167 2b단계 일회용 스크립트. 값 에셋 넷과 탑다운 프리팹 여섯을 만들고, 만든 파일을 작업 worktree(Mine)로 File.Copy해 되돌린다. 다음 커밋에서 지운다.
// 프리팹은 원본 villesepp/UnityGameJamTemplate @16aa09c3e52611fe6adddb87e8118a91aa6e2182의 Assets/_TopDownStarter/Prefabs 아래 파일을 글 그대로 베끼고,
// 원본 스크립트와 입력 에셋의 guid만 우리 파일의 guid로 바꾼 뒤, 값 에셋을 잇고 다시 저장한다.
// 167e: 컴파일을 막을 수 있는 곳을 바꾼 판. 보간 구멍 안의 따옴표 리터럴은 바깥 변수로, Vector ToString("R")은 x, y, z 따로,
// objectReferenceInstanceIDValue는 리플렉션으로 읽는다(Unity 6의 EntityId 이름 바뀜에 걸리지 않게). 로직은 그대로.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
internal static class Order167cMake
{
    const string Mine = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-193244-27";
    const string Clone = @"C:\Users\robor\Documents\GitHub\DJ\tmp\clones\UnityGameJamTemplate";
    const string LogPath = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\167c_make.txt";
    const string Marker = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\167c_make.marker";
    const string SoDir = "Assets/ScriptableObjects/TopDown";
    const string PrefabDir = "Assets/Prefabs/TopDown";
    const string Missing = "MISSING";
    const string MissingRef = "MISSING REF";
    const string NoneText = "none";
    const string EmptyRef = "{fileID: 0}";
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
        File.WriteAllText(Marker, DateTime.Now.ToString("s", CultureInfo.InvariantCulture));
        try { Work(); }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LogPath, log.ToString(), new UTF8Encoding(false));
    }

    static string F(float f) { return f.ToString("G9", CultureInfo.InvariantCulture); }
    static string V2(Vector2 v) { return "(" + F(v.x) + ", " + F(v.y) + ")"; }
    static string V3(Vector3 v) { return "(" + F(v.x) + ", " + F(v.y) + ", " + F(v.z) + ")"; }

    // 빠진 참조인지: 대상이 null인데 저장된 id가 0이 아니다. 속성 이름은 Unity 판마다 달라 리플렉션으로 읽는다.
    static bool HasStoredId(SerializedProperty p)
    {
        foreach (var n in new[] { "objectReferenceInstanceIDValue", "objectReferenceEntityIdValue" })
        {
            var pi = typeof(SerializedProperty).GetProperty(n, BindingFlags.Public | BindingFlags.Instance);
            if (pi == null) continue;
            try
            {
                var v = pi.GetValue(p);
                if (v == null) return false;
                var s = Convert.ToString(v, CultureInfo.InvariantCulture);
                return s != "0" && s != "" && s != "EntityId(0)";
            }
            catch { }
        }
        return false;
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
            string r;
            var ourName = renamed.TryGetValue(kv.Key, out r) ? r : kv.Key;
            string g;
            if (ours.TryGetValue(ourName, out g)) { map[kv.Value] = g; L("map " + kv.Key + " " + kv.Value + " -> " + ourName + " " + g); }
            else L("no our file for original " + kv.Key + " " + kv.Value);
        }
        return map;
    }

    static string Val(SerializedProperty p)
    {
        switch (p.propertyType)
        {
            case SerializedPropertyType.Integer: return p.intValue.ToString(CultureInfo.InvariantCulture);
            case SerializedPropertyType.Boolean: return p.boolValue ? "true" : "false";
            case SerializedPropertyType.Float: return F(p.floatValue);
            case SerializedPropertyType.String: return "'" + p.stringValue + "'";
            case SerializedPropertyType.Enum:
                return p.enumValueIndex >= 0 && p.enumValueIndex < p.enumDisplayNames.Length ? p.enumDisplayNames[p.enumValueIndex] : p.intValue.ToString(CultureInfo.InvariantCulture);
            case SerializedPropertyType.Color: return p.colorValue.ToString();
            case SerializedPropertyType.Vector2: return V2(p.vector2Value);
            case SerializedPropertyType.Vector3: return V3(p.vector3Value);
            case SerializedPropertyType.LayerMask: return p.intValue.ToString(CultureInfo.InvariantCulture);
            case SerializedPropertyType.ObjectReference:
                if (p.objectReferenceValue != null) return p.objectReferenceValue.name + " (" + AssetDatabase.GetAssetPath(p.objectReferenceValue) + ")";
                return HasStoredId(p) ? MissingRef : "null";
            default: return null;
        }
    }

    static void Work()
    {
        L("order 167 2b make, " + DateTime.Now.ToString("s", CultureInfo.InvariantCulture) + ", project " + Directory.GetCurrentDirectory());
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
            L("== asset " + p + " guid " + AssetDatabase.AssetPathToGUID(p));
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
                string g;
                if (map.TryGetValue(m.Groups[1].Value, out g)) { replaced++; return "guid: " + g; }
                return m.Value;
            });
            File.WriteAllText(dst, text, new UTF8Encoding(false));
            File.Copy(src + ".meta", dst + ".meta", true);
            L("== copied " + s + " -> " + dst + ", guid refs replaced " + replaced);
            foreach (var g in Regex.Matches(text, @"guid: ([0-9a-f]{32})").Cast<Match>().Select(m => m.Groups[1].Value).Distinct())
            {
                var ap = AssetDatabase.GUIDToAssetPath(g);
                var shown = string.IsNullOrEmpty(ap) ? Missing : ap;
                L("  ref " + g + " -> " + shown);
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
            if (removed > 0) L(dst + ": removed missing scripts " + removed);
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
                            L(dst + ": " + mb.GetType().Name + "." + it.propertyPath + " = " + kv.Key);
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
            L("== prefab " + dst + " guid " + AssetDatabase.AssetPathToGUID(dst));
            if (go == null) { L("  cannot load"); continue; }
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                var path = AnimationUtility.CalculateTransformPath(t, go.transform);
                var full = string.IsNullOrEmpty(path) ? go.name : go.name + "/" + path;
                L("  [" + full + "] layer " + LayerMask.LayerToName(t.gameObject.layer) + " tag " + t.gameObject.tag + " active " + t.gameObject.activeSelf
                    + " pos " + V3(t.localPosition) + " scale " + V3(t.localScale));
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
                        var pp = it.propertyPath;
                        if (c is MonoBehaviour || v == MissingRef || it.propertyType == SerializedPropertyType.ObjectReference
                            || pp.Contains("Trigger") || pp.Contains("ravity") || pp.Contains("BodyType")
                            || pp.Contains("Radius") || pp.Contains("Size") || pp.Contains("Offset")
                            || pp.Contains("Constraints") || pp.Contains("Sorting") || pp.Contains("Color")
                            || pp.Contains("Loop") || pp.Contains("PlayOnAwake") || pp.Contains("Volume")
                            || pp.Contains("Mass") || pp.Contains("Interpolat") || pp.Contains("Detection"))
                            L("      " + pp + " = " + v);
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
            if (blockPrefab != null)
            {
                var mods = blockMods.Count == 0 ? NoneText : string.Join("; ", blockMods);
                L("  instance at line " + (blockStart + 1) + ": " + blockPrefab + " name '" + blockName + "' overrides: " + mods);
            }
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
                string pf;
                if (!guidToPrefab.TryGetValue(tm.Groups[1].Value, out pf)) continue;
                blockPrefab = pf;
                var pp = lines[i + 1].Trim().Replace("propertyPath: ", "");
                var val = lines[i + 2].Trim().Replace("value:", "").Trim();
                var oref = lines[i + 3].Trim().Replace("objectReference: ", "");
                if (pp == "m_Name") { blockName = val; continue; }
                if (pp.StartsWith("m_Local") || pp == "m_RootOrder") continue;
                var orefShown = oref == EmptyRef ? "" : oref;
                blockMods.Add(("line " + (i + 2) + ": " + pp + " = " + val + " " + orefShown).Trim());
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
