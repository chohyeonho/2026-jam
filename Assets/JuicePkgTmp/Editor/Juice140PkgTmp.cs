using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;

// Temporary check, only on the work branches t140b/t140c: writes the packages, define symbols and
// Animation Sequencer and DOTween assemblies the editor holds, the Animation Sequencer package's
// resolved path and the asmdef files under it, then resolves the manifest again.
[InitializeOnLoad]
static class Juice140PkgTmp
{
    const string OutFile = "C:/Users/robor/Documents/GitHub/DJ/tmp/juice_pkg_140.txt";
    const string RunMark = "run 140c-2";

    static Juice140PkgTmp()
    {
        var sb = new StringBuilder();
        sb.AppendLine(RunMark);
        sb.AppendLine("time " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine("active target " + EditorUserBuildSettings.activeBuildTarget);
        sb.AppendLine("defines Standalone: " + PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone));
        foreach (var p in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages())
        {
            if (p.name.StartsWith("com.unity.modules")) continue;
            sb.AppendLine("package " + p.name + " " + p.version + " " + p.source);
            if (!p.name.Contains("animationsequencer")) continue;
            sb.AppendLine("  resolvedPath " + p.resolvedPath + " exists " + Directory.Exists(p.resolvedPath));
            if (!Directory.Exists(p.resolvedPath)) continue;
            sb.AppendLine("  file count " + Directory.GetFiles(p.resolvedPath, "*", SearchOption.AllDirectories).Length);
            foreach (var f in Directory.GetFiles(p.resolvedPath, "*.asmdef", SearchOption.AllDirectories))
                sb.AppendLine("  asmdef " + f);
            var runtime = Path.Combine(p.resolvedPath, "Scripts", "Runtime");
            sb.AppendLine("  Scripts/Runtime exists " + Directory.Exists(runtime));
            if (Directory.Exists(runtime))
                foreach (var f in Directory.GetFiles(runtime, "*.asmdef"))
                {
                    sb.AppendLine("  runtime asmdef " + f);
                    sb.AppendLine(File.ReadAllText(f));
                }
        }
        var editorAssemblies = CompilationPipeline.GetAssemblies(AssembliesType.Editor);
        foreach (var a in editorAssemblies)
            if (a.name.Contains("BrunoMikoski") || a.name.Contains("DOTween") || a.name.Contains("Juice"))
                sb.AppendLine("assembly " + a.name + " files " + a.sourceFiles.Length + " DOTWEEN_ENABLED " + a.defines.Contains("DOTWEEN_ENABLED"));
        sb.AppendLine("BrunoMikoski assembly seen " + editorAssemblies.Any(a => a.name.Contains("BrunoMikoski")));
        File.WriteAllText(OutFile, sb.ToString());
        Client.Resolve();
    }
}
