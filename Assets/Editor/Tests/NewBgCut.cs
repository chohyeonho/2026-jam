using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// 임시(합치지 않는다): 새 배경 그림 석 장(1672x941)을 가운데 기준 1664x936 (정확한 16:9)으로 잘라 1920x1080 으로 키워 tmp 폴더에 쓴다.
public class NewBgCut
{
    const string Dir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";

    [Test]
    public void Cut()
    {
        CutOne("갇힌_매장_배경.png", "갇힌_매장_1920x1080.png");
        CutOne("아침_가게앞_배경.png", "아침_가게앞_1920x1080.png");
        CutOne("리본_풀린_고양이.png", "리본_풀린_1920x1080.png");
    }

    static void CutOne(string source, string output)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
        Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(Dir + source)), "LoadImage " + source);
        int w = tex.width, h = tex.height;
        Assert.AreEqual(1672, w, source);
        Assert.AreEqual(941, h, source);
        Color32[] p = tex.GetPixels32(); // 줄은 아래에서 위로

        const int left = 4, top = 2, cw = 1664, ch = 936;
        Assert.AreEqual(cw / 16 * 9, ch);
        int y0 = h - top - ch;
        var cut = new Color32[cw * ch];
        for (int y = 0; y < ch; y++) Array.Copy(p, (y0 + y) * w + left, cut, y * cw, cw);

        const int ow = 1920, oh = 1080;
        var dst = new Color32[ow * oh];
        for (int y = 0; y < oh; y++)
        {
            float fy = (y + 0.5f) * ch / oh - 0.5f;
            if (fy < 0) fy = 0;
            int ya = (int)fy, yb = Math.Min(ya + 1, ch - 1);
            float ty = fy - ya;
            for (int x = 0; x < ow; x++)
            {
                float fx = (x + 0.5f) * cw / ow - 0.5f;
                if (fx < 0) fx = 0;
                int xa = (int)fx, xb = Math.Min(xa + 1, cw - 1);
                float tx = fx - xa;
                Color32 a = cut[ya * cw + xa], b = cut[ya * cw + xb], c = cut[yb * cw + xa], d = cut[yb * cw + xb];
                float r = (a.r * (1 - tx) + b.r * tx) * (1 - ty) + (c.r * (1 - tx) + d.r * tx) * ty;
                float g = (a.g * (1 - tx) + b.g * tx) * (1 - ty) + (c.g * (1 - tx) + d.g * tx) * ty;
                float bl = (a.b * (1 - tx) + b.b * tx) * (1 - ty) + (c.b * (1 - tx) + d.b * tx) * ty;
                dst[y * ow + x] = new Color32((byte)(r + 0.5f), (byte)(g + 0.5f), (byte)(bl + 0.5f), 255);
            }
        }
        var outTex = new Texture2D(ow, oh, TextureFormat.RGB24, false);
        outTex.SetPixels32(dst);
        outTex.Apply();
        byte[] png = outTex.EncodeToPNG();
        File.WriteAllBytes(Dir + output, png);
        Assert.AreEqual(1920, outTex.width);
        Assert.AreEqual(1080, outTex.height);
        Debug.Log("NewBgCut: " + source + " " + w + "x" + h + " -> cut left=" + left + " top=" + top + " " + cw + "x" + ch + " -> " + output + " " + ow + "x" + oh + ", " + png.Length + " bytes");
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(outTex);
    }
}
