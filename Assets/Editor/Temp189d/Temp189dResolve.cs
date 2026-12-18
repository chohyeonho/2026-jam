// temp: order 189 2단계(189d). 확인 편집기에서 패키지를 다시 풀고, Yarn Spinner 패키지와 어셈블리가 보이는지 189d_pkg.txt에 적는다. 끝에 치운다.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;
using UnityEngine;

static class Temp189dResolve
{
    const string Out = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/189d_pkg.txt";
    const string Marker = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/189d_resolve.marker";

    [InitializeOnLoadMethod]
    static void Hook() { EditorApplication.delayCall += Run; }

    static void W(string s) { File.AppendAllText(Out, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + s + "\n"); }

    static void Run()
    {
        try
        {
            W("시작: dataPath " + Application.dataPath);
            if (!File.Exists(Marker))
            {
                File.WriteAllText(Marker, DateTime.Now.ToString("o"));
                W("Client.Resolve 부름");
                Client.Resolve();
            }
            else
            {
                W("Resolve는 이미 불렀다(표지 있음)");
            }

            var all = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            var yarn = all.FirstOrDefault(p => p.name == "dev.yarnspinner.unity");
            if (yarn == null)
            {
                W("dev.yarnspinner.unity: 등록 안 됨 (등록된 패키지 " + all.Length + "개)");
            }
            else
            {
                W("dev.yarnspinner.unity version " + yarn.version + " source " + yarn.source + " resolvedPath " + yarn.resolvedPath + " 폴더 있음 " + Directory.Exists(yarn.resolvedPath));
                if (yarn.errors != null) foreach (var e in yarn.errors) W("패키지 오류: " + e.message);
            }

            var asms = CompilationPipeline.GetAssemblies(AssembliesType.Editor);
            int n = 0;
            foreach (var a in asms)
            {
                if (a.name.IndexOf("Yarn", StringComparison.OrdinalIgnoreCase) < 0) continue;
                n++;
                W("어셈블리: " + a.name + " dll 있음 " + File.Exists(a.outputPath) + " (" + a.outputPath + ")");
            }
            W("Yarn 이름이 든 어셈블리 " + n + "개, 전체 " + asms.Length + "개");
        }
        catch (Exception ex)
        {
            W("예외: " + ex);
        }
    }
}
