// 임시 가지 tbuildcheck 전용(order 290 빌드 점검). develop 에 합치지 않는다.
// 빌드 설정의 씬 목록(EditorBuildSettings) 그대로 StandaloneWindows64 빌드를 저장소 밖 build_check 폴더에 만들고,
// 결과(성공 여부, 오류, 경고, 크기, 든 씬, 걸린 시간)와 빌드에 빠진 것(코드가 이름으로 여는 씬, Shader.Find 와
// Resources.Load 로 부르는 것, 우리 셰이더와 글꼴이 빌드에 들었는지)을 그 폴더의 빌드_결과.txt 에 적는다.
// call: unity-test <worktree> EditMode BuildCheck290 TestName
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class BuildCheck290
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\build_check";
    static string ResultPath => Path.Combine(Folder, "빌드_결과.txt");
    static string ExePath => Path.Combine(Folder, "BeforeJam.exe");

    static readonly List<string> lines = new List<string>();
    static readonly List<string> logged = new List<string>();

    static void W(string line)
    {
        lines.Add(line);
        try { File.WriteAllText(ResultPath, string.Join("\n", lines) + "\n", new UTF8Encoding(false)); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Log) return;
        lock (logged) logged.Add(type + ": " + condition.Replace("\n", " | "));
    }

    static string Rel(string full)
    {
        string root = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/') + "/";
        string f = full.Replace('\\', '/');
        return f.StartsWith(root) ? f.Substring(root.Length) : f;
    }

    [Test]
    [Timeout(3600000)]
    public void BuildCheck290Windows()
    {
        Directory.CreateDirectory(Folder);
        lines.Clear();
        logged.Clear();
        W("빌드 점검 시작 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ", Unity " + Application.unityVersion);
        W("프로젝트: " + Path.GetDirectoryName(Application.dataPath));
        W("지금 편집기 빌드 대상: " + EditorUserBuildSettings.activeBuildTarget);

        // 1. 씬 목록
        string[] scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray();
        W("");
        W("== 씬 목록(EditorBuildSettings, 켜진 것) " + scenes.Length + "개");
        for (int i = 0; i < scenes.Length; i++)
            W("  " + i + " " + scenes[i] + (File.Exists(scenes[i]) ? "" : "  (파일 없음!)"));
        foreach (var off in EditorBuildSettings.scenes.Where(x => !x.enabled))
            W("  (꺼짐) " + off.path);
        HashSet<string> sceneNames = new HashSet<string>(scenes.Select(p => Path.GetFileNameWithoutExtension(p)));

        // 2. 코드가 이름으로 부르는 것
        var loadScene = new Regex("LoadScene(?:Async)?\\s*\\(\\s*\"([^\"]+)\"");
        var loadSceneAny = new Regex("LoadScene(?:Async)?\\s*\\(([^)]*)\\)");
        var shaderFind = new Regex("Shader\\.Find\\s*\\(\\s*\"([^\"]+)\"");
        var shaderFindAny = new Regex("Shader\\.Find\\s*\\(([^)]*)\\)");
        var resLoad = new Regex("Resources\\.Load(All)?(?:<[^>]+>)?\\s*\\(\\s*\"([^\"]*)\"");
        var resLoadAny = new Regex("Resources\\.Load(?:All)?(?:<[^>]+>)?\\s*\\(([^)]*)\\)");
        var sceneRefs = new List<string>();
        var shaderRefs = new List<KeyValuePair<string, string>>();
        var resRefs = new List<KeyValuePair<string, string>>();
        var dynamicRefs = new List<string>();
        foreach (string file in Directory.GetFiles(Application.dataPath, "*.cs", SearchOption.AllDirectories))
        {
            string rel = Rel(file);
            if (rel.Contains("/Editor/")) continue;
            string[] text = File.ReadAllLines(file);
            for (int n = 0; n < text.Length; n++)
            {
                string l = text[n];
                if (l.TrimStart().StartsWith("//")) continue;
                string at = rel + ":" + (n + 1);
                foreach (Match m in loadScene.Matches(l)) sceneRefs.Add(m.Groups[1].Value + " @ " + at);
                foreach (Match m in shaderFind.Matches(l)) shaderRefs.Add(new KeyValuePair<string, string>(m.Groups[1].Value, at));
                foreach (Match m in resLoad.Matches(l)) resRefs.Add(new KeyValuePair<string, string>((m.Groups[1].Success ? "All:" : "") + m.Groups[2].Value, at));
                foreach (Match m in loadSceneAny.Matches(l)) if (!m.Groups[1].Value.TrimStart().StartsWith("\"")) dynamicRefs.Add("LoadScene(" + m.Groups[1].Value.Trim() + ") @ " + at);
                foreach (Match m in shaderFindAny.Matches(l)) if (!m.Groups[1].Value.TrimStart().StartsWith("\"")) dynamicRefs.Add("Shader.Find(" + m.Groups[1].Value.Trim() + ") @ " + at);
                foreach (Match m in resLoadAny.Matches(l)) if (!m.Groups[1].Value.TrimStart().StartsWith("\"")) dynamicRefs.Add("Resources.Load(" + m.Groups[1].Value.Trim() + ") @ " + at);
            }
        }

        W("");
        W("== 코드가 이름으로 여는 씬 " + sceneRefs.Count + "곳");
        foreach (string r in sceneRefs)
        {
            string name = r.Substring(0, r.IndexOf(" @ "));
            W("  " + (sceneNames.Contains(name) ? "목록에 있음 " : "목록에 없음! ") + r);
        }

        // 3. 빌드
        W("");
        W("== 빌드: StandaloneWindows64, 개발 빌드 아님, " + ExePath);
        Application.logMessageReceivedThreaded += OnLog;
        DateTime began = DateTime.Now;
        BuildReport report;
        try
        {
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = ExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
        }
        finally
        {
            Application.logMessageReceivedThreaded -= OnLog;
        }
        BuildSummary sum = report.summary;
        W("결과: " + sum.result);
        W("걸린 시간: " + sum.totalTime.TotalSeconds.ToString("F1") + "초 (벽시계 " + (DateTime.Now - began).TotalSeconds.ToString("F1") + "초)");
        W("크기(summary.totalSize): " + sum.totalSize + " 바이트");
        W("오류: " + sum.totalErrors + ", 경고: " + sum.totalWarnings);
        if (Directory.Exists(Folder))
        {
            var files = Directory.GetFiles(Folder, "*", SearchOption.AllDirectories);
            long all = 0, ship = 0; int shipCount = 0;
            foreach (string f in files)
            {
                if (Path.GetFileName(f) == "빌드_결과.txt") continue;
                long len = new FileInfo(f).Length;
                all += len;
                if (f.Contains("_DoNotShip") || f.Contains("_ButDontShipItWithYourGame")) continue;
                ship += len; shipCount++;
            }
            W("폴더 크기: " + all + " 바이트 (디버그 폴더 빼면 " + ship + " 바이트, 파일 " + shipCount + "개)");
            foreach (string d in Directory.GetDirectories(Folder)) W("  폴더 " + Path.GetFileName(d));
        }

        W("");
        W("== 빌드 단계의 오류와 경고");
        foreach (BuildStep step in report.steps)
            foreach (BuildStepMessage m in step.messages)
                if (m.type != LogType.Log) W("  [" + step.name + "] " + m.type + ": " + m.content.Replace("\n", " | "));
        W("");
        W("== 빌드 동안 기록된 경고와 오류 " + logged.Count + "줄");
        lock (logged) foreach (string l in logged.Distinct()) W("  " + l);
        int shaderLines = logged.Count(l => l.IndexOf("shader", StringComparison.OrdinalIgnoreCase) >= 0);
        W("  셰이더를 말하는 줄: " + shaderLines);

        // 4. 빌드에 든 것
        var packed = new Dictionary<string, string>();
        if (report.packedAssets != null)
            foreach (var pa in report.packedAssets)
                foreach (var info in pa.contents)
                    if (!string.IsNullOrEmpty(info.sourceAssetPath) && !packed.ContainsKey(info.sourceAssetPath))
                        packed[info.sourceAssetPath] = info.type == null ? "?" : info.type.Name;
        W("");
        W("== 빌드에 든 자산 " + packed.Count + "개 (packedAssets 기준)");

        var always = new HashSet<string>();
        try
        {
            UnityEngine.Object gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
            if (gs != null)
            {
                SerializedProperty list = new SerializedObject(gs).FindProperty("m_AlwaysIncludedShaders");
                for (int i = 0; list != null && i < list.arraySize; i++)
                {
                    var sh = list.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                    if (sh != null) always.Add(sh.name);
                }
            }
        }
        catch (Exception e) { W("  Always Included 를 읽지 못함: " + e.Message); }
        W("Always Included 셰이더 " + always.Count + "개: " + string.Join(", ", always));

        W("");
        W("== 우리 셰이더(Assets 아래 .shader)");
        foreach (string guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var sh = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (sh == null) continue;
            W("  " + path + " (" + sh.name + "): " + (packed.ContainsKey(path) ? "빌드에 듦" : "빌드에 없음")
              + (path.Contains("/Resources/") ? ", Resources" : "") + (always.Contains(sh.name) ? ", Always Included" : ""));
        }

        W("");
        W("== 코드의 Shader.Find " + shaderRefs.Count + "곳");
        foreach (var r in shaderRefs)
        {
            Shader sh = Shader.Find(r.Key);
            string path = sh == null ? "(편집기에서도 못 찾음)" : AssetDatabase.GetAssetPath(sh);
            bool builtin = path.StartsWith("Resources/unity_builtin") || path.StartsWith("Library/");
            bool ok = sh != null && (always.Contains(r.Key) || path.Contains("/Resources/") || packed.ContainsKey(path) || builtin);
            W("  " + (ok ? "됨 " : "빠질 수 있음! ") + r.Key + " -> " + path + (always.Contains(r.Key) ? " [Always Included]" : "")
              + (path.Contains("/Resources/") ? " [Resources]" : "") + (packed.ContainsKey(path) ? " [빌드에 듦]" : "") + " @ " + r.Value);
        }

        W("");
        W("== 코드의 Resources.Load " + resRefs.Count + "곳");
        foreach (var r in resRefs)
        {
            bool all = r.Key.StartsWith("All:");
            string p = all ? r.Key.Substring(4) : r.Key;
            int count = all ? Resources.LoadAll(p).Length : (Resources.Load(p) != null ? 1 : 0);
            W("  " + (count > 0 ? "있음 " : "없음! ") + (all ? "LoadAll " : "") + "\"" + p + "\" (" + count + ") @ " + r.Value);
        }
        W("");
        W("== 이름을 식으로 만들어 부르는 곳(손으로 볼 것) " + dynamicRefs.Count + "곳");
        foreach (string d in dynamicRefs) W("  " + d);

        W("");
        W("== 글꼴");
        foreach (string guid in AssetDatabase.FindAssets("t:Font", new[] { "Assets" }).Concat(AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets" })).Distinct())
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            W("  " + path + ": " + (packed.ContainsKey(path) ? "빌드에 듦" : "빌드에 없음") + (path.Contains("/Resources/") ? ", Resources" : ""));
        }
        foreach (var kv in packed.Where(k => k.Value == "Font" || k.Value == "TMP_FontAsset" || k.Key.EndsWith(".ttf") || k.Key.EndsWith(".otf")))
            W("  빌드에 든 글꼴: " + kv.Key + " (" + kv.Value + ")");

        W("");
        W("== 빌드에 든 그림 " + packed.Count(k => k.Value.Contains("Texture") || k.Value == "Sprite") + "개, 셰이더 " + packed.Count(k => k.Value == "Shader") + "개");
        W("");
        W("빌드 점검 끝 " + DateTime.Now.ToString("HH:mm:ss") + ": " + sum.result);
        Assert.AreEqual(BuildResult.Succeeded, sum.result, "빌드가 성공하지 않았다. " + ResultPath + " 를 본다.");
    }
}
