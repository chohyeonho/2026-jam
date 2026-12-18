using System.IO;
using NUnit.Framework;
using UnityEngine;

// 임시: 점장 설명 배경(dawn)을 1920x1080 으로 굽는다. 합치지 않는다.
public class ExplainCut
{
    const string Dir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const int W = 1920, H = 1080;
    const float Up = 210f, Left = 200f;
    const float FadeTop = 730f, FadeBottom = 866f;
    const float FadeLeft = 1420f, FadeRight = 1716f;

    [Test]
    public void ExplainCutBake()
    {
        var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.IsTrue(src.LoadImage(File.ReadAllBytes(Dir + "점장설명_배경_dawn_0632.png")));
        src.wrapMode = TextureWrapMode.Clamp;
        src.filterMode = FilterMode.Bilinear;
        int sw = src.width, sh = src.height;
        float scale = (float)W / sw;

        // 짙은 보라: 고양이 아래 그늘진 바닥의 평균을 조금 더 어둡게.
        Color sum = Color.clear; int n = 0;
        for (int y = 800; y < 812; y++)
            for (int x = 800; x < 1000; x++) { sum += src.GetPixel(x, sh - 1 - y); n++; }
        Color dark = sum / n * 0.8f; dark.a = 1f;

        var px = new Color[W * H];
        for (int yt = 0; yt < H; yt++)
        {
            float sy = (yt + 0.5f + Up) / scale;
            float tv = Mathf.Clamp01((yt - FadeTop) / (FadeBottom - FadeTop));
            tv *= tv;
            for (int x = 0; x < W; x++)
            {
                float sx = (x + 0.5f + Left) / scale;
                float th = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - FadeLeft) / (FadeRight - FadeLeft)));
                float t = 1f - (1f - tv) * (1f - th);
                Color c = src.GetPixelBilinear(Mathf.Clamp01(sx / sw), Mathf.Clamp01(1f - sy / sh));
                c = Color.Lerp(c, dark, t); c.a = 1f;
                px[(H - 1 - yt) * W + x] = c;
            }
        }
        var dst = new Texture2D(W, H, TextureFormat.RGBA32, false);
        dst.SetPixels(px); dst.Apply();
        File.WriteAllBytes(Dir + "점장설명_배경_구운것.png", dst.EncodeToPNG());
        File.WriteAllText(Dir + "점장설명_배경_구운것.txt",
            $"src {sw}x{sh} scale {scale} dark {dark.r * 255f:F0},{dark.g * 255f:F0},{dark.b * 255f:F0}");
        Assert.AreEqual(W, dst.width);
    }
}
