// 주문 188용 임시 편집기 스크립트. 검사 편집기에서 한 번 돌고 Assets/Order188Temp 를 스스로 지운다.
// 다음 커밋에서 저장소에서도 지운다. 기록: C:\Users\robor\Documents\GitHub\DJ\tmp\order188_temp\setup_log.txt
// 원본: Galmuri11 https://github.com/quiple/galmuri 커밋 71e1cacf1437a11220307120e63e30bc275312d4 dist/Galmuri11.ttf (SIL OFL 1.1)
//       Neo둥근모 https://github.com/neodgm/neodgm 커밋 cbe9a3c6b7067c62612570ee1261b39a31e5061b 의 최신 릴리스 neodgm.ttf (OFL 1.1)
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

static class Order188FontSetup
{
    const string Worktree = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-173225-52";
    const string TempDir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\order188_temp";
    const string RemovedDir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\order188_removed";
    const string LogPath = TempDir + @"\setup_log.txt";
    const string GalmuriClone = @"C:\Users\robor\Documents\GitHub\DJ\tmp\clones\galmuri";
    const string NeodgmClone = @"C:\Users\robor\Documents\GitHub\DJ\tmp\clones\neodgm";
    const string FontsDir = "Assets/Art/Core/Fonts";
    const string NanumAssetGuid = "aaabccae9f35c7a43abbe46f0431cbbb";
    static readonly List<string> log = new List<string>();

    [InitializeOnLoadMethod]
    static void Schedule()
    {
        string project = Path.GetFullPath(Path.GetDirectoryName(Application.dataPath));
        // 현호님 checkout 과 이 worktree 에서는 돌지 않는다. 검사 worktree 에서만 돈다.
        if (project.Replace('/', '\\').StartsWith(Worktree, StringComparison.OrdinalIgnoreCase)) return;
        if (project.Replace('/', '\\').EndsWith(@"GitHub\before-2026-jam", StringComparison.OrdinalIgnoreCase)) return;
        if (!Directory.Exists(Worktree) || File.Exists(LogPath)) return;
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        if (File.Exists(LogPath)) return;
        Directory.CreateDirectory(TempDir);
        File.WriteAllText(LogPath, "Order188FontSetup " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n");
        try { Work(); log.Add("끝: 성공"); }
        catch (Exception e) { log.Add("실패: " + e); }
        File.AppendAllLines(LogPath, log);
        AssetDatabase.DeleteAsset("Assets/Order188Temp");
    }

    static void Work()
    {
        string project = Path.GetDirectoryName(Application.dataPath);
        log.Add("project " + project);
        log.Add("galmuri 클론 뿌리: " + string.Join(", ", Directory.GetFileSystemEntries(GalmuriClone).Select(Path.GetFileName)));
        log.Add("galmuri dist: " + string.Join(", ", Directory.GetFiles(Path.Combine(GalmuriClone, "dist")).Select(Path.GetFileName)));
        log.Add("neodgm 클론 뿌리: " + string.Join(", ", Directory.GetFileSystemEntries(NeodgmClone).Select(Path.GetFileName)));

        using (var http = new HttpClient())
        {
            http.DefaultRequestHeaders.UserAgent.ParseAdd("before-2026-jam-order188");
            ReleaseInfo(http, "quiple/galmuri");
            string neoSrc = DownloadNeodgm(http);
            string galSrc = Path.Combine(GalmuriClone, "dist", "Galmuri11.ttf");
            if (!File.Exists(galSrc)) throw new Exception("없음 " + galSrc);
            string galLic = FirstExisting(GalmuriClone, "ofl.md", "OFL.txt", "ofl.txt", "LICENSE.txt", "LICENSE", "LICENSE.md");
            string neoLic = FirstExisting(NeodgmClone, "LICENSE.txt", "OFL.txt", "LICENSE", "LICENSE.md");
            Hash("Galmuri11.ttf 원본", galSrc);
            Hash("neodgm.ttf 원본", neoSrc);
            log.Add("라이선스 원본 " + galLic + " / " + neoLic);

            string[] rel =
            {
                FontsDir + "/Galmuri11.ttf",
                FontsDir + "/NeoDunggeunmo.ttf",
                FontsDir + "/Galmuri11-OFL.txt",
                FontsDir + "/NeoDunggeunmo-OFL.txt",
            };
            string[] src = { galSrc, neoSrc, galLic, neoLic };
            Directory.CreateDirectory(Path.Combine(project, FontsDir));
            for (int i = 0; i < rel.Length; i++)
            {
                File.Copy(src[i], Path.Combine(project, rel[i]), true);
                AssetDatabase.ImportAsset(rel[i], ImportAssetOptions.ForceSynchronousImport);
            }

            string galAsset = MakeFont(rel[0], 12, "Galmuri11 Raster");
            string neoAsset = MakeFont(rel[1], 16, "NeoDunggeunmo Raster");
            AssetDatabase.SaveAssets();
            string galGuid = AssetDatabase.AssetPathToGUID(galAsset);
            string galTtfGuid = AssetDatabase.AssetPathToGUID(rel[0]);
            log.Add("GUID " + rel[0] + " " + galTtfGuid + ", " + rel[1] + " " + AssetDatabase.AssetPathToGUID(rel[1]));

            // 나눔고딕 찾기
            string nanumAsset = AssetDatabase.GUIDToAssetPath(NanumAssetGuid);
            log.Add("나눔 에셋 " + nanumAsset);
            var nanumTtfs = AssetDatabase.FindAssets("t:Font").Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.IndexOf("Nanum", StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            log.Add("나눔 TTF " + string.Join(", ", nanumTtfs));
            var nanumTtfGuids = nanumTtfs.Select(AssetDatabase.AssetPathToGUID).ToList();

            // 새 파일을 worktree 로
            foreach (string r in rel.Concat(new[] { galAsset, neoAsset }))
                CopyOut(project, r);

            // 쓰는 곳 찾기와 바꾸기 (worktree 의 파일을 바꾼다)
            var idMap = FileIdMap(Path.Combine(project, nanumAsset), Path.Combine(project, galAsset));
            foreach (var kv in idMap) log.Add("fileID " + kv.Key + " -> " + kv.Value);
            var exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".unity", ".prefab", ".asset", ".mat", ".controller", ".uss", ".json" };
            var roots = new[] { "Assets", "ProjectSettings", "Packages" };
            var removedRel = new List<string> { nanumAsset };
            removedRel.AddRange(nanumTtfs);
            foreach (string root in roots)
            {
                foreach (string file in Directory.GetFiles(Path.Combine(project, root), "*", SearchOption.AllDirectories))
                {
                    if (!exts.Contains(Path.GetExtension(file))) continue;
                    string r = file.Substring(project.Length + 1).Replace('\\', '/');
                    if (removedRel.Contains(r) || r.StartsWith("Packages/") && r != "Packages/manifest.json" && !r.StartsWith("Packages/com.")) { }
                    if (removedRel.Contains(r)) continue;
                    string text = File.ReadAllText(file);
                    bool uses = text.Contains(NanumAssetGuid) || nanumTtfGuids.Any(text.Contains);
                    if (!uses) continue;
                    string target = Path.Combine(Worktree, r);
                    string wt = File.ReadAllText(target);
                    string before = wt;
                    foreach (var kv in idMap)
                        wt = wt.Replace("fileID: " + kv.Key + ", guid: " + NanumAssetGuid, "fileID: " + kv.Value + ", guid: " + galGuid);
                    foreach (string g in nanumTtfGuids)
                        wt = wt.Replace("guid: " + g, "guid: " + galTtfGuid);
                    File.WriteAllText(target, wt);
                    log.Add("쓰는 곳 " + r + (wt != before ? " (바꿈)" : " (못 바꿈)") + (wt.Contains(NanumAssetGuid) ? " 나눔 GUID 남음" : ""));
                }
            }

            // TMP 설정의 기본 글꼴
            foreach (string guid in AssetDatabase.FindAssets("t:TMP_Settings"))
            {
                string r = AssetDatabase.GUIDToAssetPath(guid);
                string target = Path.Combine(Worktree, r);
                string wt = File.ReadAllText(target);
                Match m = Regex.Match(wt, @"m_defaultFontAsset: \{[^}]*\}");
                log.Add("TMP 설정 " + r + " 전: " + m.Value);
                wt = Regex.Replace(wt, @"m_defaultFontAsset: \{[^}]*\}", "m_defaultFontAsset: {fileID: 11400000, guid: " + galGuid + ", type: 2}");
                File.WriteAllText(target, wt);
            }

            // 나눔 사본을 두고 worktree 에서 지운다
            foreach (string r in removedRel)
            {
                foreach (string f in new[] { r, r + ".meta" })
                {
                    string from = Path.Combine(project, f);
                    string keep = Path.Combine(RemovedDir, f.Replace('/', '\\'));
                    Directory.CreateDirectory(Path.GetDirectoryName(keep));
                    File.Copy(from, keep, true);
                    string wtFile = Path.Combine(Worktree, f);
                    if (File.Exists(wtFile)) File.Delete(wtFile);
                    log.Add("뺌 " + f + " 사본 " + keep);
                }
            }

            // 검사 worktree 는 커밋 그대로 돌려 둔다
            foreach (string r in rel.Concat(new[] { galAsset, neoAsset }))
                AssetDatabase.DeleteAsset(r);
        }
    }

    static string MakeFont(string fontPath, int size, string name)
    {
        Font font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (font == null) throw new Exception("글꼴을 못 읽음 " + fontPath);
        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(font, size, 2, GlyphRenderMode.RASTER_HINTED, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (fa == null) throw new Exception("TMP 에셋을 못 만듦 " + fontPath);
        fa.name = name;
        string path = FontsDir + "/" + name + ".asset";
        AssetDatabase.CreateAsset(fa, path);
        Texture2D atlas = fa.atlasTexture;
        atlas.name = name + " Atlas";
        atlas.filterMode = FilterMode.Point;
        AssetDatabase.AddObjectToAsset(atlas, fa);
        fa.material.name = name + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        bool all = fa.HasCharacters("가나다 한글 안내 렌더러 디더 픽셀 클레이", out uint[] missing, false, true);
        log.Add(name + " 시험 글자 " + (all ? "모두 그림" : "빠짐 " + string.Join(",", (missing ?? new uint[0]).Select(c => ((char)c).ToString()))));
        fa.ClearFontAssetData(true);
        var so = new SerializedObject(fa);
        SerializedProperty clear = so.FindProperty("m_ClearDynamicDataOnBuild");
        if (clear != null) { clear.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); }
        log.Add(name + " m_ClearDynamicDataOnBuild " + (clear != null ? "켬" : "칸 없음"));
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        log.Add(name + " " + path + " guid " + AssetDatabase.AssetPathToGUID(path) + " renderMode " + fa.atlasRenderMode
            + " point " + fa.faceInfo.pointSize + " padding " + fa.atlasPadding + " atlas " + fa.atlasWidth + "x" + fa.atlasHeight
            + " population " + fa.atlasPopulationMode + " filter " + fa.atlasTexture.filterMode + " shader " + fa.material.shader.name);
        return path;
    }

    static Dictionary<string, string> FileIdMap(string oldAsset, string newAsset)
    {
        var map = new Dictionary<string, string> { { "11400000", "11400000" } };
        var oldIds = Objects(File.ReadAllText(oldAsset));
        var newIds = Objects(File.ReadAllText(newAsset));
        foreach (var kv in oldIds)
            if (newIds.TryGetValue(kv.Key, out string id) && kv.Key != "114")
                map[kv.Value] = id;
        return map;
    }

    // 클래스 번호 -> 그 클래스의 첫 fileID
    static Dictionary<string, string> Objects(string text)
    {
        var d = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(text, @"--- !u!(\d+) &(-?\d+)"))
            if (!d.ContainsKey(m.Groups[1].Value)) d[m.Groups[1].Value] = m.Groups[2].Value;
        return d;
    }

    static void CopyOut(string project, string r)
    {
        foreach (string f in new[] { r, r + ".meta" })
        {
            string to = Path.Combine(Worktree, f);
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            File.Copy(Path.Combine(project, f), to, true);
            log.Add("넣음 " + f);
        }
    }

    static void ReleaseInfo(HttpClient http, string repo)
    {
        string json = Get(http, "https://api.github.com/repos/" + repo + "/releases/latest");
        string tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
        log.Add(repo + " 최신 릴리스 " + tag + " 커밋 " + TagCommit(http, repo, tag));
    }

    static string DownloadNeodgm(HttpClient http)
    {
        string json = Get(http, "https://api.github.com/repos/neodgm/neodgm/releases/latest");
        string tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
        var urls = Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
        log.Add("neodgm/neodgm 최신 릴리스 " + tag + " 커밋 " + TagCommit(http, "neodgm/neodgm", tag));
        foreach (string u in urls) log.Add("  릴리스 파일 " + u);
        string url = urls.FirstOrDefault(u => u.EndsWith("/neodgm.ttf", StringComparison.OrdinalIgnoreCase));
        if (url == null) throw new Exception("릴리스에 neodgm.ttf 가 없음");
        byte[] bytes = Task.Run(() => http.GetByteArrayAsync(url)).Result;
        string dst = Path.Combine(TempDir, "neodgm_download", "neodgm.ttf");
        Directory.CreateDirectory(Path.GetDirectoryName(dst));
        File.WriteAllBytes(dst, bytes);
        log.Add("받음 " + url + " " + bytes.Length + " bytes");
        return dst;
    }

    static string TagCommit(HttpClient http, string repo, string tag)
    {
        try
        {
            string json = Get(http, "https://api.github.com/repos/" + repo + "/commits/" + tag);
            return Regex.Match(json, "\"sha\"\\s*:\\s*\"([0-9a-f]{40})\"").Groups[1].Value;
        }
        catch (Exception e) { return "못 읽음 " + e.Message; }
    }

    static string Get(HttpClient http, string url) => Task.Run(() => http.GetStringAsync(url)).Result;

    static string FirstExisting(string dir, params string[] names)
    {
        foreach (string n in names)
        {
            string p = Path.Combine(dir, n);
            if (File.Exists(p)) return p;
        }
        throw new Exception("라이선스 파일이 없음 " + dir);
    }

    static void Hash(string label, string path)
    {
        using (var sha = SHA256.Create())
        using (var s = File.OpenRead(path))
            log.Add(label + " " + new FileInfo(path).Length + " bytes sha256 " + BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "").ToLowerInvariant());
    }
}
#endif
