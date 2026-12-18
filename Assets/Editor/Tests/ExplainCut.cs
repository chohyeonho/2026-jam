using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// 임시(합치지 않는다): 점장 설명 배경 새벽 v2 (1672x941)를 가운데 기준 1664x936 (왼 4, 위 2)으로 잘라 1920x1080 으로 키워 tmp 폴더에 쓴다.
// Lift 가 0 보다 크면 그림을 그만큼 위로 올리고, 아래 Lift 줄과 그 위 Fade 줄을 그림의 어두운 바닥에서 뽑은 짙은 보라로 부드럽게 푼다.
public class ExplainCut
{
    const string Source = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\점장설명_배경_새벽_v2.png";
    const string Out = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\점장설명_배경_구운것.png";
    const int Lift = 0;   // 1080 기준으로 올리는 픽셀
    const int Fade = 160; // Lift 가 있을 때만 쓰는 푸는 띠의 높이

    [Test]
    public void Cut()
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
        Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(Source)), "LoadImage");
        int w = tex.width, h = tex.height;
        Assert.AreEqual(1672, w);
        Assert.AreEqual(941, h);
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

        // 어두운 바닥의 색: 아래 40 줄의 평균을 조금 더 짙게
        double sr = 0, sg = 0, sb = 0; int n = 0;
        for (int y = 0; y < 40; y++) for (int x = 0; x < ow; x++) { var q = dst[y * ow + x]; sr += q.r; sg += q.g; sb += q.b; n++; }
        var floor = new Color32((byte)(sr / n * 0.85), (byte)(sg / n * 0.85), (byte)(sb / n * 0.85), 255);

        if (Lift > 0)
        {
            var lifted = new Color32[ow * oh];
            for (int y = 0; y < oh; y++)
            {
                int sy = y - Lift; // 아래에서 위로 센 줄: 올린 만큼 아래 줄에서 가져온다
                for (int x = 0; x < ow; x++)
                {
                    Color32 src = sy >= 0 ? dst[sy * ow + x] : floor;
                    float k = 0f; // 바닥색 섞는 정도
                    if (y < Lift) k = 1f;
                    else if (y < Lift + Fade) { float t = 1f - (y - Lift) / (float)Fade; k = t * t * (3 - 2 * t); }
                    lifted[y * ow + x] = new Color32(
                        (byte)(src.r + (floor.r - src.r) * k + 0.5f),
                        (byte)(src.g + (floor.g - src.g) * k + 0.5f),
                        (byte)(src.b + (floor.b - src.b) * k + 0.5f), 255);
                }
            }
            dst = lifted;
        }

        var outTex = new Texture2D(ow, oh, TextureFormat.RGB24, false);
        outTex.SetPixels32(dst);
        outTex.Apply();
        byte[] png = outTex.EncodeToPNG();
        File.WriteAllBytes(Out, png);
        Assert.AreEqual(1920, outTex.width);
        Assert.AreEqual(1080, outTex.height);
        Debug.Log("ExplainCut: " + w + "x" + h + " -> cut left=" + left + " top=" + top + " " + cw + "x" + ch + " -> " + ow + "x" + oh + ", lift=" + Lift + " fade=" + Fade + " floor=" + floor.r + "," + floor.g + "," + floor.b + ", " + png.Length + " bytes");
    }
}
