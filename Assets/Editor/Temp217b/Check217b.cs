// temp: order 217b. Works out again, on this commit, whether DOTween opens its
// 'New Version of DOTween Imported' window, from the conditions in DOTween's source:
// Autorun.cs:18-31 opens it on every editor update while the DOTweenUpgradeManager assembly is loaded,
// EditorUtils.cs:139-142 calls setup required while DOTweenUpgradeManager.* files are in the Editor folder,
// and Autorun -> ASMDEFManager.ApplyASMDEFSettings (ASMDEFManager.cs:61-70) deletes the Modules asmdef when createASMDEF is false.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

[InitializeOnLoad]
static class Check217b
{
    const string OrderDir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
    static readonly string OutPath = Path.Combine(OrderDir, "217b_check.txt");
    static readonly string Marker = Path.Combine(OrderDir, "217b.marker");
    static bool _exitAsked;

    static Check217b()
    {
        EditorApplication.delayCall += Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (File.Exists(Marker)) { EditorApplication.update -= Tick; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) {
            if (EditorApplication.isPlaying && !_exitAsked) { _exitAsked = true; EditorApplication.ExitPlaymode(); }
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        File.WriteAllText(Marker, DateTime.Now.ToString("o"));
        var sb = new StringBuilder();
        try { Run(sb); } catch (Exception e) { sb.AppendLine("EXCEPTION " + e); }
        File.WriteAllText(OutPath, sb.ToString());
    }

    static void Run(StringBuilder sb)
    {
        string check = Directory.GetCurrentDirectory();
        sb.AppendLine("== 217b check " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " in " + check);
        sb.AppendLine("DOTween.Version: " + DG.Tweening.DOTween.Version);
        string editorDir = Path.Combine(check, "Assets/Plugins/Demigiant/DOTween/Editor");
        string[] um = Directory.GetFiles(editorDir, "DOTweenUpgradeManager.*");
        sb.AppendLine("DOTweenUpgradeManager.* files in Editor folder: " + um.Length + (um.Length > 0 ? " (" + string.Join(", ", um.Select(Path.GetFileName)) + ")" : ""));
        bool asmLoaded = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "DOTweenUpgradeManager");
        Type autorun = Type.GetType("DG.DOTweenUpgradeManager.Autorun, DOTweenUpgradeManager");
        sb.AppendLine("DOTweenUpgradeManager assembly loaded: " + asmLoaded + ", Autorun type found: " + (autorun != null));

        Assembly ed = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "DOTweenEditor");
        Type eu = ed.GetType("DG.DOTweenEditor.EditorUtils");
        object req = eu.GetMethod("DOTweenSetupRequired", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
        sb.AppendLine("EditorUtils.DOTweenSetupRequired(): " + req);

        string settingsPath = "Assets/Resources/DOTweenSettings.asset";
        var src = AssetDatabase.LoadAssetAtPath<DG.Tweening.Core.DOTweenSettings>(settingsPath);
        if (src == null) sb.AppendLine("settings: none at " + settingsPath);
        else {
            var m = src.modules;
            sb.AppendLine("settings " + settingsPath + ": createASMDEF=" + src.createASMDEF + " audio=" + m.audioEnabled + " physics=" + m.physicsEnabled
                + " physics2D=" + m.physics2DEnabled + " sprite=" + m.spriteEnabled + " ui=" + m.uiEnabled + " uiToolkit=" + m.uiToolkitEnabled + " tmp=" + m.textMeshProEnabled);
        }
        bool asmdef = File.Exists(Path.Combine(check, "Assets/Plugins/Demigiant/DOTween/Modules/DOTween.Modules.asmdef"));
        sb.AppendLine("Modules/DOTween.Modules.asmdef present: " + asmdef);
        foreach (NamedBuildTarget nbt in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.WebGL }) {
            sb.AppendLine("defines " + nbt.TargetName + ": " + PlayerSettings.GetScriptingDefineSymbols(nbt));
        }
        Type uses = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Uses217b")).FirstOrDefault(t => t != null);
        sb.AppendLine("Uses217b compiled into: " + (uses == null ? "(not found)" : uses.Assembly.GetName().Name));

        bool opens = um.Length > 0 || autorun != null;
        sb.AppendLine("verdict: the window " + (opens ? "OPENS" : "does not open"));
        sb.AppendLine("why: Autorun (Autorun.cs:18-31) lives only in DOTweenUpgradeManager.dll; " + (opens
            ? "its files or assembly are still here, so it opens the window every update"
            : "its files are gone and its assembly is not loaded, so nothing opens the window"));
        bool asmdefSafe = autorun == null || (src != null && src.createASMDEF);
        sb.AppendLine("Modules asmdef safe from ApplyASMDEFSettings: " + asmdefSafe + " (Autorun absent, or createASMDEF true so Setup keeps it)");
    }
}
