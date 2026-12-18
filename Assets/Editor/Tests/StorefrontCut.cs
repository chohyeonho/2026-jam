using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 임시(합치지 않는다): 가게 앞 배경의 창틀 고침 판을 지금 판과 확대해 견주고, 고침 판을 1664x936 으로 잘라 1920x1080 으로 키운다.
// 본: origin/tmenucut 의 MenuBgCut.
public class StorefrontCut
{
    const string Dir = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/";
    const string Cur = "Assets/Art/Stage/VN/Bg_Storefront.png";
    const string Fix = Dir + "가게앞_창틀고침.png";
    const string Fix1920 = Dir + "가게앞_창틀고침_1920x1080.png";
    const string MorningV2 = Dir + "아침_가게앞_배경_v2.png";
    const string MorningV1 = Dir + "아침_가게앞_배경.png";
    const string OutStore = Dir + "창틀_견줌_가게앞.png";
    const string OutMorning = Dir + "창틀_견줌_아침.png";
    const string OutLog = Dir + "창틀_견줌_수치.txt";

    // 1672x941 기준, 위에서부터 잰 자리 (x, y, 너비, 높이)
    static readonly int[] LeftBox = { 120, 510, 220, 220 };   // 왼쪽 삼색 인형과 세로 창틀(x 약 230)
    static readonly int[] RightBox = { 1330, 510, 220, 220 }; // 오른쪽 회색 인형과 세로 창틀(x 약 1443)
    const int Zoom = 3, Gap = 8;

    class Img { public int w, h; public Color32[] p; } // p 는 위에서 아래 줄 순서

    static Img Load(string path)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
        Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(path)), "LoadImage " + path);
        var raw = tex.GetPixels32();
        var img = new Img { w = tex.width, h = tex.height, p = new Color32[tex.width * tex.height] };
        for (int y = 0; y < img.h; y++) Array.Copy(raw, (img.h - 1 - y) * img.w, img.p, y * img.w, img.w);
        return img;
    }

    static void Save(Img img, string path)
    {
        var raw = new Color32[img.w * img.h];
        for (int y = 0; y < img.h; y++) Array.Copy(img.p, y * img.w, raw, (img.h - 1 - y) * img.w, img.w);
        var t = new Texture2D(img.w, img.h, TextureFormat.RGB24, false);
        t.SetPixels32(raw);
        t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG());
    }

    static Img Crop(Img s, int x0, int y0, int cw, int ch)
    {
        var d = new Img { w = cw, h = ch, p = new Color32[cw * ch] };
        for (int y = 0; y < ch; y++) Array.Copy(s.p, (y0 + y) * s.w + x0, d.p, y * cw, cw);
        return d;
    }

    static Img Resize(Img s, int ow, int oh)
    {
        var d = new Img { w = ow, h = oh, p = new Color32[ow * oh] };
        for (int y = 0; y < oh; y++)
        {
            float fy = (y + 0.5f) * s.h / oh - 0.5f; if (fy < 0) fy = 0;
            int ya = (int)fy, yb = Math.Min(ya + 1, s.h - 1); float ty = fy - ya;
            for (int x = 0; x < ow; x++)
            {
                float fx = (x + 0.5f) * s.w / ow - 0.5f; if (fx < 0) fx = 0;
                int xa = (int)fx, xb = Math.Min(xa + 1, s.w - 1); float tx = fx - xa;
                Color32 a = s.p[ya * s.w + xa], b = s.p[ya * s.w + xb], c = s.p[yb * s.w + xa], e = s.p[yb * s.w + xb];
                float r = (a.r * (1 - tx) + b.r * tx) * (1 - ty) + (c.r * (1 - tx) + e.r * tx) * ty;
                float g = (a.g * (1 - tx) + b.g * tx) * (1 - ty) + (c.g * (1 - tx) + e.g * tx) * ty;
                float bl = (a.b * (1 - tx) + b.b * tx) * (1 - ty) + (c.b * (1 - tx) + e.b * tx) * ty;
                d.p[y * ow + x] = new Color32((byte)(r + 0.5f), (byte)(g + 0.5f), (byte)(bl + 0.5f), 255);
            }
        }
        return d;
    }

    // 1664x936(왼 4, 위 2) 로 잘라 1920x1080 으로
    static Img Cut1920(Img s) { return Resize(Crop(s, 4, 2, 1664, 936), 1920, 1080); }

    static Img Up(Img s, int k)
    {
        var d = new Img { w = s.w * k, h = s.h * k, p = new Color32[s.w * k * s.h * k] };
        for (int y = 0; y < d.h; y++) for (int x = 0; x < d.w; x++) d.p[y * d.w + x] = s.p[(y / k) * s.w + x / k];
        return d;
    }

    static int[] Box(int[] b, bool in1920)
    {
        if (!in1920) return b;
        float sx = 1920f / 1664, sy = 1080f / 936;
        return new[] { (int)((b[0] - 4) * sx), (int)((b[1] - 2) * sy), (int)(b[2] * sx), (int)(b[3] * sy) };
    }

    static Img Sheet(Img[][] rows)
    {
        int W = 0, H = 0;
        foreach (var r in rows) { int rw = 0, rh = 0; foreach (var c in r) { rw += c.w + Gap; rh = Math.Max(rh, c.h); } W = Math.Max(W, rw - Gap); H += rh + Gap; }
        H -= Gap;
        var d = new Img { w = W, h = H, p = new Color32[W * H] };
        for (int i = 0; i < d.p.Length; i++) d.p[i] = new Color32(255, 0, 255, 255);
        int oy = 0;
        foreach (var r in rows)
        {
            int ox = 0, rh = 0;
            foreach (var c in r)
            {
                for (int y = 0; y < c.h; y++) Array.Copy(c.p, y * c.w, d.p, (oy + y) * W + ox, c.w);
                ox += c.w + Gap; rh = Math.Max(rh, c.h);
            }
            oy += rh + Gap;
        }
        return d;
    }

    static bool Inside(int x, int y, int[] b) { return x >= b[0] && x < b[0] + b[2] && y >= b[1] && y < b[1] + b[3]; }

    static int D(Color32 p, Color32 q) { return Math.Max(Math.Abs(p.r - q.r), Math.Max(Math.Abs(p.g - q.g), Math.Abs(p.b - q.b))); }

    [Test]
    public void StorefrontCompare()
    {
        var log = new StringBuilder();
        var cur = Load(Cur);
        var fix = Load(Fix);
        log.AppendLine("지금 Bg_Storefront.png: " + cur.w + "x" + cur.h);
        log.AppendLine("가게앞_창틀고침.png: " + fix.w + "x" + fix.h);
        Assert.AreEqual(1672, fix.w); Assert.AreEqual(941, fix.h);

        var fix1920 = Cut1920(fix);
        Save(fix1920, Fix1920);
        log.AppendLine("가게앞_창틀고침_1920x1080.png 씀");

        bool in1920; Img a, b;
        if (cur.w == 1672 && cur.h == 941) { in1920 = false; a = cur; b = fix; }
        else if (cur.w == 1920 && cur.h == 1080) { in1920 = true; a = cur; b = fix1920; }
        else { in1920 = true; a = Resize(cur, 1920, 1080); b = fix1920; log.AppendLine("지금 판을 1920x1080 으로 늘여 견줌"); }
        log.AppendLine("견준 공간: " + a.w + "x" + a.h);

        var L = Box(LeftBox, in1920); var R = Box(RightBox, in1920);
        log.AppendLine("왼쪽 상자 x=" + L[0] + " y=" + L[1] + " " + L[2] + "x" + L[3] + " (1672 기준 " + string.Join(",", LeftBox) + ")");
        log.AppendLine("오른쪽 상자 x=" + R[0] + " y=" + R[1] + " " + R[2] + "x" + R[3] + " (1672 기준 " + string.Join(",", RightBox) + ")");

        Save(Sheet(new[] {
            new[] { Up(Crop(a, L[0], L[1], L[2], L[3]), Zoom), Up(Crop(b, L[0], L[1], L[2], L[3]), Zoom) },
            new[] { Up(Crop(a, R[0], R[1], R[2], R[3]), Zoom), Up(Crop(b, R[0], R[1], R[2], R[3]), Zoom) } }), OutStore);

        long n = 0, big = 0, nIn = 0, bigIn = 0; double sum = 0; int maxd = 0, mx = 0, my = 0;
        var colBig = new int[a.w];
        for (int y = 0; y < a.h; y++) for (int x = 0; x < a.w; x++)
        {
            int d = D(a.p[y * a.w + x], b.p[y * a.w + x]);
            if (Inside(x, y, L) || Inside(x, y, R)) { nIn++; if (d > 40) bigIn++; continue; }
            n++; sum += d; if (d > 40) { big++; colBig[x]++; }
            if (d > maxd) { maxd = d; mx = x; my = y; }
        }
        log.AppendLine("상자 밖: 평균 차 " + (sum / n).ToString("F2") + ", 차>40 픽셀 " + big + "/" + n + ", 가장 큰 차 " + maxd + " @ " + mx + "," + my);
        log.AppendLine("상자 안: 차>40 픽셀 " + bigIn + "/" + nIn);
        var cols = new StringBuilder();
        for (int x = 0; x < a.w; x++) if (colBig[x] > 20) cols.Append(x + ":" + colBig[x] + " ");
        log.AppendLine("상자 밖 차>40 이 20 넘는 세로줄: " + cols);
        var S = Box(new[] { 600, 220, 470, 110 }, in1920);
        long sb = 0;
        for (int y = S[1]; y < S[1] + S[3]; y++) for (int x = S[0]; x < S[0] + S[2]; x++) if (D(a.p[y * a.w + x], b.p[y * a.w + x]) > 40) sb++;
        log.AppendLine("간판 글씨 자리 차>40 픽셀: " + sb + "/" + (S[2] * S[3]));

        var m2 = Load(MorningV2);
        log.AppendLine("아침_가게앞_배경_v2.png: " + m2.w + "x" + m2.h);
        if (m2.w != 1672 || m2.h != 941) m2 = Resize(m2, 1672, 941);
        var rowL = new List<Img>(); var rowR = new List<Img>();
        if (File.Exists(MorningV1))
        {
            var m1 = Load(MorningV1);
            log.AppendLine("아침_가게앞_배경.png(앞판): " + m1.w + "x" + m1.h);
            if (m1.w != 1672 || m1.h != 941) m1 = Resize(m1, 1672, 941);
            rowL.Add(Up(Crop(m1, LeftBox[0], LeftBox[1], LeftBox[2], LeftBox[3]), Zoom));
            rowR.Add(Up(Crop(m1, RightBox[0], RightBox[1], RightBox[2], RightBox[3]), Zoom));
        }
        else log.AppendLine("앞판 아침_가게앞_배경.png 없음");
        rowL.Add(Up(Crop(m2, LeftBox[0], LeftBox[1], LeftBox[2], LeftBox[3]), Zoom));
        rowR.Add(Up(Crop(m2, RightBox[0], RightBox[1], RightBox[2], RightBox[3]), Zoom));
        Save(Sheet(new[] { rowL.ToArray(), rowR.ToArray() }), OutMorning);

        File.WriteAllText(OutLog, log.ToString(), new UTF8Encoding(false));
        Debug.Log(log.ToString());
    }
}
