// order 289 temp, branch tmgrcut only, never merged.
// Cuts the manager face sheet 현호님 gave into three cells and removes the white ground that touches the outside.
// call: unity-test <worktree> EditMode ManagerCut TestName
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

public class ManagerCut
{
    const string Source = @"C:\Users\robor\Documents\GitHub\DJ\tmp\attachments\050753_KakaoTalk_20261219_045709650.png";
    const string OutFolder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\점장자름\";
    const float White = 0.94f;
    // The hero portrait is 591x774. The cut pictures get a canvas at least that wide for their height, so the same slot shows them undistorted.
    const float HeroAspect = 591f / 774f;
    static readonly string[] Names = { "Manager_normal", "Manager_sad", "Manager_smirk" };

    static float Bright(Color32 c) { return (c.r + c.g + c.b) / 765f; }

    [Test]
    public void Cut()
    {
        var log = new StringBuilder();
        Directory.CreateDirectory(OutFolder);
        var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.IsTrue(src.LoadImage(File.ReadAllBytes(Source)), "source did not load");
        int w = src.width, h = src.height;
        Color32[] px = src.GetPixels32();
        log.AppendLine("source " + w + "x" + h);

        var colWhite = new bool[w];
        for (int x = 0; x < w; x++)
        {
            int dark = 0;
            for (int y = 0; y < h; y++) if (Bright(px[y * w + x]) < White) dark++;
            colWhite[x] = dark <= h / 200;
        }
        int g1s, g1e, g2s, g2e;
        FindGap(colWhite, w / 3, w / 12, out g1s, out g1e);
        FindGap(colWhite, 2 * w / 3, w / 12, out g2s, out g2e);
        log.AppendLine("gap1 " + g1s + ".." + g1e + " gap2 " + g2s + ".." + g2e);
        int[] from = { 0, g1e + 1, g2e + 1 };
        int[] to = { g1s - 1, g2s - 1, w - 1 };

        var cells = new Color32[3][];
        var cw = new int[3];
        var minX = new int[3];
        var maxX = new int[3];
        var maxY = new int[3];
        var minY = new int[3];
        for (int i = 0; i < 3; i++)
        {
            cw[i] = to[i] - from[i] + 1;
            var cell = new Color32[cw[i] * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < cw[i]; x++)
                    cell[y * cw[i] + x] = px[y * w + from[i] + x];
            int removed, soft;
            Clear(cell, cw[i], h, out removed, out soft);
            minX[i] = cw[i]; maxX[i] = -1; maxY[i] = -1; minY[i] = h;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < cw[i]; x++)
                    if (cell[y * cw[i] + x].a > 8)
                    {
                        if (x < minX[i]) minX[i] = x;
                        if (x > maxX[i]) maxX[i] = x;
                        if (y > maxY[i]) maxY[i] = y;
                        if (y < minY[i]) minY[i] = y;
                    }
            cells[i] = cell;
            log.AppendLine(Names[i] + " cell x " + from[i] + ".." + to[i] + " (" + cw[i] + "x" + h + ") removed " + removed + " softened " + soft
                + " content x " + minX[i] + ".." + maxX[i] + " y(from bottom) " + minY[i] + ".." + maxY[i]);
        }

        int outH = Math.Max(maxY[0], Math.Max(maxY[1], maxY[2])) + 1;
        int widest = 0;
        for (int i = 0; i < 3; i++) widest = Math.Max(widest, maxX[i] - minX[i] + 1);
        int outW = Math.Max(widest, Mathf.CeilToInt(outH * HeroAspect));
        log.AppendLine("output " + outW + "x" + outH + " each, bottoms aligned, content centred");

        var sheet = new Color32[outW * 3 * outH];
        var ground = new Color32(70, 20, 110, 255);
        for (int k = 0; k < sheet.Length; k++) sheet[k] = ground;
        for (int i = 0; i < 3; i++)
        {
            var o = new Color32[outW * outH];
            int bw = maxX[i] - minX[i] + 1;
            int off = (outW - bw) / 2 - minX[i];
            for (int y = 0; y < outH; y++)
                for (int x = minX[i]; x <= maxX[i]; x++)
                {
                    Color32 c = cells[i][y * cw[i] + x];
                    if (c.a == 0) continue;
                    int ox = x + off;
                    o[y * outW + ox] = c;
                    float a = c.a / 255f;
                    int s = y * outW * 3 + i * outW + ox;
                    sheet[s] = new Color32((byte)(c.r * a + ground.r * (1 - a)), (byte)(c.g * a + ground.g * (1 - a)), (byte)(c.b * a + ground.b * (1 - a)), 255);
                }
            var t = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
            t.SetPixels32(o);
            t.Apply();
            File.WriteAllBytes(OutFolder + Names[i] + ".png", t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            log.AppendLine(Names[i] + ".png " + outW + "x" + outH);
        }
        var st = new Texture2D(outW * 3, outH, TextureFormat.RGBA32, false);
        st.SetPixels32(sheet);
        st.Apply();
        File.WriteAllBytes(OutFolder + "모아보기.png", st.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(st);
        UnityEngine.Object.DestroyImmediate(src);
        File.WriteAllText(OutFolder + "자름_기록.txt", log.ToString());
    }

    static void FindGap(bool[] colWhite, int center, int radius, out int start, out int end)
    {
        int bestS = center, bestE = center - 1, runS = -1;
        int lo = Math.Max(0, center - radius), hi = Math.Min(colWhite.Length - 1, center + radius);
        for (int x = lo; x <= hi + 1; x++)
        {
            bool white = x <= hi && colWhite[x];
            if (white && runS < 0) runS = x;
            if (!white && runS >= 0)
            {
                if (x - 1 - runS > bestE - bestS) { bestS = runS; bestE = x - 1; }
                runS = -1;
            }
        }
        start = bestS; end = bestE;
    }

    // Flood from the cell's border through white only, so whites inside the drawing (eyes, teeth) stay.
    // Then each kept pixel that touches the removed ground is taken as a mix of its darkest neighbour and white:
    // it gets that neighbour's colour and the mix as alpha, so no white rim stays.
    static void Clear(Color32[] c, int w, int h, out int removed, out int softened)
    {
        var bg = new bool[w * h];
        var queue = new Queue<int>();
        Action<int, int> seed = (x, y) =>
        {
            int k = y * w + x;
            if (!bg[k] && Bright(c[k]) >= White) { bg[k] = true; queue.Enqueue(k); }
        };
        for (int x = 0; x < w; x++) { seed(x, 0); seed(x, h - 1); }
        for (int y = 0; y < h; y++) { seed(0, y); seed(w - 1, y); }
        while (queue.Count > 0)
        {
            int k = queue.Dequeue();
            int x = k % w, y = k / w;
            if (x > 0) seed(x - 1, y);
            if (x < w - 1) seed(x + 1, y);
            if (y > 0) seed(x, y - 1);
            if (y < h - 1) seed(x, y + 1);
        }
        removed = 0;
        softened = 0;
        var src = (Color32[])c.Clone();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int k = y * w + x;
                if (bg[k]) { c[k] = new Color32(0, 0, 0, 0); removed++; continue; }
                bool edge = false;
                Color32 darkest = src[k];
                float darkestB = Bright(darkest);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int n = ny * w + nx;
                        if (bg[n]) { edge = true; continue; }
                        float b = Bright(src[n]);
                        if (b < darkestB) { darkestB = b; darkest = src[n]; }
                    }
                if (!edge) continue;
                Color32 o = src[k];
                int dr = 255 - darkest.r, dg = 255 - darkest.g, db = 255 - darkest.b;
                float a;
                if (dr >= dg && dr >= db) a = dr < 8 ? 1f : (255 - o.r) / (float)dr;
                else if (dg >= db) a = dg < 8 ? 1f : (255 - o.g) / (float)dg;
                else a = db < 8 ? 1f : (255 - o.b) / (float)db;
                a = Mathf.Clamp01(a);
                if (a >= 0.97f) continue;
                c[k] = new Color32(darkest.r, darkest.g, darkest.b, (byte)Mathf.RoundToInt(a * 255f));
                softened++;
            }
    }
}
