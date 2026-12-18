using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

// 임시(합치지 않는다): 현호님이 준 엔딩 2 그림의 바깥 흰 여백을 잘라 tmp 폴더에 쓴다.
public class Ending2Cut
{
    const string Source = @"C:\Users\robor\Documents\GitHub\DJ\tmp\attachments\051647_KakaoTalk_20261219_051529856.jpg";
    const string OutDir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\엔딩2자름";

    static bool White(Color32 c)
    {
        return (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f > 0.96f;
    }

    static bool RowWhite(Color32[] p, int w, int y, int x0, int x1)
    {
        int n = 0, all = x1 - x0 + 1;
        for (int x = x0; x <= x1; x++) if (White(p[y * w + x])) n++;
        return n > all * 0.99f;
    }

    static bool ColWhite(Color32[] p, int w, int x, int y0, int y1)
    {
        int n = 0, all = y1 - y0 + 1;
        for (int y = y0; y <= y1; y++) if (White(p[y * w + x])) n++;
        return n > all * 0.99f;
    }

    static Color32[] Resize(Color32[] src, int sw, int sh, int dw, int dh)
    {
        var dst = new Color32[dw * dh];
        for (int y = 0; y < dh; y++)
        {
            int ya = (int)((long)y * sh / dh), yb = (int)((long)(y + 1) * sh / dh);
            if (yb <= ya) yb = ya + 1;
            for (int x = 0; x < dw; x++)
            {
                int xa = (int)((long)x * sw / dw), xb = (int)((long)(x + 1) * sw / dw);
                if (xb <= xa) xb = xa + 1;
                int r = 0, g = 0, b = 0, n = 0;
                for (int yy = ya; yy < yb; yy++)
                    for (int xx = xa; xx < xb; xx++)
                    {
                        Color32 c = src[yy * sw + xx];
                        r += c.r; g += c.g; b += c.b; n++;
                    }
                dst[y * dw + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
            }
        }
        return dst;
    }

    static Texture2D Make(Color32[] p, int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.SetPixels32(p);
        t.Apply();
        return t;
    }

    static void Grep(StringBuilder log, string file, params string[] words)
    {
        string path = Path.Combine(Application.dataPath, file);
        log.AppendLine("== " + file);
        if (!File.Exists(path)) { log.AppendLine("(missing)"); return; }
        string[] lines = File.ReadAllLines(path);
        for (int i = 0; i < lines.Length; i++)
            foreach (string w in words)
                if (lines[i].Contains(w)) { log.AppendLine((i + 1) + ": " + lines[i].Trim()); break; }
    }

    [Test]
    public void Cut()
    {
        Directory.CreateDirectory(OutDir);
        var log = new StringBuilder();
        var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
        Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(Source)), "LoadImage");
        int w = tex.width, h = tex.height;
        Color32[] p = tex.GetPixels32();
        int x0 = 0, x1 = w - 1, y0 = 0, y1 = h - 1; // y 는 아래에서 위로
        bool moved = true;
        while (moved)
        {
            moved = false;
            while (y1 > y0 && RowWhite(p, w, y1, x0, x1)) { y1--; moved = true; }
            while (y0 < y1 && RowWhite(p, w, y0, x0, x1)) { y0++; moved = true; }
            while (x0 < x1 && ColWhite(p, w, x0, y0, y1)) { x0++; moved = true; }
            while (x1 > x0 && ColWhite(p, w, x1, y0, y1)) { x1--; moved = true; }
        }
        int cw = x1 - x0 + 1, ch = y1 - y0 + 1;
        int top = h - 1 - y1;
        log.AppendLine("original " + w + "x" + h);
        log.AppendLine("cut left=" + x0 + " top=" + top + " width=" + cw + " height=" + ch + " (right margin " + (w - 1 - x1) + ", bottom margin " + y0 + ")");
        log.AppendLine("aspect " + ((float)cw / ch).ToString("F4") + " (16:9 = 1.7778)");

        var cut = new Color32[cw * ch];
        for (int y = 0; y < ch; y++) Array.Copy(p, (y0 + y) * w + x0, cut, y * cw, cw);

        int ow = cw, oh = ch;
        Color32[] outPixels = cut;
        if (cw > 2560)
        {
            ow = 2560; oh = Mathf.RoundToInt(ch * 2560f / cw);
            outPixels = Resize(cut, cw, ch, ow, oh);
        }
        Texture2D outTex = Make(outPixels, ow, oh);
        byte[] png = outTex.EncodeToPNG();
        File.WriteAllBytes(Path.Combine(OutDir, "End_Second.png"), png);
        log.AppendLine("End_Second.png " + ow + "x" + oh + " " + png.Length + " bytes");
        if (png.Length > 4 * 1024 * 1024)
        {
            byte[] jpg = outTex.EncodeToJPG(92);
            File.WriteAllBytes(Path.Combine(OutDir, "End_Second.jpg"), jpg);
            log.AppendLine("End_Second.jpg " + ow + "x" + oh + " " + jpg.Length + " bytes");
        }
        int pw = Mathf.Min(1280, cw), ph = Mathf.RoundToInt(ch * (float)pw / cw);
        byte[] pre = Make(pw == cw ? cut : Resize(cut, cw, ch, pw, ph), pw, ph).EncodeToPNG();
        File.WriteAllBytes(Path.Combine(OutDir, "End_Second_preview.png"), pre);
        log.AppendLine("End_Second_preview.png " + pw + "x" + ph + " " + pre.Length + " bytes");

        Grep(log, "Scripts/VN/VisualNovelStage.cs", "ShowEnding", "TryGetFill", "keepY", "ShowBackground", "GameOver(", "endScreen");
        Grep(log, "Scenes/VN/VNMain.unity", "endings:", "backgrounds:", "portraits:", "endingSettings:", "- name: main", "- name: opening", "- name: gameover");
        File.WriteAllText(Path.Combine(OutDir, "자름_기록.txt"), log.ToString(), new UTF8Encoding(false));
    }
}
