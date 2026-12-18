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

        File.WriteAllText(Dir + "게임오버_얼룩_기록.txt", sb.ToString());
        Debug.Log(sb.ToString());
    }
}
