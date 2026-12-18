using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

// 임시(합치지 않는다): 현호님이 준 엔딩 2 그림을 정확히 16:9 인 정수 사각형으로 잘라 2560x1440 으로 줄여 tmp 폴더에 쓴다.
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

    [Test]
    public void Cut()
    {
        Directory.CreateDirectory(OutDir);
        var log = new StringBuilder();
        var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
        Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(Source)), "LoadImage");
        int w = tex.width, h = tex.height;
        Color32[] p = tex.GetPixels32(); // 줄은 아래에서 위로
        log.AppendLine("original " + w + "x" + h);

        // 앞 사각형(left 24, top 1026, 4952x2787) 안의 정확한 16:9: 16x309, 9x309.
        int left = 28, top = 1029, cw = 4944, ch = 2781;
        int shrink = 0;
        while (true)
        {
            int yb = h - top - ch;      // 아래에서 센 맨 아래 줄
            int yt = h - 1 - top;       // 아래에서 센 맨 위 줄
            int xl = left, xr = left + cw - 1;
            bool white = RowWhite(p, w, yb, xl, xr) || RowWhite(p, w, yt, xl, xr)
                || ColWhite(p, w, xl, yb, yt) || ColWhite(p, w, xr, yb, yt);
            if (!white) break;
            shrink++;
            cw = 4944 - 16 * shrink; ch = 2781 - 9 * shrink;
            left = 28 + 8 * shrink; top = 1029 + (9 * shrink) / 2;
            Assert.Greater(cw, 4000, "shrunk too far");
        }
        Assert.AreEqual(0, cw % 16);
        Assert.AreEqual(cw / 16 * 9, ch);
        int y0 = h - top - ch;
        log.AppendLine("cut left=" + left + " top=" + top + " width=" + cw + " height=" + ch
            + " (right margin " + (w - left - cw) + ", bottom margin " + y0 + ", shrink steps " + shrink + ")");
        log.AppendLine("aspect " + cw + ":" + ch + " = 16x" + (cw / 16) + " : 9x" + (ch / 9));

        var cut = new Color32[cw * ch];
        for (int y = 0; y < ch; y++) Array.Copy(p, (y0 + y) * w + left, cut, y * cw, cw);

        const int ow = 2560, oh = 1440;
        Color32[] outPixels = Resize(cut, cw, ch, ow, oh);
        Texture2D outTex = Make(outPixels, ow, oh);
        byte[] jpg = outTex.EncodeToJPG(90);
        File.WriteAllBytes(Path.Combine(OutDir, "End_Second_1440.jpg"), jpg);
        log.AppendLine("End_Second_1440.jpg " + outTex.width + "x" + outTex.height + " " + jpg.Length + " bytes (JPG quality 90)");

        Texture2D pre = Make(Resize(outPixels, ow, oh, ow / 2, oh / 2), ow / 2, oh / 2);
        byte[] png = pre.EncodeToPNG();
        File.WriteAllBytes(Path.Combine(OutDir, "End_Second_1440_preview.png"), png);
        log.AppendLine("End_Second_1440_preview.png " + pre.width + "x" + pre.height + " " + png.Length + " bytes");

        // 쓴 파일을 다시 읽어 크기를 본다.
        var back = new Texture2D(2, 2, TextureFormat.RGB24, false);
        Assert.IsTrue(back.LoadImage(File.ReadAllBytes(Path.Combine(OutDir, "End_Second_1440.jpg"))), "read back");
        log.AppendLine("read back " + back.width + "x" + back.height);
        File.WriteAllText(Path.Combine(OutDir, "자름_기록2.txt"), log.ToString());

        Assert.AreEqual(2560, back.width);
        Assert.AreEqual(1440, back.height);

        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(outTex);
        UnityEngine.Object.DestroyImmediate(pre);
        UnityEngine.Object.DestroyImmediate(back);
    }
}
