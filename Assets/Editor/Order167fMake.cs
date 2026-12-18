// 주문 167 2c단계 일회용 스크립트. 다음 커밋에서 치운다.
// (가) 원본 villesepp/UnityGameJamTemplate @16aa09c3e52611fe6adddb87e8118a91aa6e2182 의 Core.prefab과 Player.prefab에서
//     SceneTransition과 WorldHealthBar 블록을 글 그대로 가져와 우리 프리팹에 되붙인다.
// (나) 원본 Scenes/02_Game.unity를 글 그대로 베끼고 원본 스크립트 guid만 우리 guid로 바꿔 Assets/Scenes/Samples/TopDown.unity로 둔 뒤,
//     빠진 스크립트를 걷고, 값 에셋을 잇고, Canvas Scaler 1920x1080, TMP 기본 글꼴, Cinemachine 카메라를 둔다.
// 만든 파일은 작업 worktree(Mine)로 File.Copy해 되돌린다.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class Order167fMake
{
    const string Mine = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-194015-29";
    const string Clone = @"C:\Users\robor\Documents\GitHub\DJ\tmp\clones\UnityGameJamTemplate";
    const string LogPath = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\167f_scene.txt";
    const string Marker = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\167f_make.marker";
    const string SoDir = "Assets/ScriptableObjects/TopDown";
    const string PrefabDir = "Assets/Prefabs/TopDown";
    const string SceneDir = "Assets/Scenes/Samples";
    const string ScenePath = "Assets/Scenes/Samples/TopDown.unity";
    const string SceneTransitionGuid = "0cf964f2e75966a48aec93faf10a89eb";
    const string WorldHealthBarGuid = "5c97eae0c2fa7f34b9744719855f7077";
    const string MissingRef = "MISSING REF";
    static readonly StringBuilder log = new StringBuilder();
    static readonly List<string> toCopy = new List<string>();
    static readonly List<string> missing = new List<string>();

    // 원본 guid -> 우리 guid (주문 167 2b 167c_make.txt의 map 줄 그대로)
    static readonly string[,] Map =
    {
        { "4533f54d46eec9448ad333eb231f60eb", "1f5a8f4330afe3048a34204bb6ea1112" },
        { "c5bc4a5882ed5824e8d609e0e91a1e37", "e68b64b6319811a418241a26e73d14f4" },
        { "a1a4f05380fde66489fde652536fbda2", "d75e846275022bb48886a25a12c1d946" },
        { "2eb4119adc08e374b85c6306287645aa", "c382d76bda51da141b6f8dabe111aad3" },
        { "d8a88f7f6fbdb0c4793adda821ebe43d", "8f782cb591981a7439bb4be828dbae27" },
        { "f3bfa6e89839c294a8a11b9011482cc6", "09d76a17701d3f348b374c56483ed8c5" },
        { "8c4db629c3c9445499570ee1d67403d6", "f637585f2634bef499c5a758b217c485" },
        { "2f2ffd466ab834d4d82ac50258092e8d", "c3950df31643dcc48b101a077f3c7a1a" },
        { "5396700fb8f87a64ba60223c981ebe99", "03c922894980ceb4a92653c4d2b77ff4" },
        { "8df8ae9b575f6ce4ab38b7ac945773cd", "1e3b6e5e45bfc314bb82fafdc251deb8" },
        { "ab85bcf45eb464a418bd66d7507d7095", "7db186d6f8b6b9645a30df9a02294257" },
        { "466ab13329da06846a68f8760cc72af4", "36f2c0d588c912f4b8b91dc06da5896c" },
        { "b68033d7ef7e98149b0edd5744462845", "44fccb8d95766474fa18d00a47f53dda" },
        { "596b89a09e6c89349af19013eba7dd44", "9ea54267f11745741a8d9aa94a238463" },
        { "8169b0bdd89cd2a4c8c4b6956d40bce0", "654de029a54ba5a4483b76a2be843596" },
        { "82bb489f8595fd94aba01ed85981c9e1", "c0eb14e2b735c2b41ba5ecf7ed6e2af3" },
        { "45df609c69415f64194b9a5053b13e1e", "f6d7c6de2e7e8374abe5b74c345889dc" },
        { "bc234cfb37d596043b7fac2285727866", "3ca34c114c1bcbc4cbf81409a08d44f4" },
        { "89e70e13090a7e542b23a12e0e365bad", "84bb501105a32e041b193807d04a63a5" },
        { "5dc0245e4f608a04f94abe3d77c00537", "54cae9f1d6e9cd04181f2f8fc926aab3" },
        { "5b910cf5d146b384eabc3434ba8669d0", "3d244be22dded574fbe85d2fafce9a16" },
        { "37cc52c2beda6fa4a850e23633b717ca", "5462578e784fbc54cb2eb1450675f7aa" },
    };

    static Order167fMake()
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
        try { CopyBack(); }
        catch (Exception e) { L("EXCEPTION in copy back " + e); }
        File.WriteAllText(LogPath, log.ToString(), new UTF8Encoding(false));
    }

    static string F(float f) { return f.ToString("G9", CultureInfo.InvariantCulture); }
    static string V2(Vector2 v) { return "(" + F(v.x) + ", " + F(v.y) + ")"; }
    static string V3(Vector3 v) { return "(" + F(v.x) + ", " + F(v.y) + ", " + F(v.z) + ")"; }
    static string C4(Color c) { return "RGBA(" + F(c.r) + ", " + F(c.g) + ", " + F(c.b) + ", " + F(c.a) + ")"; }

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

    static Type FindType(string full)
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = null;
            try { t = a.GetType(full); } catch { }
            if (t != null) return t;
        }
        return null;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        toCopy.Add(path + ".meta");
        L("folder made " + path);
    }

    static string PathOf(Transform t)
    {
        string s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    static string Where(UnityEngine.Object o)
    {
        var p = AssetDatabase.GetAssetPath(o);
        return string.IsNullOrEmpty(p) ? "scene" : p;
    }

    static void Work()
    {
        L("order 167 2c make, " + DateTime.Now.ToString("s", CultureInfo.InvariantCulture) + ", project " + Directory.GetCurrentDirectory());
        Reattach(PrefabDir + "/Core.prefab", "Prefabs/Core/Core.prefab", SceneTransitionGuid);
        Reattach(PrefabDir + "/Player.prefab", "Prefabs/Player/Player.prefab", WorldHealthBarGuid);
        MakeScene();
        L("== missing refs (" + missing.Count + ")");
        foreach (var m in missing) L("  " + m);
        L("done");
    }

    static void Reattach(string ours, string origRel, string guid)
    {
        L("== reattach " + ours + " script guid " + guid + " -> " + AssetDatabase.GUIDToAssetPath(guid));
        string orig = File.ReadAllText(Path.Combine(Clone, "Assets/_TopDownStarter/" + origRel)).Replace("\r\n", "\n");
        string text = File.ReadAllText(ours);
        bool crlf = text.Contains("\r\n");
        text = text.Replace("\r\n", "\n");
        string[] blocks = orig.Split(new[] { "\n--- !u!" }, StringSplitOptions.None);
        string found = null;
        foreach (var b in blocks) if (b.Contains("guid: " + guid)) { found = b.TrimEnd('\n'); break; }
        if (found == null) { L("  no block in original"); return; }
        string id = Regex.Match(found, @"^\d+ &(-?\d+)").Groups[1].Value;
        string goId = Regex.Match(found, @"m_GameObject: \{fileID: (-?\d+)\}").Groups[1].Value;
        L("  original block id " + id + " on GameObject " + goId + ":");
        foreach (var ln in found.Split('\n')) L("    " + ln);
        if (text.Contains("--- !u!114 &" + id + "\n"))
        {
            L("  already there");
        }
        else
        {
            var lines = new List<string>(text.Split('\n'));
            int start = lines.IndexOf("--- !u!1 &" + goId);
            if (start < 0) { L("  no GameObject " + goId + " in ours"); return; }
            int last = -1;
            for (int i = start + 1; i < lines.Count && !lines[i].StartsWith("--- "); i++)
                if (lines[i].StartsWith("  - component: ")) last = i;
            if (last < 0) { L("  no component list"); return; }
            lines.Insert(last + 1, "  - component: {fileID: " + id + "}");
            text = string.Join("\n", lines.ToArray());
            if (!text.EndsWith("\n")) text += "\n";
            text += "--- !u!" + found + "\n";
            if (crlf) text = text.Replace("\n", "\r\n");
            File.WriteAllText(ours, text, new UTF8Encoding(false));
            L("  added");
        }
        AssetDatabase.ImportAsset(ours, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ForceReserializeAssets(new[] { ours });
        toCopy.Add(ours);
        toCopy.Add(ours + ".meta");
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(ours);
        if (root != null) Dump(root.transform, ours + " ");
    }

    static void Dump(Transform t, string tag)
    {
        string path = PathOf(t);
        L("  [" + path + "] active " + t.gameObject.activeSelf + " pos " + V3(t.localPosition) + " scale " + V3(t.localScale));
        foreach (var c in t.GetComponents<Component>())
        {
            if (c == null) { L("    MISSING SCRIPT"); missing.Add(tag + path + " missing script"); continue; }
            if (c is Transform) continue;
            L("    " + c.GetType().Name);
            var sr = c as SpriteRenderer;
            if (sr != null) L("      sprite " + (sr.sprite == null ? "none" : sr.sprite.name + " (" + Where(sr.sprite) + ")") + " color " + C4(sr.color));
            bool ours = c is MonoBehaviour && Where(MonoScript.FromMonoBehaviour((MonoBehaviour)c)).StartsWith("Assets/Scripts");
            var so = new SerializedObject(c);
            var p = so.GetIterator();
            while (p.NextVisible(true))
            {
                if (p.name == "m_Script") continue;
                if (p.propertyType == SerializedPropertyType.ObjectReference)
                {
                    if (p.objectReferenceValue != null) { if (ours) L("      " + p.propertyPath + " = " + p.objectReferenceValue.name + " (" + Where(p.objectReferenceValue) + ")"); }
                    else if (HasStoredId(p)) { L("      " + p.propertyPath + " = " + MissingRef); missing.Add(tag + path + " " + c.GetType().Name + "." + p.propertyPath); }
                    else if (ours) L("      " + p.propertyPath + " = none");
                }
                else if (ours && p.depth == 0 && (p.propertyType == SerializedPropertyType.Float || p.propertyType == SerializedPropertyType.Integer || p.propertyType == SerializedPropertyType.Boolean || p.propertyType == SerializedPropertyType.String))
                {
                    string v = p.propertyType == SerializedPropertyType.Float ? F(p.floatValue) : p.propertyType == SerializedPropertyType.Integer ? p.intValue.ToString(CultureInfo.InvariantCulture) : p.propertyType == SerializedPropertyType.Boolean ? p.boolValue.ToString() : p.stringValue;
                    L("      " + p.propertyPath + " = " + v);
                }
            }
            if (c.GetType().Name == "TextMeshProUGUI" || c.GetType().Name == "TextMeshPro")
            {
                var tp = so.FindProperty("m_text");
                if (tp != null) L("      text '" + tp.stringValue.Replace("\n", " ") + "'");
            }
        }
        foreach (Transform ch in t) Dump(ch, tag);
    }

    static Dictionary<string, string> CloneGuids()
    {
        var r = new Dictionary<string, string>();
        foreach (var meta in Directory.GetFiles(Path.Combine(Clone, "Assets"), "*.meta", SearchOption.AllDirectories))
        {
            var m = Regex.Match(File.ReadAllText(meta), @"guid: ([0-9a-f]{32})");
            if (m.Success && !r.ContainsKey(m.Groups[1].Value)) r[m.Groups[1].Value] = meta.Substring(Clone.Length + 1).Replace('\\', '/');
        }
        return r;
    }

    static List<Component> All(Scene scene)
    {
        var r = new List<Component>();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var c in root.GetComponentsInChildren<Component>(true))
                if (c != null) r.Add(c);
        return r;
    }

    static void MakeScene()
    {
        L("== scene " + ScenePath);
        EnsureFolder(SceneDir);
        string text = File.ReadAllText(Path.Combine(Clone, "Assets/_TopDownStarter/Scenes/02_Game.unity"));
        int replaced = 0;
        for (int i = 0; i < Map.GetLength(0); i++)
        {
            string a = "guid: " + Map[i, 0];
            if (text.Contains(a)) { text = text.Replace(a, "guid: " + Map[i, 1]); replaced++; }
        }
        L("copied 02_Game.unity text, script guids replaced " + replaced);
        var cloneGuids = CloneGuids();
        var seen = new HashSet<string>();
        foreach (Match m in Regex.Matches(text, @"guid: ([0-9a-f]{32})"))
        {
            string g = m.Groups[1].Value;
            if (!seen.Add(g)) continue;
            string p = AssetDatabase.GUIDToAssetPath(g);
            string n;
            cloneGuids.TryGetValue(g, out n);
            if (string.IsNullOrEmpty(p)) L("  ref " + g + " -> MISSING" + (n == null ? "" : " (original " + n + ")"));
            else L("  ref " + g + " -> " + p);
        }
        if (File.Exists(ScenePath)) L("scene file was there, overwritten");
        File.WriteAllText(ScenePath, text, new UTF8Encoding(false));
        AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);

        if (SceneManager.GetActiveScene().isDirty)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            L("open scene was dirty, dropped with NewScene(EmptyScene, Single)");
        }
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 빠진 스크립트(우리에게 없는 원본 컴포넌트)를 걷는다
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                int n = 0;
                try { n = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject); }
                catch (Exception e) { L("  could not remove missing scripts on " + PathOf(t) + ": " + e.Message); }
                if (n > 0) L("removed missing scripts " + n + " on " + PathOf(t));
            }

        foreach (var c in All(scene))
        {
            string tn = c.GetType().Name;
            if (tn.Contains("PixelPerfectCamera")) { L("removed " + tn + " on " + PathOf(c.transform)); UnityEngine.Object.DestroyImmediate(c); continue; }
            if (tn == "StandaloneInputModule")
            {
                var go = c.gameObject;
                UnityEngine.Object.DestroyImmediate(c);
                var im = FindType("UnityEngine.InputSystem.UI.InputSystemUIInputModule");
                if (im != null && go.GetComponent(im) == null) go.AddComponent(im);
                L("StandaloneInputModule on " + go.name + " replaced with " + (im == null ? "nothing (no Input System UI module)" : im.Name));
            }
        }

        // 값 에셋(settings 칸)이 비면 잇는다
        foreach (var c in All(scene))
        {
            var mb = c as MonoBehaviour;
            if (mb == null) continue;
            var so = new SerializedObject(mb);
            var p = so.FindProperty("settings");
            if (p == null || p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue != null) continue;
            string tn = Regex.Match(p.type, @"PPtr<\$?(\w+)>").Groups[1].Value;
            var guids = AssetDatabase.FindAssets("t:" + tn, new[] { SoDir });
            if (guids.Length == 0) { L("no settings asset of " + tn + " for " + PathOf(mb.transform)); continue; }
            p.objectReferenceValue = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guids[0]));
            so.ApplyModifiedPropertiesWithoutUndo();
            L(PathOf(mb.transform) + " " + mb.GetType().Name + ".settings = " + AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        // Slime: 원본 씬이 damageRepeatedly를 0으로 덮었다
        foreach (var c in All(scene))
        {
            if (c.GetType().Name != "DamageZone" || c.gameObject.name != "Slime") continue;
            var so = new SerializedObject(c);
            var dr = so.FindProperty("damageRepeatedly");
            if (dr != null) { dr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); L("Slime DamageZone.damageRepeatedly = false"); continue; }
            string sp = SoDir + "/SlimeDamageSettings.asset";
            if (AssetDatabase.LoadMainAssetAtPath(sp) == null) AssetDatabase.CopyAsset(SoDir + "/ChaserSettings.asset", sp);
            var asset = AssetDatabase.LoadMainAssetAtPath(sp);
            var aso = new SerializedObject(asset);
            var adr = aso.FindProperty("damageRepeatedly");
            if (adr != null) adr.boolValue = false;
            aso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            var sett = so.FindProperty("settings");
            if (sett != null) { sett.objectReferenceValue = asset; so.ApplyModifiedPropertiesWithoutUndo(); }
            toCopy.Add(sp);
            toCopy.Add(sp + ".meta");
            L("Slime: our DamageZone has no damageRepeatedly field, so " + sp + " (copy of ChaserSettings, damageRepeatedly false: " + (adr != null) + ") is its settings");
        }

        // HUD Canvas Scaler 1920x1080
        foreach (var c in All(scene))
        {
            if (c.GetType().Name != "CanvasScaler") continue;
            if (PrefabUtility.IsPartOfPrefabInstance(c)) { L("canvas scaler in prefab instance left as it is: " + PathOf(c.transform)); continue; }
            var so = new SerializedObject(c);
            var mode = so.FindProperty("m_UiScaleMode");
            var res = so.FindProperty("m_ReferenceResolution");
            L("canvas scaler " + PathOf(c.transform) + " was mode " + mode.enumValueIndex + " ref " + V2(res.vector2Value) + ", set ScaleWithScreenSize (1920, 1080)");
            mode.enumValueIndex = 1;
            res.vector2Value = new Vector2(1920, 1080);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // TMP 글꼴: develop의 TMP 기본 글꼴
        UnityEngine.Object font = null;
        Material fontMat = null;
        var sg = AssetDatabase.FindAssets("t:TMP_Settings");
        if (sg.Length > 0)
        {
            var sset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(sg[0]));
            var fp = new SerializedObject(sset).FindProperty("m_defaultFontAsset");
            if (fp != null) font = fp.objectReferenceValue;
        }
        L("TMP default font: " + (font == null ? "none" : font.name + " (" + Where(font) + ")"));
        if (font != null)
        {
            var fso = new SerializedObject(font);
            foreach (var n in new[] { "m_Material", "material" })
            {
                var mp = fso.FindProperty(n);
                if (mp != null && mp.objectReferenceValue != null) { fontMat = mp.objectReferenceValue as Material; break; }
            }
            int count = 0;
            foreach (var c in All(scene))
            {
                string tn = c.GetType().Name;
                if (tn != "TextMeshProUGUI" && tn != "TextMeshPro") continue;
                var so = new SerializedObject(c);
                var f = so.FindProperty("m_fontAsset");
                if (f != null) f.objectReferenceValue = font;
                var sm = so.FindProperty("m_sharedMaterial");
                if (sm != null && fontMat != null) sm.objectReferenceValue = fontMat;
                so.ApplyModifiedPropertiesWithoutUndo();
                count++;
            }
            L("TMP texts set to default font: " + count + ", material " + (fontMat == null ? "none" : fontMat.name));
        }
        foreach (var c in All(scene)) if (c.GetType().FullName == "UnityEngine.UI.Text") L("legacy UI Text left: " + PathOf(c.transform));

        // Cinemachine 카메라로 Player 따라가기
        Transform player = null;
        Camera main = null;
        foreach (var c in All(scene))
        {
            if (player == null && c is Transform && c.gameObject.name == "Player" && c.gameObject.CompareTag("Player")) player = (Transform)c;
            if (main == null && c is Camera) main = (Camera)c;
        }
        L("player " + (player == null ? "none" : PathOf(player) + " at " + V3(player.position)) + ", camera " + (main == null ? "none" : PathOf(main.transform) + " ortho " + main.orthographic + " size " + F(main.orthographicSize) + " clear " + main.clearFlags + " bg " + C4(main.backgroundColor)));
        var camT = FindType("Unity.Cinemachine.CinemachineCamera");
        var compT = FindType("Unity.Cinemachine.CinemachinePositionComposer");
        var brainT = FindType("Unity.Cinemachine.CinemachineBrain");
        if (camT == null || compT == null || brainT == null || player == null || main == null) L("Cinemachine camera not made: types " + (camT != null) + " " + (compT != null) + " " + (brainT != null));
        else
        {
            if (main.GetComponent(brainT) == null) main.gameObject.AddComponent(brainT);
            var vc = new GameObject("CinemachineCamera");
            SceneManager.MoveGameObjectToScene(vc, scene);
            vc.transform.position = new Vector3(player.position.x, player.position.y, main.transform.position.z);
            var cc = vc.AddComponent(camT);
            var comp = vc.AddComponent(compT);
            var cso = new SerializedObject(cc);
            var tt = cso.FindProperty("Target.TrackingTarget");
            if (tt != null) tt.objectReferenceValue = player;
            var os = cso.FindProperty("Lens.OrthographicSize");
            if (os != null) os.floatValue = main.orthographicSize;
            cso.ApplyModifiedPropertiesWithoutUndo();
            float damping = 0.1f;
            var core = AssetDatabase.LoadMainAssetAtPath(SoDir + "/CoreSettings.asset");
            if (core != null)
            {
                var cd = new SerializedObject(core).FindProperty("cameraDamping");
                if (cd != null) damping = cd.floatValue;
            }
            var pso = new SerializedObject(comp);
            var dp = pso.FindProperty("Damping");
            if (dp != null) dp.vector3Value = new Vector3(damping, damping, damping);
            pso.ApplyModifiedPropertiesWithoutUndo();
            L("CinemachineCamera made: TrackingTarget set " + (tt != null) + ", OrthographicSize set " + (os != null) + ", PositionComposer Damping " + F(damping) + " set " + (dp != null) + ", brain on " + main.name);
        }

        foreach (var c in All(scene))
        {
            if (c.GetType().Name != "Tilemap") continue;
            var mi = c.GetType().GetMethod("GetUsedTilesCount");
            L("tilemap " + PathOf(c.transform) + " used tiles " + (mi == null ? "?" : Convert.ToString(mi.Invoke(c, null), CultureInfo.InvariantCulture)));
        }

        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        L("saved " + saved + ", scene guid " + AssetDatabase.AssetPathToGUID(ScenePath));
        toCopy.Add(ScenePath);
        toCopy.Add(ScenePath + ".meta");
        L("== scene objects");
        foreach (var root in scene.GetRootGameObjects()) Dump(root.transform, "scene ");
    }

    static void CopyBack()
    {
        var done = new HashSet<string>();
        foreach (var rel in toCopy)
        {
            if (!done.Add(rel)) continue;
            string src = Path.Combine(Directory.GetCurrentDirectory(), rel);
            string dst = Path.Combine(Mine, rel);
            if (!File.Exists(src)) { L("not there to copy back: " + rel); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.Copy(src, dst, true);
            L("copied back " + rel);
        }
    }
}
