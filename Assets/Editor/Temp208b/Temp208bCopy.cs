// temp: order 208 step 1 only. Copies Cinemachine 3D sample files byte for byte from the clone into the worker worktree. Never merged.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Temp208bCopy
{
    const string Mine = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-191833-22";
    const string Clone = @"C:\Users\robor\Documents\GitHub\DJ\tmp\clones\com.unity.cinemachine\com.unity.cinemachine";
    const string Report = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\208b_copy.txt";

    static readonly string[] Names =
    {
        "Player.prefab", "Animated Cameron.prefab",
        "SimplePlayerController.cs", "SimplePlayerAnimator.cs", "SimplePlayerAimController.cs", "AimCameraRig.cs", "CursorLockManager.cs",
        "Cameron_Model.fbx", "CameronSimpleController.controller",
        "Cameron@Idle.fbx", "Cameron@Walk.fbx", "Cameron@Run.fbx", "Cameron@Jump.fbx", "Cameron@StrafeLeft.fbx", "Cameron@StrafeRight.fbx",
        "Cameron_Material.mat", "Cameron_Material_Base_Color.png",
    };

    static readonly Regex GuidRe = new Regex(@"guid: ([0-9a-f]{32})");

    static Temp208bCopy()
    {
        if (File.Exists(Report + ".done2")) return;
        var log = new StringBuilder();
        try { Run(log); }
        catch (Exception e) { log.AppendLine("ERROR " + e); }
        File.WriteAllText(Report, log.ToString(), new UTF8Encoding(false));
        File.WriteAllText(Report + ".done2", "once");
        EditorApplication.delayCall += () =>
        {
            if (SceneManager.GetActiveScene().isDirty)
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        };
    }

    static string OwnGuid(string meta)
    {
        if (!File.Exists(meta)) return "(no meta)";
        foreach (var line in File.ReadLines(meta).Take(4))
        {
            var m = GuidRe.Match(line);
            if (m.Success) return m.Groups[1].Value;
        }
        return "(no guid)";
    }

    static bool IsYaml(string f)
    {
        var buf = new byte[5];
        using (var s = File.OpenRead(f)) { if (s.Read(buf, 0, 5) < 5) return false; }
        return Encoding.ASCII.GetString(buf) == "%YAML";
    }

    static void WriteMeta(string meta, string body, StringBuilder log)
    {
        if (File.Exists(meta)) { log.AppendLine("KEPT " + meta + " guid " + OwnGuid(meta)); return; }
        var g = Guid.NewGuid().ToString("N");
        File.WriteAllText(meta, "fileFormatVersion: 2\nguid: " + g + "\n" + body, new UTF8Encoding(false));
        log.AppendLine("NEWMETA " + meta + " guid " + g);
    }

    const string FolderBody = "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n";
    const string TextBody = "TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n";

    static void Run(StringBuilder log)
    {
        string src = Path.Combine(Clone, "Samples~");
        string samples = Path.Combine(Mine, "Assets", "Samples");
        string dst = Path.Combine(samples, "Cinemachine3D");
        Directory.CreateDirectory(dst);
        WriteMeta(samples + ".meta", FolderBody, log);
        WriteMeta(dst + ".meta", FolderBody, log);

        var map = new Dictionary<string, string>();
        foreach (var meta in Directory.GetFiles(src, "*.meta", SearchOption.AllDirectories))
        {
            var g = OwnGuid(meta);
            if (g.Length == 32) map[g] = meta.Substring(0, meta.Length - 5);
        }
        var all = Directory.GetFiles(src, "*", SearchOption.AllDirectories).Where(f => !f.EndsWith(".meta")).ToList();

        var queue = new Queue<string>();
        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var why = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var n in Names)
        {
            var hits = all.Where(f => string.Equals(Path.GetFileName(f), n, StringComparison.OrdinalIgnoreCase)).ToList();
            var pick = hits.FirstOrDefault(h => h.Contains("Shared Assets")) ?? hits.FirstOrDefault();
            if (hits.Count != 1)
            {
                var stem = Path.GetFileNameWithoutExtension(n).Split('@').Last();
                log.AppendLine("LISTNOTE " + n + " hits " + hits.Count + ": " + string.Join(" | ", hits.Select(h => h.Substring(src.Length + 1)))
                    + " ; similar: " + string.Join(" | ", all.Where(f => Path.GetFileName(f).IndexOf(stem, StringComparison.OrdinalIgnoreCase) >= 0).Select(f => f.Substring(src.Length + 1))));
            }
            if (pick != null && listed.Add(pick)) queue.Enqueue(pick);
        }

        var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var outside = new SortedDictionary<string, SortedSet<string>>();
        while (queue.Count > 0)
        {
            var f = queue.Dequeue();
            if (!done.Add(f)) continue;
            var rel = f.Substring(src.Length + 1);
            var to = Path.Combine(dst, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            File.Copy(f, to, true);
            if (File.Exists(f + ".meta")) File.Copy(f + ".meta", to + ".meta", true);
            for (var d = Path.GetDirectoryName(f); d.Length > src.Length; d = Path.GetDirectoryName(d))
            {
                var toMeta = Path.Combine(dst, d.Substring(src.Length + 1)) + ".meta";
                if (File.Exists(d + ".meta") && !File.Exists(toMeta))
                {
                    File.Copy(d + ".meta", toMeta);
                    log.AppendLine("FOLDER " + d.Substring(src.Length + 1) + " guid " + OwnGuid(d + ".meta"));
                }
            }
            var own = OwnGuid(f + ".meta");
            log.AppendLine((listed.Contains(f) ? "LISTED " : "EXTRA ") + rel + " guid " + own + (listed.Contains(f) ? "" : " via " + why[f]));

            var texts = new List<string> { f + ".meta" };
            if (IsYaml(f)) texts.Add(f);
            foreach (var t in texts)
            {
                if (!File.Exists(t)) continue;
                foreach (Match m in GuidRe.Matches(File.ReadAllText(t)))
                {
                    var g = m.Groups[1].Value;
                    if (g == own) continue;
                    if (map.TryGetValue(g, out var p) && File.Exists(p))
                    {
                        if (!done.Contains(p) && !why.ContainsKey(p) && !listed.Contains(p)) { why[p] = rel; queue.Enqueue(p); }
                    }
                    else
                    {
                        if (!outside.TryGetValue(g, out var set)) outside[g] = set = new SortedSet<string>();
                        set.Add(rel);
                    }
                }
            }
        }
        foreach (var kv in outside) log.AppendLine("OUTSIDE " + kv.Key + " from " + string.Join(" | ", kv.Value));

        var lic = Path.Combine(Clone, "LICENSE.md");
        File.Copy(lic, Path.Combine(dst, "LICENSE.md"), true);
        log.AppendLine("LICENSE copied " + new FileInfo(lic).Length + " bytes");
        WriteMeta(Path.Combine(dst, "LICENSE.md.meta"), TextBody, log);
        WriteMeta(Path.Combine(dst, "SOURCE.md.meta"), TextBody, log);
        log.AppendLine("DONE " + done.Count + " files");
    }
}
