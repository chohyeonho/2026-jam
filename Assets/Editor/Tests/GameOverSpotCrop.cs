using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

// 게임 오버 화면의 이정 머리 위 왼쪽 흰 얼룩 둘이 어느 그림에서 오는지 가르는 찍기.
// 오린 그림(End_GameOver_Clear.png), 원본(End_GameOver.png), 배경(Bg_GameOver.png)의 같은 자리를 잘라 4배로 키워 찍고,
// 얼룩 자리의 알파와 색을 게임오버_얼룩_기록.txt 에 적는다.
public class GameOverSpotCrop
{
    const string Dir = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/";
    // 오린 그림 좌표(위에서 아래로)의 자를 자리.
    const int X0 = 330, X1 = 560, Y0 = 540, Y1 = 760;
    const int Zoom = 4;

    static Color32[] Load(string path, out int w, out int h)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(path)), "LoadImage " + path);
        w = tex.width; h = tex.height;
        return tex.GetPixels32();
    }

    static void Save(string path, Color32[] p, int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(p);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }

    // 오린 그림 좌표 (cx, 위에서 cy)를 크기가 다른 그림의 픽셀로.
    static Color32 At(Color32[] p, int w, int h, int refW, int refH, int cx, int cy)
    {
        int x = Mathf.Clamp(cx * w / refW, 0, w - 1);
        int y = Mathf.Clamp(cy * h / refH, 0, h - 1);
        return p[(h - 1 - y) * w + x];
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

    internal static void Crop(Color32[] p, int w, int h, int refW, int refH, bool checker, string path)
    {
        int ow = (X1 - X0) * Zoom, oh = (Y1 - Y0) * Zoom;
        var o = new Color32[ow * oh];
        for (int oy = 0; oy < oh; oy++)
            for (int ox = 0; ox < ow; ox++)
            {
                Color32 c = At(p, w, h, refW, refH, X0 + ox / Zoom, Y0 + oy / Zoom);
                o[(oh - 1 - oy) * ow + ox] = checker ? Over(c, Checker(ox, oy)) : new Color32(c.r, c.g, c.b, 255);
            }
        Save(path, o, ow, oh);
    }

    static string Px(Color32 c) => $"rgba({c.r},{c.g},{c.b},{c.a})";

    [Test]
    public void Shots()
    {
        string vn = Path.Combine(Application.dataPath, "Art/Stage/VN/");
        Color32[] clear = Load(vn + "End_GameOver_Clear.png", out int w, out int h);
        Color32[] orig = Load(vn + "End_GameOver.png", out int ow, out int oh);
        Color32[] bg = Load(vn + "Bg_GameOver.png", out int bw, out int bh);

        Crop(clear, w, h, w, h, true, Dir + "게임오버_얼룩_오린그림.png");
        Crop(orig, ow, oh, w, h, false, Dir + "게임오버_얼룩_원본.png");
        Crop(bg, bw, bh, w, h, false, Dir + "게임오버_얼룩_배경.png");

        var sb = new StringBuilder();
        sb.AppendLine($"오린 그림 {w}x{h}, 원본 {ow}x{oh}, 배경 {bw}x{bh}. 자른 자리(오린 그림, 위에서): x {X0}..{X1}, y {Y0}..{Y1}, {Zoom}배.");
        sb.AppendLine("skim 원본 후보 게임오버_투명.png: " + (File.Exists(Dir + "게임오버_투명.png") ? "있음" : "없음"));

        int n = w * h;
        Func<int, int, int> idx = (x, y) => (h - 1 - y) * w + x;
        Func<Color32, bool> pale = c =>
        {
            int mn = Math.Min(c.r, Math.Min(c.g, c.b)), mx = Math.Max(c.r, Math.Max(c.g, c.b));
            return c.a >= 200 && mn >= 200 && mx - mn <= 30;
        };
        // 자른 자리 안에서 오린 그림의 불투명하고 옅은 픽셀(가장 어두운 색 200 이상, 색 차이 30 이하, 알파 200 이상) 덩어리.
        var seen = new bool[n];
        var q = new Queue<(int, int)>();
        var dirs = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        for (int y0 = Y0; y0 < Y1; y0++)
            for (int x0 = X0; x0 < X1; x0++)
            {
                int s = idx(x0, y0);
                if (seen[s] || !pale(clear[s])) continue;
                seen[s] = true; q.Enqueue((x0, y0));
                int count = 0, minX = x0, maxX = x0, minY = y0, maxY = y0, maxSat = 0, touchClear = 0;
                long sumMin = 0, sumA = 0, sumOrigMin = 0, sx = 0, sy = 0;
                while (q.Count > 0)
                {
                    var (x, y) = q.Dequeue(); Color32 c = clear[idx(x, y)];
                    count++; sx += x; sy += y;
                    minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                    int mn = Math.Min(c.r, Math.Min(c.g, c.b)), mx = Math.Max(c.r, Math.Max(c.g, c.b));
                    sumMin += mn; sumA += c.a; maxSat = Math.Max(maxSat, mx - mn);
                    Color32 o = At(orig, ow, oh, w, h, x, y); sumOrigMin += Math.Min(o.r, Math.Min(o.g, o.b));
                    foreach (var (dx, dy) in dirs)
                    {
                        int xx = x + dx, yy = y + dy;
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                        int j = idx(xx, yy);
                        if (clear[j].a < 50) touchClear++;
                        if (!seen[j] && pale(clear[j])) { seen[j] = true; q.Enqueue((xx, yy)); }
                    }
                }
                if (count < 60) continue;
                int cx = (int)(sx / count), cy = (int)(sy / count);
                sb.AppendLine($"덩어리: 픽셀 {count}, x {minX}..{maxX}, y {minY}..{maxY}, 가운데 ({cx},{cy}), 가장 어두운 색 평균 {sumMin / count}, 색 차이 최대 {maxSat}, 알파 평균 {sumA / count}, 원본의 가장 어두운 색 평균 {sumOrigMin / count}, 투명 이웃 {touchClear}");
                sb.AppendLine($"  가운데 오린 {Px(clear[idx(cx, cy)])} 원본 {Px(At(orig, ow, oh, w, h, cx, cy))} 배경 {Px(At(bg, bw, bh, w, h, cx, cy))}");
            }

        sb.AppendLine("고정 점 (x,y 오린 그림 위에서): 오린 / 원본 / 배경");
        for (int y = Y0 + 10; y < Y1; y += 20)
            for (int x = X0 + 10; x < X1; x += 20)
                sb.AppendLine($"({x},{y}) {Px(clear[idx(x, y)])} / {Px(At(orig, ow, oh, w, h, x, y))} / {Px(At(bg, bw, bh, w, h, x, y))}");

        // 고침: 바깥과 이어지지 않은 옅은 덩어리 가운데, 둘레가 머리칼(붉은 주황과 그 짙은 선)로 둘러싸인 것만 지운다.
        // 둘레는 덩어리에서 3 픽셀 안쪽까지 넓힌 띠에서 옅은 테(가장 어두운 색 170 이상)와 투명한 곳을 뺀 픽셀이고, 덩어리가 150 픽셀 이상이고 둘레의 머리칼 색이 50% 이상이면 지운다.
        // 셔츠 깃, 소매, 이름표, 리본, 글씨 테두리는 둘레가 짙은 웃옷, 살색, 초록, 보라라서 남는다.
        sb.AppendLine("고침: 머리칼에 둘러싸인 옅은 덩어리");
        var fixedP = (Color32[])clear.Clone();
        var removedMask = new bool[n];
        var seen2 = new bool[n];
        var comp = new List<int>();
        int removedComps = 0, removedPx = 0;
        for (int s = 0; s < n; s++)
        {
            if (seen2[s] || !pale(clear[s])) continue;
            comp.Clear(); seen2[s] = true; var q2 = new Queue<int>(); q2.Enqueue(s);
            while (q2.Count > 0)
            {
                int i = q2.Dequeue(); comp.Add(i); int x = i % w, yb = i / w;
                void V(int j) { if (!seen2[j] && pale(clear[j])) { seen2[j] = true; q2.Enqueue(j); } }
                if (x > 0) V(i - 1);
                if (x < w - 1) V(i + 1);
                if (yb > 0) V(i - w);
                if (yb < h - 1) V(i + w);
            }
            if (comp.Count < 8) continue;
            var inComp = new HashSet<int>(comp);
            var ring = new HashSet<int>();
            foreach (int i in comp)
            {
                int x = i % w, yb = i / w;
                for (int dy = -3; dy <= 3; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        int xx = x + dx, yy = yb + dy;
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                        int j = yy * w + xx;
                        if (!inComp.Contains(j)) ring.Add(j);
                    }
            }
            int hairy = 0, counted = 0;
            foreach (int j in ring)
            {
                Color32 c = clear[j];
                if (c.a < 200 || Math.Min(c.r, Math.Min(c.g, c.b)) >= 170) continue;
                counted++;
                if (c.r >= 80 && c.r - c.b >= 50 && c.r - c.g >= 40 && c.g <= 160) hairy++;
            }
            float frac = counted == 0 ? 0f : hairy / (float)counted;
            // 얼굴과 손의 작은 밝은 곳(150 픽셀 아래)은 살 그늘이 머리칼 색과 닮아도 남긴다.
            bool remove = comp.Count >= 150 && counted >= 10 && frac >= 0.5f;
            int i0 = comp[0];
            if (remove || comp.Count >= 100)
                sb.AppendLine($"  {(remove ? "지움" : "남김")}: 픽셀 {comp.Count}, 첫 점 ({i0 % w},{h - 1 - i0 / w}), 둘레 머리칼 {frac:P0} ({hairy}/{counted})");
            if (!remove) continue;
            removedComps++; removedPx += comp.Count;
            foreach (int i in comp) { removedMask[i] = true; fixedP[i] = new Color32(0, 0, 0, 0); }
        }
        // 지운 곳에서 2 픽셀 안의 불투명한 경계는 흰색을 걷어 낸다(GameOverCut 의 Unwhite 와 같은 셈).
        for (int i = 0; i < n; i++)
        {
            if (removedMask[i] || fixedP[i].a < 255) continue;
            int x = i % w, yb = i / w; bool near = false;
            for (int dy = -2; dy <= 2 && !near; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int xx = x + dx, yy = yb + dy;
                    if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                    if (removedMask[yy * w + xx]) { near = true; break; }
                }
            if (near) fixedP[i] = Unwhite(clear[i]);
        }
        sb.AppendLine($"고침: 지운 덩어리 {removedComps}, 픽셀 {removedPx}");
        if (removedComps > 0)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(fixedP); tex.Apply();
            File.WriteAllBytes(Dir + "게임오버_투명_고침.png", tex.EncodeToPNG());
            Crop(fixedP, w, h, w, h, true, Dir + "게임오버_얼룩_고친뒤.png");
            sb.AppendLine("고친 뒤 얼룩 자리: " + Px(fixedP[idx(455, 663)]) + " " + Px(fixedP[idx(531, 668)]) + " " + Px(fixedP[idx(372, 756)]));
        }

        File.WriteAllText(Dir + "게임오버_얼룩_기록.txt", sb.ToString());
        Debug.Log(sb.ToString());
    }

    // 흰 종이 위 픽셀에서 흰색을 걷어 낸다: 알파 = 흰색에서 먼 정도, 색 = 흰색을 뺀 색.
    static Color32 Unwhite(Color32 c)
    {
        const float floor = 0.035f;
        int min = Math.Min(c.r, Math.Min(c.g, c.b));
        float raw = (255 - min) / 255f;
        float a = raw <= floor ? 0f : Mathf.Clamp01((raw - floor) / (1f - floor));
        if (a <= 0f) return new Color32(0, 0, 0, 0);
        float k = 255f * (1f - raw);
        byte R = (byte)Mathf.Clamp(Mathf.Round((c.r - k) / raw), 0, 255);
        byte G = (byte)Mathf.Clamp(Mathf.Round((c.g - k) / raw), 0, 255);
        byte B = (byte)Mathf.Clamp(Mathf.Round((c.b - k) / raw), 0, 255);
        return new Color32(R, G, B, (byte)Mathf.Round(a * 255f));
    }
}
