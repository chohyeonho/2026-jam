using System.IO;
using NUnit.Framework;
using UnityEngine;

// 임시(합치지 않는다): 점장 설명 배경을 스팀 페이지의 dawn 원본(1672x941)에서 1920x1080 으로 굽는다.
// 화면 너비에 맞춰 키우고(비율 그대로) Lift 만큼 위로 올린다. 위로 밀려난 천장 쪽은 잘린다.
// FadeTop 에서 FadeBottom 까지(위에서 센 줄) 그림의 바닥색을 거쳐 짙은 보라로 부드럽게 어두워지고, 그 아래는 짙은 보라로 채운다.
// 그림이 끝난 아래는 그림의 마지막 줄을 늘여 써서 끊긴 금이 없게 한다.
// 짙은 보라: 메인 화면 왼쪽 어둠(VnMainMenu 의 DarkColor 0.05,0.03,0.12 를 알파 0.6)을 그림의 바닥색 위에 얹은 색.
public class ExplainCut
{
    const string Dir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Source = Dir + "점장설명_배경_dawn_0632.png";
    const string Out = Dir + "점장설명_dawn_내림_1920x1080.png";
    const int W = 1920, H = 1080;
    // 고양이를 내린다(order 290, 08:21): 올리는 양 290 -> 110, 페이드도 같은 180 만큼 내린다. 값은 이 세 줄에만 둔다.
    const float Lift = 110f;       // 위로 올리는 픽셀(1080 기준)
    const float FadeTop = 860f;    // 페이드 시작(위에서 센 줄)
    const float FadeBottom = 1040f; // 페이드 끝, 그 아래는 짙은 보라
    static readonly Color MenuDark = new Color(0.05f, 0.03f, 0.12f, 1f);
    const float MenuShadeAlpha = 0.6f;

    [Test]
    public void Cut()
    {
        var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.IsTrue(src.LoadImage(File.ReadAllBytes(Source)), "LoadImage");
        src.wrapMode = TextureWrapMode.Clamp;
        src.filterMode = FilterMode.Bilinear;
        int sw = src.width, sh = src.height;
        Assert.AreEqual(1672, sw);
        Assert.AreEqual(941, sh);
        float scale = (float)W / sw;
        float picBottom = sh * scale - Lift; // 그림의 바닥 끝(위에서 센 줄)

        // 그림의 바닥색: 그림 맨 아래 40 줄(원본)의 평균.
        Color sum = Color.clear; int n = 0;
        for (int y = 0; y < 40; y++)
            for (int x = 0; x < sw; x++) { sum += src.GetPixel(x, y); n++; }
        Color floor = sum / n; floor.a = 1f;
        Color dark = Color.Lerp(floor, MenuDark, MenuShadeAlpha); dark.a = 1f;

        var px = new Color[W * H];
        for (int yt = 0; yt < H; yt++)
        {
            float sy = (yt + 0.5f + Lift) / scale; // 원본에서 위에서 센 줄
            float v = Mathf.Clamp01(1f - sy / sh);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((yt - FadeTop) / (FadeBottom - FadeTop)));
            // 앞 절반은 그림에서 바닥색으로, 뒤 절반은 바닥색에서 짙은 보라로.
            for (int x = 0; x < W; x++)
            {
                float u = Mathf.Clamp01((x + 0.5f) / scale / sw);
                Color c = src.GetPixelBilinear(u, v);
                Color target = Color.Lerp(floor, dark, t);
                c = Color.Lerp(c, target, t); c.a = 1f;
                px[(H - 1 - yt) * W + x] = c;
            }
        }
        var dst = new Texture2D(W, H, TextureFormat.RGBA32, false);
        dst.SetPixels(px); dst.Apply();
        File.WriteAllBytes(Out, dst.EncodeToPNG());
        File.WriteAllText(Dir + "점장설명_dawn_내림_1920x1080.txt",
            $"src {sw}x{sh} scale {scale:F4} lift {Lift} picBottom {picBottom:F1} fade {FadeTop}-{FadeBottom} " +
            $"floor {floor.r * 255f:F0},{floor.g * 255f:F0},{floor.b * 255f:F0} dark {dark.r * 255f:F0},{dark.g * 255f:F0},{dark.b * 255f:F0}");
        Assert.AreEqual(W, dst.width);
    }
}
