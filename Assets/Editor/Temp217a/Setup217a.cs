// temp: order 217a. Runs DOTween's own Setup DOTween + Apply code once in the check editor
// and copies the files it changed back into the worker worktree (Mine).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using DG.Tweening.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Setup217a
{
    const string Mine = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-204130-41";
    const string OrderDir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
    static readonly string LogPath = Path.Combine(OrderDir, "217a_setup.txt");
    static readonly string Marker = Path.Combine(OrderDir, "217a.marker2");
    static readonly string SnapPath = Path.Combine(OrderDir, "217a_2.snapshot");
    static readonly string Stage2Path = Path.Combine(OrderDir, "217a_2.stage2");
    static readonly string Done2Path = Path.Combine(OrderDir, "217a_2.stage2done");
    static readonly string[] Scopes = { "Assets/Plugins/Demigiant", "Assets/Resources", "ProjectSettings" };
    static readonly string[] Singles = { "Assets/Resources.meta" };
    static bool _busy;
    static bool _exitAsked;

    static Setup217a()
    {
        EditorApplication.delayCall += Tick;
        EditorApplication.update += Tick;
    }

    static void Log(string s)
    {
        File.AppendAllText(LogPath, s + Environment.NewLine);
    }

    static void Tick()
    {
        if (_busy) return;
        bool doStage1 = !File.Exists(Marker);
        bool doStage2 = !doStage1 && File.Exists(Stage2Path) && !File.Exists(Done2Path);
        if (!doStage1 && !doStage2) { EditorApplication.update -= Tick; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) {
            if (EditorApplication.isPlaying && !_exitAsked) {
                _exitAsked = true;
                Log("play mode found (scene " + SceneManager.GetActiveScene().path + "): ExitPlaymode asked");
                EditorApplication.ExitPlaymode();
            }
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        _busy = true;
        try {
            if (doStage1) Stage1(); else Stage2();
        } catch (Exception e) {
            Log("EXCEPTION " + e);
        } finally {
            _busy = false;
        }
    }

    static void Stage1()
    {
        File.WriteAllText(Marker, DateTime.Now.ToString("o"));
        Log("== 217a setup " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        string check = Directory.GetCurrentDirectory();
        Log("check folder: " + check);
        Scene scene = SceneManager.GetActiveScene();
        Log("active scene: " + scene.path + " dirty=" + scene.isDirty);
        if (scene.isDirty) {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Log("dirty scene dropped with NewScene(EmptyScene, Single), not saved");
        }

        Assembly dt = typeof(DG.Tweening.DOTween).Assembly;
        Log("DOTween.Version: " + DG.Tweening.DOTween.Version);
        Log("DOTween.dll AssemblyName version: " + dt.GetName().Version + "  location: " + dt.Location);
        var fv = dt.GetCustomAttribute<AssemblyFileVersionAttribute>();
        Log("DOTween.dll AssemblyFileVersion: " + (fv == null ? "(none)" : fv.Version));
        LogDefines("defines before");

        Dictionary<string, string> before = Snapshot(check);
        File.WriteAllLines(SnapPath, before.Select(kv => kv.Key + "\t" + kv.Value));
        Log("snapshot before: " + before.Count + " files");

        Assembly ed = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "DOTweenEditor");
        Type win = ed.GetType("DG.DOTweenEditor.UI.DOTweenUtilityWindow");
        Type mods = ed.GetType("DG.DOTweenEditor.UI.DOTweenUtilityWindowModules");
        Type asm = ed.GetType("DG.DOTweenEditor.ASMDEFManager");
        Type eu = ed.GetType("DG.DOTweenEditor.EditorUtils");
        Type defs = ed.GetType("DG.DOTweenEditor.DOTweenDefines");
        Log("DOTweenSetupRequired before: " + Call(eu, "DOTweenSetupRequired"));

        // DOTweenProcessors.cs:101 (import of DOTween.dll) adds the DOTWEEN define on every fresh import
        object dotDef = defs.GetField("DOTween", BindingFlags.Static | BindingFlags.Public).GetValue(null);
        dotDef.GetType().GetMethod("Add").Invoke(dotDef, null);
        Log("step: DOTweenDefines.DOTween.Add() (import processor)");

        // DOTweenUtilityWindow.Connect -> ConnectToSource(src, true, true): makes Assets/Resources/DOTweenSettings.asset
        MethodInfo cts = win.GetMethod("ConnectToSource", BindingFlags.Static | BindingFlags.NonPublic);
        DOTweenSettings src = (DOTweenSettings)cts.Invoke(null, new object[] { null, true, true });
        Log("step: ConnectToSource(null, true, true) -> " + AssetDatabase.GetAssetPath(src) + " createASMDEF=" + src.createASMDEF);
        // Modules/DOTween.Modules.asmdef is already in the repository: keep it (ApplyASMDEFSettings deletes it when false)
        src.createASMDEF = true;
        EditorUtility.SetDirty(src);
        Log("step: createASMDEF = true (keeps the existing Modules asmdef; CreateAllASMDEF not called)");

        // DOTweenUtilityWindow.cs:196-202, the Setup DOTween button
        Call(mods, "ApplyModulesSettings");
        Call(asm, "ApplyASMDEFSettings");
        src.modules.showPanel = true;
        EditorUtility.SetDirty(src);
        Call(eu, "DeleteLegacyNoModulesDOTweenFiles");
        Call(defs, "RemoveAllLegacy");
        Call(eu, "DeleteDOTweenUpgradeManagerFiles");
        Log("step: Setup DOTween button sequence done");

        // DOTweenUtilityWindowModules.cs:84-87 Apply, with the core Unity modules ticked on
        Call(defs, "RefreshAll");
        foreach (string n in new[] { "NoAudio", "NoPhysics", "NoPhysics2D", "NoSprites", "NoUI" }) {
            object d = defs.GetField(n, BindingFlags.Static | BindingFlags.Public).GetValue(null);
            FieldInfo ge = d.GetType().GetField("guiEnabled");
            Log("module " + n + " define present before Apply: " + ge.GetValue(d) + " -> set off (module on)");
            ge.SetValue(d, false);
        }
        foreach (string n in new[] { "UIToolkit", "TextMeshPro", "EasyPerformantOutline", "DeAudio", "DeAudioV2", "DeUnityExtended", "TK2D" }) {
            FieldInfo fi = defs.GetField(n, BindingFlags.Static | BindingFlags.Public);
            if (fi == null) { Log("module " + n + " not in this DOTweenEditor"); continue; }
            object d = fi.GetValue(null);
            Log("module " + n + " gui state left as is: " + d.GetType().GetField("guiEnabled").GetValue(d));
        }
        Call(defs, "ApplyGUIEnabledToAll");
        Call(asm, "RefreshExistingASMDEFFiles");
        mods.GetMethod("RefreshDOTweenSettings", BindingFlags.Static | BindingFlags.Public).Invoke(null, new object[] { src });
        src.modules.showPanel = false;
        EditorUtility.SetDirty(src);
        AssetDatabase.SaveAssetIfDirty(src);
        AssetDatabase.SaveAssets();
        Log("step: Apply done, assets saved");

        var m = src.modules;
        Log("settings modules: audio=" + m.audioEnabled + " physics=" + m.physicsEnabled + " physics2D=" + m.physics2DEnabled
            + " sprite=" + m.spriteEnabled + " ui=" + m.uiEnabled + " uiToolkit=" + m.uiToolkitEnabled + " tmp=" + m.textMeshProEnabled
            + " createASMDEF=" + src.createASMDEF);
        LogDefines("defines after");
        Log("DOTweenSetupRequired after: " + Call(eu, "DOTweenSetupRequired"));
        Log("Modules asmdef present: " + File.Exists(Path.Combine(check, "Assets/Plugins/Demigiant/DOTween/Modules/DOTween.Modules.asmdef")));

        CopyBack(check, before, "stage1");
        File.WriteAllText(Stage2Path, "1");
    }

    static void Stage2()
    {
        File.WriteAllText(Done2Path, "1");
        string check = Directory.GetCurrentDirectory();
        Log("== 217a stage2 after reload " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        var before = new Dictionary<string, string>();
        foreach (string line in File.ReadAllLines(SnapPath)) {
            int t = line.IndexOf('\t');
            if (t > 0) before[line.Substring(0, t)] = line.Substring(t + 1);
        }
        LogDefines("defines stage2");
        CopyBack(check, before, "stage2");
        Log("== 217a end");
    }

    static void CopyBack(string check, Dictionary<string, string> before, string tag)
    {
        // compared with Mine itself (the committed state), so a cut-off earlier run in the check worktree loses nothing
        Dictionary<string, string> now = Snapshot(check);
        before = Snapshot(Mine);
        int n = 0;
        foreach (var kv in now) {
            string old;
            bool had = before.TryGetValue(kv.Key, out old);
            if (had && old == kv.Value) continue;
            string dst = Path.Combine(Mine, kv.Key);
            if (File.Exists(dst) && Hash(dst) == kv.Value) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.Copy(Path.Combine(check, kv.Key), dst, true);
            Log(tag + " " + (had ? "changed" : "created") + ", copied: " + kv.Key);
            n++;
        }
        foreach (var kv in before) {
            if (now.ContainsKey(kv.Key)) continue;
            string dst = Path.Combine(Mine, kv.Key);
            if (File.Exists(dst)) { File.Delete(dst); Log(tag + " deleted, deleted in Mine: " + kv.Key); n++; }
        }
        Log(tag + " files brought back: " + n);
    }

    static object Call(Type t, string name)
    {
        MethodInfo mi = t.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        object r = mi.Invoke(null, null);
        if (mi.ReturnType == typeof(void)) Log("call " + t.Name + "." + name);
        return r;
    }

    static void LogDefines(string title)
    {
        foreach (NamedBuildTarget nbt in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.WebGL }) {
            Log(title + " " + nbt.TargetName + ": " + PlayerSettings.GetScriptingDefineSymbols(nbt));
        }
    }

    static Dictionary<string, string> Snapshot(string root)
    {
        var d = new Dictionary<string, string>();
        foreach (string scope in Scopes) {
            string dir = Path.Combine(root, scope);
            if (!Directory.Exists(dir)) continue;
            foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) {
                d[f.Substring(root.Length + 1).Replace('\\', '/')] = Hash(f);
            }
        }
        foreach (string s in Singles) {
            string f = Path.Combine(root, s);
            if (File.Exists(f)) d[s] = Hash(f);
        }
        return d;
    }

    static string Hash(string file)
    {
        using (var md5 = MD5.Create())
        using (var fs = File.OpenRead(file)) {
            return BitConverter.ToString(md5.ComputeHash(fs)).Replace("-", "");
        }
    }
}
