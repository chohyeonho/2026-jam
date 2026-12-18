// order 290 temp check, branch tleft64 only, never merged.
// Follows FlowCheckShots.cs (origin/tnametag) and GameOverSpotCrop.cs (fix/gameover-white-spots d46df0b) of this repository.
// call: unity-test <worktree> EditMode Left64Shots TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BeforeJam.Core;
using BeforeJam.Flow;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Yarn.Unity;

public class Left64Shots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const int Zoom = 4;

    // ---------- shared ----------

    static string Head()
    {
        try
        {
            string git = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ".git");
            string dir = git;
            if (File.Exists(git))
            {
                string t = File.ReadAllText(git).Trim();
                if (t.StartsWith("gitdir:")) dir = t.Substring(7).Trim();
            }
            string head = File.ReadAllText(Path.Combine(dir, "HEAD")).Trim();
            return head.Length >= 40 && !head.StartsWith("ref:") ? head.Substring(0, 7) : head;
        }
        catch (Exception e) { return "HEAD unread: " + e.Message; }
    }

    static Color32[] Load(string path, out int w, out int h)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(path)), "LoadImage " + path);
        w = tex.width; h = tex.height;
        Color32[] p = tex.GetPixels32();
        UnityEngine.Object.DestroyImmediate(tex);
        return p;
    }

    static void Save(string path, Color32[] p, int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(p);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    static Color32 Checker(int ox, int oy)
    {
        bool dark = ((ox / 16) + (oy / 16)) % 2 == 0;
        return dark ? new Color32(30, 30, 40, 255) : new Color32(70, 60, 90, 255);
    }

    static Color32 Over(Color32 c, Color32 under)
    {
        float a = c.a / 255f;
        return new Color32((byte)(c.r * a + under.r * (1 - a)), (byte)(c.g * a + under.g * (1 - a)), (byte)(c.b * a + under.b * (1 - a)), 255);
    }

    static string Px(Color32 c) => $"rgba({c.r},{c.g},{c.b},{c.a})";
    static int Mn(Color32 c) => Math.Min(c.r, Math.Min(c.g, c.b));
    static int Mx(Color32 c) => Math.Max(c.r, Math.Max(c.g, c.b));

    // crop x0..x1, y0..y1 (top-based, source pixels) of p, zoomed, over a checker, with outlines (top-based source boxes) drawn in color.
    static void Crop(Color32[] p, int w, int h, int x0, int y0, int x1, int y1, int zoom, List<RectInt> boxes, Color32 line, string path)
    {
        x0 = Mathf.Clamp(x0, 0, w - 1); x1 = Mathf.Clamp(x1, x0 + 1, w);
        y0 = Mathf.Clamp(y0, 0, h - 1); y1 = Mathf.Clamp(y1, y0 + 1, h);
        int ow = (x1 - x0) * zoom, oh = (y1 - y0) * zoom;
        var o = new Color32[ow * oh];
        for (int oy = 0; oy < oh; oy++)
            for (int ox = 0; ox < ow; ox++)
            {
                int sx = x0 + ox / zoom, sy = y0 + oy / zoom;
                o[(oh - 1 - oy) * ow + ox] = Over(p[(h - 1 - sy) * w + sx], Checker(ox, oy));
            }
        foreach (RectInt b in boxes)
        {
            int bx0 = (b.xMin - x0) * zoom - 1, bx1 = (b.xMax - x0) * zoom, by0 = (b.yMin - y0) * zoom - 1, by1 = (b.yMax - y0) * zoom;
            for (int x = bx0; x <= bx1; x++) { Dot(o, ow, oh, x, by0, line); Dot(o, ow, oh, x, by1, line); }
            for (int y = by0; y <= by1; y++) { Dot(o, ow, oh, bx0, y, line); Dot(o, ow, oh, bx1, y, line); }
        }
        Save(path, o, ow, oh);
    }

    static void Dot(Color32[] o, int ow, int oh, int x, int y, Color32 c)
    {
        if (x < 0 || y < 0 || x >= ow || y >= oh) return;
        o[(oh - 1 - y) * ow + x] = c;
    }

    class Blob { public int Count, MinX, MinY, MaxX, MaxY, FirstX, FirstY; public long R, G, B, A; }

    // 8-connected blobs of pixels where want(x, yTop) is true, inside x0..x1, y0..y1 (top-based).
    static List<Blob> Blobs(int w, int h, int x0, int y0, int x1, int y1, Func<int, int, bool> want, Color32[] p)
    {
        var seen = new bool[w * h];
        var list = new List<Blob>();
        var q = new Queue<(int, int)>();
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int s = (h - 1 - y) * w + x;
                if (seen[s] || !want(x, y)) continue;
                seen[s] = true; q.Enqueue((x, y));
                var b = new Blob { MinX = x, MaxX = x, MinY = y, MaxY = y, FirstX = x, FirstY = y };
                while (q.Count > 0)
                {
                    var (cx, cy) = q.Dequeue();
                    Color32 c = p[(h - 1 - cy) * w + cx];
                    b.Count++; b.R += c.r; b.G += c.g; b.B += c.b; b.A += c.a;
                    b.MinX = Math.Min(b.MinX, cx); b.MaxX = Math.Max(b.MaxX, cx); b.MinY = Math.Min(b.MinY, cy); b.MaxY = Math.Max(b.MaxY, cy);
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = cx + dx, ny = cy + dy;
                            if (nx < x0 || ny < y0 || nx >= x1 || ny >= y1) continue;
                            int ns = (h - 1 - ny) * w + nx;
                            if (seen[ns] || !want(nx, ny)) continue;
                            seen[ns] = true; q.Enqueue((nx, ny));
                        }
                }
                list.Add(b);
            }
        list.Sort((a, b) => b.Count.CompareTo(a.Count));
        return list;
    }

    static string BlobLine(Blob b, int h)
    {
        int bw = b.MaxX - b.MinX + 1, bh = b.MaxY - b.MinY + 1;
        return $"{b.Count} 픽셀, x {b.MinX}, y(위 기준) {b.MinY}, 너비 {bw}, 높이 {bh}; y(아래 기준) {h - 1 - b.MaxY}..{h - 1 - b.MinY}; 첫 점 ({b.FirstX},{b.FirstY} 위 기준)"
            + $", 평균 rgba({b.R / b.Count},{b.G / b.Count},{b.B / b.Count},{b.A / b.Count})";
    }

    // ---------- 2. the cat's tail side ----------

    [Test]
    public void CatEdge()
    {
        string path = Path.Combine(Application.dataPath, "Art/Stage/VN/Cat_normal.png");
        Color32[] p = Load(path, out int w, out int h);
        var sb = new StringBuilder();
        sb.AppendLine(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine($"Cat_normal.png {w}x{h} (파일은 읽기만 했다). 좌표는 원본 픽셀, x 는 왼쪽에서, y 는 위 기준과 아래 기준을 함께 적는다.");
        Func<int, int, Color32> at = (x, y) => p[(h - 1 - y) * w + x];

        // the fur purple: mean of opaque pixels whose blue leads
        long pr = 0, pg = 0, pb = 0, pn = 0;
        foreach (Color32 c in p)
            if (c.a >= 200 && c.b > c.r + 10 && c.b > c.g + 20) { pr += c.r; pg += c.g; pb += c.b; pn++; }
        Color32 purple = pn > 0 ? new Color32((byte)(pr / pn), (byte)(pg / pn), (byte)(pb / pn), 255) : new Color32(150, 100, 200, 255);
        sb.AppendLine($"털 보라색(파랑이 앞선 불투명 픽셀 {pn} 개의 평균): {Px(purple)}");

        // edge band: within R pixels of a (near) transparent pixel, via an integral image
        const int R = 8;
        var sum = new int[(w + 1) * (h + 1)];
        for (int y = 0; y < h; y++)
        {
            int row = 0;
            for (int x = 0; x < w; x++)
            {
                row += at(x, y).a < 16 ? 1 : 0;
                sum[(y + 1) * (w + 1) + x + 1] = sum[y * (w + 1) + x + 1] + row;
            }
        }
        Func<int, int, bool> nearEdge = (x, y) =>
        {
            int ax = Math.Max(0, x - R), ay = Math.Max(0, y - R), bx = Math.Min(w, x + R + 1), by = Math.Min(h, y + R + 1);
            int n = sum[by * (w + 1) + bx] - sum[ay * (w + 1) + bx] - sum[by * (w + 1) + ax] + sum[ay * (w + 1) + ax];
            return n > 0;
        };
        Func<Color32, int> dist = c => Math.Abs(c.r - purple.r) + Math.Abs(c.g - purple.g) + Math.Abs(c.b - purple.b);
        // warm: brown, orange, cream: red over blue, green not under blue, and far from the fur purple
        Func<int, int, bool> warm = (x, y) =>
        {
            Color32 c = at(x, y);
            return c.a >= 40 && c.r - c.b >= 20 && c.g >= c.b - 5 && dist(c) >= 90 && nearEdge(x, y);
        };
        sb.AppendLine($"기준: 오른쪽 절반(x {w / 2}..{w - 1}), 투명(알파 16 미만) 픽셀에서 {R} 픽셀 안, 알파 40 이상, 빨강-파랑 20 이상, 초록이 파랑보다 5 넘게 낮지 않음, 털 보라와 RGB 거리 합 90 이상, 8방향 이음.");

        List<Blob> all = Blobs(w, h, w / 2, 0, w, h, warm, p);
        var big = all.FindAll(b => b.Count >= 6);
        sb.AppendLine($"덩어리 {all.Count} 개, 6 픽셀 이상 {big.Count} 개:");
        int k = 0;
        foreach (Blob b in big) { if (++k > 40) { sb.AppendLine("... 40 개 넘음"); break; } sb.AppendLine($"  {k}. " + BlobLine(b, h)); }
        int small = 0; foreach (Blob b in all) if (b.Count < 6) small += b.Count;
        sb.AppendLine($"6 픽셀 미만 덩어리의 픽셀 합: {small}");

        int x0, y0, x1, y1;
        var boxes = new List<RectInt>();
        if (big.Count > 0)
        {
            x0 = w; y0 = h; x1 = 0; y1 = 0;
            int used = 0;
            foreach (Blob b in big)
            {
                if (++used > 40) break;
                x0 = Math.Min(x0, b.MinX); y0 = Math.Min(y0, b.MinY); x1 = Math.Max(x1, b.MaxX + 1); y1 = Math.Max(y1, b.MaxY + 1);
                boxes.Add(new RectInt(b.MinX, b.MinY, b.MaxX - b.MinX + 1, b.MaxY - b.MinY + 1));
            }
            x0 -= 24; y0 -= 24; x1 += 24; y1 += 24;
        }
        else { x0 = w * 3 / 4; y0 = h / 4; x1 = w; y1 = h * 3 / 4; }
        x0 = Mathf.Clamp(x0, 0, w - 1); y0 = Mathf.Clamp(y0, 0, h - 1); x1 = Mathf.Clamp(x1, x0 + 1, w); y1 = Mathf.Clamp(y1, y0 + 1, h);
        int zoom = Zoom;
        int longest = Math.Max(x1 - x0, y1 - y0);
        if (longest * zoom > 3200) zoom = Math.Max(1, 3200 / longest);
        Crop(p, w, h, x0, y0, x1, y1, zoom, boxes, new Color32(0, 255, 0, 255), Folder + "cat_edge_left.png");
        sb.AppendLine($"cat_edge_left.png: 자른 자리 x {x0}..{x1}, y(위 기준) {y0}..{y1}, {zoom}배, 덩어리 둘레를 초록 네모로 그렸다, 투명은 체크무늬.");
        File.WriteAllText(Folder + "cat_edge_기록.txt", sb.ToString());
    }

    // ---------- 3. the game over floor ----------

    [Test]
    public void GameOverFloor()
    {
        string vn = Path.Combine(Application.dataPath, "Art/Stage/VN/");
        Color32[] p = Load(vn + "End_GameOver_Clear.png", out int w, out int h);
        int ow = 0, oh = 0;
        Color32[] orig = null;
        if (File.Exists(vn + "End_GameOver.png")) orig = Load(vn + "End_GameOver.png", out ow, out oh);
        float sx = w / 1920f, sy = h / 1080f;
        var sb = new StringBuilder();
        sb.AppendLine(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine($"End_GameOver_Clear.png {w}x{h}, 원본 End_GameOver.png " + (orig != null ? $"{ow}x{oh}" : "없음") + $". 1920x1080 좌표를 x {sx:0.###}배, y {sy:0.###}배로 옮겼다. y 는 위 기준.");
        var names = new[] { "신발 오른쪽", "앞치마 끝 아래(오른손 곁)" };
        var screen = new[] { new RectInt(1320, 880, 70, 50), new RectInt(1300, 990, 60, 40) };
        var boxes = new List<RectInt>();
        int ux0 = w, uy0 = h, ux1 = 0, uy1 = 0;
        for (int r = 0; r < screen.Length; r++)
        {
            int x0 = Mathf.RoundToInt(screen[r].xMin * sx), x1 = Mathf.RoundToInt(screen[r].xMax * sx);
            int y0 = Mathf.RoundToInt(screen[r].yMin * sy), y1 = Mathf.RoundToInt(screen[r].yMax * sy);
            x0 = Mathf.Clamp(x0, 0, w - 1); x1 = Mathf.Clamp(x1, x0 + 1, w); y0 = Mathf.Clamp(y0, 0, h - 1); y1 = Mathf.Clamp(y1, y0 + 1, h);
            boxes.Add(new RectInt(x0, y0, x1 - x0, y1 - y0));
            ux0 = Math.Min(ux0, x0); uy0 = Math.Min(uy0, y0); ux1 = Math.Max(ux1, x1); uy1 = Math.Max(uy1, y1);
            int total = 0, a0 = 0, aMid = 0, aFull = 0, white = 0, semiGray = 0, opaqueGray = 0;
            long R = 0, G = 0, B = 0, A = 0, n = 0, oR = 0, oG = 0, oB = 0, oN = 0, oWhite = 0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    Color32 c = p[(h - 1 - y) * w + x];
                    total++;
                    if (c.a == 0) a0++; else if (c.a < 200) aMid++; else aFull++;
                    int sat = Mx(c) - Mn(c);
                    if (c.a > 0) { R += c.r; G += c.g; B += c.b; A += c.a; n++; }
                    if (c.a >= 200 && Mn(c) >= 200 && sat <= 30) white++;
                    if (c.a > 0 && c.a < 200 && sat <= 30) semiGray++;
                    if (c.a >= 200 && sat <= 30 && Mn(c) >= 60 && Mn(c) < 200) opaqueGray++;
                    if (orig != null)
                    {
                        int ox = Mathf.Clamp(x * ow / w, 0, ow - 1), oy = Mathf.Clamp(y * oh / h, 0, oh - 1);
                        Color32 o = orig[(oh - 1 - oy) * ow + ox];
                        oR += o.r; oG += o.g; oB += o.b; oN++;
                        if (Mn(o) >= 200 && Mx(o) - Mn(o) <= 30) oWhite++;
                    }
                }
            sb.AppendLine($"[{names[r]}] 화면 x {screen[r].xMin}-{screen[r].xMax} y {screen[r].yMin}-{screen[r].yMax} → 그림 x {x0}..{x1}, y {y0}..{y1}, {total} 픽셀");
            sb.AppendLine($"  알파 0: {a0}, 알파 1-199: {aMid}, 알파 200 이상: {aFull}");
            sb.AppendLine("  알파가 있는 픽셀 평균: " + (n > 0 ? $"rgba({R / n},{G / n},{B / n},{A / n})" : "없음"));
            sb.AppendLine($"  불투명 흰색(알파 200+, 가장 어두운 색 200+, 색 차 30 이하): {white}; 반투명 회색(알파 1-199, 색 차 30 이하): {semiGray}; 불투명 회색(가장 어두운 색 60-199): {opaqueGray}");
            if (oN > 0) sb.AppendLine($"  원본 같은 자리 평균 rgb({oR / oN},{oG / oN},{oB / oN}), 원본 흰색 픽셀 {oWhite}");
            sb.Append("  표본(5x5, 위 기준 좌표):");
            for (int j = 0; j < 5; j++)
                for (int i = 0; i < 5; i++)
                {
                    int x = x0 + (x1 - x0 - 1) * i / 4, y = y0 + (y1 - y0 - 1) * j / 4;
                    sb.Append($" ({x},{y}){Px(p[(h - 1 - y) * w + x])}");
                }
            sb.AppendLine();

            // grayish or whitish blobs (no black outline) around the place
            int bx0 = Math.Max(0, x0 - 40), by0 = Math.Max(0, y0 - 40), bx1 = Math.Min(w, x1 + 40), by1 = Math.Min(h, y1 + 40);
            Func<int, int, bool> mark = (x, y) => { Color32 c = p[(h - 1 - y) * w + x]; return c.a > 0 && Mx(c) - Mn(c) <= 40 && Mn(c) >= 90; };
            List<Blob> bl = Blobs(w, h, bx0, by0, bx1, by1, mark, p);
            sb.AppendLine($"  둘레 40 픽셀까지 넓혀 본 회색·흰색 덩어리(알파 있음, 색 차 40 이하, 가장 어두운 색 90 이상) {bl.Count} 개, 큰 것부터:");
            int k = 0;
            foreach (Blob b in bl) { if (b.Count < 6 || ++k > 12) break; sb.AppendLine("    " + BlobLine(b, h)); }
        }
        int cx0 = ux0 - 40, cy0 = uy0 - 40, cx1 = ux1 + 40, cy1 = uy1 + 40;
        Crop(p, w, h, cx0, cy0, cx1, cy1, Zoom, boxes, new Color32(255, 0, 0, 255), Folder + "gameover_floor.png");
        sb.AppendLine($"gameover_floor.png: 그림 x {Math.Max(0, cx0)}..{Math.Min(w, cx1)}, y {Math.Max(0, cy0)}..{Math.Min(h, cy1)}, {Zoom}배, 잰 자리 둘을 빨간 네모로, 투명은 체크무늬.");
        File.WriteAllText(Folder + "gameover_floor_기록.txt", sb.ToString());
    }

    // ---------- 1. the 이정 name tag ----------

    static object Get(object o, string name)
    {
        if (o == null) return null;
        Type t = o.GetType();
        while (t != null)
        {
            PropertyInfo p = t.GetProperty(name, Any | BindingFlags.DeclaredOnly);
            if (p != null) { try { return p.GetValue(o); } catch (Exception) { return null; } }
            FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
            if (f != null) return f.GetValue(o);
            t = t.BaseType;
        }
        return null;
    }

    static IEnumerator Wait(double seconds)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < seconds) yield return null;
    }

    static IEnumerator WaitFor(Func<bool> done, double max)
    {
        double began = EditorApplication.timeSinceStartup;
        while (!done() && EditorApplication.timeSinceStartup - began < max) yield return null;
    }

    static DialogueRunner Runner() { return UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); }

    static TMP_Text NameText()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (m != null && Get(m, "lineText") is TMP_Text && Get(m, "characterNameText") is TMP_Text n) return n;
        return null;
    }

    static string Who() { TMP_Text n = NameText(); return n != null && n.gameObject.activeInHierarchy ? n.text : ""; }

    static string Line()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (m != null && Get(m, "lineText") is TMP_Text t) return t.text;
        return "";
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "OptionItem" || !m.gameObject.activeInHierarchy) continue;
            MethodInfo pick = m.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
            if (pick != null) { try { pick.Invoke(m, null); } catch (Exception) { } }
            return;
        }
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception) { } }
    }

    [UnityTest]
    [Timeout(600000)]
    public IEnumerator NameTagShot()
    {
        string report = Folder + "이름표_기록.txt";
        var sb = new StringBuilder();
        sb.AppendLine(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        yield return WaitFor(() => UnityEngine.Object.FindFirstObjectByType<global::BeforeJam.VN.VisualNovelStage>() != null, 15);
        yield return Wait(1.5);
        VnMainMenu menu = null;
        foreach (var m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
            if (m != null && m.IsShown) menu = m;
        sb.AppendLine("stage=" + (UnityEngine.Object.FindFirstObjectByType<global::BeforeJam.VN.VisualNovelStage>() != null) + " menu shown=" + (menu != null));
        if (menu != null) menu.StartNew();
        yield return Wait(4);
        double began = EditorApplication.timeSinceStartup;
        int steps = 0;
        while (!Who().Contains("이정") && EditorApplication.timeSinceStartup - began < 200)
        {
            Next(); steps++;
            yield return Wait(0.5);
        }
        yield return Wait(2);
        TMP_Text name = NameText();
        sb.AppendLine($"steps={steps} who=[{Who()}] line=[{Line()}]");
        if (name != null)
            sb.AppendLine($"name font={(name.font != null ? name.font.name : "(none)")} size={name.fontSize} auto={name.enableAutoSizing} style={name.fontStyle} color={name.color} rect={name.rectTransform.rect} screen={Screen.width}x{Screen.height}");
        string shot = Folder + "이름표_이정.png";
        try { if (File.Exists(shot)) File.Delete(shot); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(shot);
        for (int i = 0; i < 300 && !File.Exists(shot); i++) yield return null;
        yield return Wait(1);
        sb.AppendLine("shot 이름표_이정.png exists " + File.Exists(shot));
        File.WriteAllText(report, sb.ToString());
        yield return new ExitPlayMode();
    }
}
