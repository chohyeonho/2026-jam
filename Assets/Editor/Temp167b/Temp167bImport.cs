// temp: 주문 167 2a단계 일회용 스크립트. 다음 커밋에서 지운다.
// 원본 villesepp/UnityGameJamTemplate 16aa09c3e52611fe6adddb87e8118a91aa6e2182 의 02_Game.unity가
// (프리팹, 애니메이션, 머티리얼, 에셋을 거쳐) 쓰는 그림과 소리를 .meta와 함께 바이트 그대로 Mine에 들인다.
// 확인 편집기가 만든 우리 스크립트의 .meta도 Mine에 없는 것만 옮긴다. AssetDatabase.Refresh는 부르지 않는다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class Temp167bImport
{
    const string Mine = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-191602-20";
    const string Clone = @"C:\Users\robor\Documents\GitHub\DJ\tmp\clones\UnityGameJamTemplate";
    const string TempDir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\167_temp";
    static readonly char Sep = Path.DirectorySeparatorChar;
    static readonly string Marker = Path.Combine(TempDir, "167b_done.txt");
    static readonly string LogFile = Path.Combine(TempDir, "167b_script_log.txt");
    static readonly string ListFile = Path.Combine(TempDir, "167b_assets_script.txt");
    static readonly Regex GuidRx = new Regex(@"guid: ([0-9a-f]{32})");
    static readonly string[] Binary = { ".png", ".psd", ".jpg", ".jpeg", ".tga", ".gif", ".aseprite", ".wav", ".ogg", ".mp3", ".aif", ".aiff", ".flac" };
    static readonly string[] Yaml = { ".prefab", ".controller", ".anim", ".overridecontroller", ".mat", ".asset", ".spriteatlas", ".spriteatlasv2" };

    static Temp167bImport()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        if (File.Exists(Marker)) return;
        Directory.CreateDirectory(TempDir);
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        var log = new StringBuilder();
        try
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                if (EditorSceneManager.GetSceneAt(i).isDirty)
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    log.AppendLine("dirty scene dropped, not saved");
                    break;
                }
            }
            Backfill(log);
            Import(log);
        }
        catch (Exception e)
        {
            log.AppendLine("ERROR " + e);
        }
        File.WriteAllText(LogFile, log.ToString(), new UTF8Encoding(false));
    }

    static string Rel(string p) => p.Substring(Clone.Length + 1).Replace('\\', '/');
    static string MineRel(string p) => p.Substring(Mine.Length + 1).Replace('\\', '/');

    static void Backfill(StringBuilder log)
    {
        string project = Path.GetDirectoryName(Application.dataPath);
        foreach (var root in new[] { "Assets\\Scripts", "Assets\\ScriptableObjects" })
        {
            string mineRoot = Path.Combine(Mine, root);
            if (!Directory.Exists(mineRoot)) continue;
            var entries = Directory.GetFileSystemEntries(mineRoot, "*", SearchOption.AllDirectories).Append(mineRoot);
            foreach (var p in entries)
            {
                if (p.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                if (File.Exists(p + ".meta")) continue;
                string rel = p.Substring(Mine.Length + 1);
                string src = Path.Combine(project, rel) + ".meta";
                if (File.Exists(src))
                {
                    File.Copy(src, p + ".meta");
                    log.AppendLine("backfill " + MineRel(p) + ".meta");
                }
                else
                {
                    log.AppendLine("backfill missing " + MineRel(p) + ".meta");
                }
            }
        }
    }

    static bool IsYaml(string p)
    {
        using (var r = new StreamReader(p))
        {
            string l = r.ReadLine();
            return l != null && l.StartsWith("%YAML");
        }
    }

    static void Import(StringBuilder log)
    {
        string assets = Path.Combine(Clone, "Assets");
        string starter = Path.Combine(assets, "_TopDownStarter");
        var map = new Dictionary<string, string>();
        foreach (var meta in Directory.GetFiles(assets, "*.meta", SearchOption.AllDirectories))
        {
            foreach (var line in File.ReadLines(meta))
            {
                if (line.StartsWith("guid: "))
                {
                    map[line.Substring(6).Trim()] = meta.Substring(0, meta.Length - 5);
                    break;
                }
            }
        }
        var queue = new Queue<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var picked = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string start = Path.Combine(starter, "Scenes", "02_Game.unity");
        queue.Enqueue(start);
        seen.Add(start);
        while (queue.Count > 0)
        {
            string f = queue.Dequeue();
            log.AppendLine("traced " + Rel(f));
            foreach (Match m in GuidRx.Matches(File.ReadAllText(f)))
            {
                string g = m.Groups[1].Value;
                if (!map.TryGetValue(g, out var p)) continue;
                if (!p.StartsWith(starter + Sep, StringComparison.OrdinalIgnoreCase)) continue;
                string ext = Path.GetExtension(p).ToLowerInvariant();
                string sub = p.Substring(starter.Length + 1);
                bool artOrAudio = sub.StartsWith("Art" + Sep) || sub.StartsWith("Audio" + Sep);
                if (artOrAudio && Binary.Contains(ext))
                {
                    if (!picked.ContainsKey(p)) log.AppendLine("  uses " + Rel(p) + " " + g);
                    picked[p] = g;
                }
                else if (Yaml.Contains(ext) && !seen.Contains(p) && File.Exists(p) && IsYaml(p))
                {
                    seen.Add(p);
                    queue.Enqueue(p);
                }
            }
        }
        var list = new StringBuilder();
        foreach (var kv in picked)
        {
            list.AppendLine(Rel(kv.Key) + "\t" + kv.Value);
            CopyWithMeta(starter, kv.Key, log);
        }
        foreach (var info in new[] { "Art\\Art_info.txt", "Audio\\Chasersgaming\\Chasersgaming_info.txt", "Audio\\OwlishMedia\\OwlishMedia_info.txt" })
        {
            CopyWithMeta(starter, Path.Combine(starter, info), log);
        }
        File.WriteAllText(ListFile, list.ToString(), new UTF8Encoding(false));
    }

    static void CopyWithMeta(string starter, string src, StringBuilder log)
    {
        if (!File.Exists(src) || !File.Exists(src + ".meta"))
        {
            log.AppendLine("missing " + Rel(src));
            return;
        }
        string sub = src.Substring(starter.Length + 1);
        string top = sub.Substring(0, sub.IndexOf(Sep));
        string rest = sub.Substring(top.Length + 1);
        string destRoot = Path.Combine(Mine, "Assets", top, "Samples", "TopDown");
        string dest = Path.Combine(destRoot, rest);
        Directory.CreateDirectory(Path.GetDirectoryName(dest));
        EnsureFolderMetas(Path.Combine(Mine, "Assets"), destRoot, Path.GetDirectoryName(dest), Path.Combine(starter, top), log);
        if (File.Exists(dest) || File.Exists(dest + ".meta"))
        {
            log.AppendLine("exists, skipped " + MineRel(dest));
            return;
        }
        File.Copy(src, dest);
        File.Copy(src + ".meta", dest + ".meta");
        log.AppendLine("copied " + Rel(src) + " -> " + MineRel(dest));
    }

    static void EnsureFolderMetas(string assetsDir, string destRoot, string destDir, string srcTop, StringBuilder log)
    {
        string relPath = destDir.Substring(assetsDir.Length).Trim(Sep);
        string d = assetsDir;
        foreach (var part in relPath.Split(Sep))
        {
            d = Path.Combine(d, part);
            if (File.Exists(d + ".meta")) continue;
            string srcMeta = null;
            if (d.StartsWith(destRoot + Sep, StringComparison.OrdinalIgnoreCase))
                srcMeta = srcTop + d.Substring(destRoot.Length) + ".meta";
            if (srcMeta != null && File.Exists(srcMeta))
            {
                File.Copy(srcMeta, d + ".meta");
                log.AppendLine("folder meta from source " + Rel(srcMeta) + " -> " + MineRel(d) + ".meta");
            }
            else
            {
                File.WriteAllText(d + ".meta", "fileFormatVersion: 2\nguid: " + Guid.NewGuid().ToString("N") + "\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n", new UTF8Encoding(false));
                log.AppendLine("folder meta new " + MineRel(d) + ".meta");
            }
        }
    }
}
