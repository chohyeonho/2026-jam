using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;

// Temporary check, only on the work branch t140b: writes the packages, define symbols and
// Animation Sequencer and DOTween assemblies the editor holds, then resolves the manifest again.
[InitializeOnLoad]
static class Juice140PkgTmp
{
    const string OutFile = "C:/Users/robor/Documents/GitHub/DJ/tmp/juice_pkg_140.txt";

    static Juice140PkgTmp()
    {
        var sb = new StringBuilder();
        sb.AppendLine("time " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine("active target " + EditorUserBuildSettings.activeBuildTarget);
        sb.AppendLine("defines Standalone: " + PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone));
        foreach (var p in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages())
            if (!p.name.StartsWith("com.unity.modules"))
                sb.AppendLine("package " + p.name + " " + p.version + " " + p.source);
        foreach (var a in CompilationPipeline.GetAssemblies(AssembliesType.Editor))
            if (a.name.Contains("BrunoMikoski") || a.name.Contains("DOTween") || a.name.Contains("Juice"))
                sb.AppendLine("assembly " + a.name + " files " + a.sourceFiles.Length + " DOTWEEN_ENABLED " + a.defines.Contains("DOTWEEN_ENABLED"));
        File.WriteAllText(OutFile, sb.ToString());
        Client.Resolve();
    }
}
