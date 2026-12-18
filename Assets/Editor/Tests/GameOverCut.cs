using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// 임시(합치지 않는다): 게임 오버 그림의 흰 바탕을 가장자리에서 시작하는 채우기로 지워 투명하게 하고,
// 게임 오버 배경 그림을 16:9 로 잘라 1920x1080 으로 키우고, 둘을 겹친 미리보기와 글씨 두 안(가: 밝은 테, 나: e9dcff 와 그림자 1c1433)을 쓴다.
public class GameOverCut
{
    const string Dir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string BgSource = Dir + "게임오버_배경.png";
    const string BgTemp = Dir + "갇힌_매장_배경.png";

    // 바깥 흰 바탕으로 칠 픽셀: 세 색 가운데 가장 어두운 것이 이 값 이상이고 색 차이가 이 값 이하.
    const int FillMin = 200;
    const int FillSat = 30;
    // 지운 곳에서 이만큼(픽셀) 안쪽까지의 경계 픽셀은 흰색과 섞인 것으로 보고 흰색을 걷어 낸다.
    const int Band = 2;
    // 흰색을 걷은 알파가 이 값 아래면 0(종이 결의 잡티).
    const float AlphaFloor = 0.035f;
    // 'Game Over' 글씨가 든 위쪽 줄 수(원본 941 줄 가운데).
    const int TitleRows = 260;

    static Color32[] Load(string path, out int w, out int h)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(path)), "LoadImage " + path);
        w = tex.width; h = tex.height;
        return tex.GetPixels32(); // 줄은 아래에서 위로
    }

    static void Save(string path, Color32[] p, int w, int h, bool alpha)
    {
        var tex = new Texture2D(w, h, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
        tex.SetPixels32(p);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }

    static Color32 Unwhite(Color32 c, out float a)
    {
        int min = Math.Min(c.r, Math.Min(c.g, c.b));
        float raw = (255 - min) / 255f;
        a = raw <= AlphaFloor ? 0f : Mathf.Clamp01((raw - AlphaFloor) / (1f - AlphaFloor));
        if (a <= 0f) return new Color32(0, 0, 0, 0);
        float k = 255f * (1f - raw);
        byte R = (byte)Mathf.Clamp(Mathf.Round((c.r - k) / raw), 0, 255);
        byte G = (byte)Mathf.Clamp(Mathf.Round((c.g - k) / raw), 0, 255);
        byte B = (byte)Mathf.Clamp(Mathf.Round((c.b - k) / raw), 0, 255);
        return new Color32(R, G, B, (byte)Mathf.Round(a * 255f));
    }

    [Test]
    public void Cut()
    {
        string src = Path.Combine(Application.dataPath, "Art/Stage/VN/End_GameOver.png");
        Color32[] p = Load(src, out int w, out int h);
        int n = w * h;

        // 1. 가장자리에서 이어진 흰색(거의 흰색, 옅은 회색 그림자 포함)을 4방향 채우기로 찾는다.
        var outside = new bool[n];
        var q = new Queue<int>();
        Func<int, bool> pale = i =>
        {
            Color32 c = p[i];
            int mn = Math.Min(c.r, Math.Min(c.g, c.b)), mx = Math.Max(c.r, Math.Max(c.g, c.b));
            return mn >= FillMin && mx - mn <= FillSat;
        };
        for (int x = 0; x < w; x++) { Seed(x, 0); Seed(x, h - 1); }
        for (int y = 0; y < h; y++) { Seed(0, y); Seed(w - 1, y); }
        void Seed(int x, int y) { int i = y * w + x; if (!outside[i] && pale(i)) { outside[i] = true; q.Enqueue(i); } }
        while (q.Count > 0)
        {
            int i = q.Dequeue(); int x = i % w, y = i / w;
            if (x > 0) Seed(x - 1, y);
            if (x < w - 1) Seed(x + 1, y);
            if (y > 0) Seed(x, y - 1);
            if (y < h - 1) Seed(x, y + 1);
        }

        // 1-2. 바깥과 이어지지 않은 옅은 곳(글씨 구멍, 머리칼 사이와 다리 밑의 갇힌 바탕). 글씨 줄 안은 다 지우고,
        // 그 아래는 종이처럼 흰 덩어리(가장 어두운 색 평균 245 이상, 색 차이 12 이하, 300 픽셀 이상)만 지운다. 셔츠와 리본처럼 그늘진 흰색은 남는다.
        // 지운 덩어리는 빨강, 남긴 덩어리는 초록으로 게임오버_안쪽흰곳.png 에 그린다.
        var seen = new bool[n];
        var mask = new Color32[n];
        int encRemoved = 0, encKept = 0;
        var comp = new List<int>();
        for (int s0 = 0; s0 < n; s0++)
        {
            if (outside[s0] || seen[s0] || !pale(s0)) continue;
            comp.Clear(); seen[s0] = true; q.Enqueue(s0);
            long sumMin = 0; int maxSat = 0; bool inTitle = true;
            while (q.Count > 0)
            {
                int i = q.Dequeue(); comp.Add(i); int x = i % w, y = i / w;
                Color32 c = p[i];
                int mn = Math.Min(c.r, Math.Min(c.g, c.b)), mx = Math.Max(c.r, Math.Max(c.g, c.b));
                sumMin += mn; maxSat = Math.Max(maxSat, mx - mn); if (y < h - TitleRows) inTitle = false;
                void Visit(int j) { if (!outside[j] && !seen[j] && pale(j)) { seen[j] = true; q.Enqueue(j); } }
                if (x > 0) Visit(i - 1);
                if (x < w - 1) Visit(i + 1);
                if (y > 0) Visit(i - w);
                if (y < h - 1) Visit(i + w);
            }
            bool paper = comp.Count >= 300 && sumMin / comp.Count >= 245 && maxSat <= 12;
            bool remove = inTitle || paper;
            foreach (int i in comp)
            {
                if (remove) outside[i] = true;
                mask[i] = remove ? new Color32(255, 0, 0, 255) : new Color32(0, 200, 0, 255);
            }
            if (remove) encRemoved++; else encKept++;
            if (comp.Count >= 100) { int i0 = comp[0]; Debug.Log($"GameOverCut enclosed {(remove ? "removed" : "kept")} at x={i0 % w} yFromTop={h - 1 - i0 / w} px={comp.Count} meanMin={sumMin / comp.Count} maxSat={maxSat}"); }
        }
        for (int i = 0; i < n; i++) if (mask[i].a == 0) mask[i] = outside[i] ? new Color32(255, 255, 255, 255) : new Color32((byte)(p[i].r / 3), (byte)(p[i].g / 3), (byte)(p[i].b / 3), 255);
        Save(Dir + "게임오버_안쪽흰곳.png", mask, w, h, false);
        Debug.Log($"GameOverCut enclosed: removed {encRemoved}, kept {encKept}");

        // 2. 지운 곳에서 Band 픽셀 안의 경계.
        var band = new bool[n];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (outside[i]) continue;
                for (int dy = -Band; dy <= Band && !band[i]; dy++)
                    for (int dx = -Band; dx <= Band; dx++)
                    {
                        int xx = x + dx, yy = y + dy;
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                        if (outside[yy * w + xx]) { band[i] = true; break; }
                    }
            }

        // 3. 지운 곳과 경계는 흰색을 걷어 낸다: 알파 = 흰색에서 먼 정도, 색 = 흰색을 뺀 색. 회색 그림자는 옅은 알파 그림자로 남는다.
        var clear = new Color32[n];
        int removed = 0, edged = 0, shadow = 0;
        for (int i = 0; i < n; i++)
        {
            if (outside[i] || band[i])
            {
                clear[i] = Unwhite(p[i], out float a);
                if (outside[i]) { if (a <= 0f) removed++; else shadow++; } else edged++;
            }
            else clear[i] = new Color32(p[i].r, p[i].g, p[i].b, 255);
        }
        Save(Dir + "게임오버_투명.png", clear, w, h, true);

        // 4. 글씨 두 안. 글씨는 위쪽 TitleRows 줄의 보이는 픽셀이다.
        int top0 = h - TitleRows;
        var text = new float[n];
        for (int y = top0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x; text[i] = clear[i].a / 255f; }

        // (가) 밝은 테: 글씨 둘레 5 픽셀에 f4eeff.
        var ga = (Color32[])clear.Clone();
        const int R = 5;
        for (int y = top0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (text[i] >= 0.99f) continue;
                float best = 0f;
                for (int dy = -R; dy <= R; dy++)
                    for (int dx = -R; dx <= R; dx++)
                    {
                        if (dx * dx + dy * dy > R * R + 1) continue;
                        int xx = x + dx, yy = y + dy;
                        if (xx < 0 || yy < top0 || xx >= w || yy >= h) continue;
                        best = Math.Max(best, text[yy * w + xx]);
                    }
                if (best <= 0f) continue;
                ga[i] = Over(clear[i], new Color32(0xf4, 0xee, 0xff, (byte)(best * 255)));
            }
        Save(Dir + "게임오버_투명_가.png", ga, w, h, true);

        // (나) 글씨 색 e9dcff, 그림자 1c1433 (오른쪽 아래로 6 픽셀).
        var na = (Color32[])clear.Clone();
        const int S = 6;
        for (int y = top0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float t = text[i];
                int sx = x - S, sy = y + S;
                float s = (sx >= 0 && sy < h) ? text[sy * w + sx] : 0f;
                Color32 shadowPx = new Color32(0x1c, 0x14, 0x33, (byte)(s * 255));
                Color32 textPx = new Color32(0xe9, 0xdc, 0xff, (byte)(t * 255));
                na[i] = Over(shadowPx, textPx);
            }
        Save(Dir + "게임오버_투명_나.png", na, w, h, true);

        // 5. 배경: 게임오버_배경.png, 없으면 임시로 갇힌 매장. 가운데 기준 16:9 로 잘라 1920x1080 으로.
        bool temp = !File.Exists(BgSource);
        Color32[] b = Load(temp ? BgTemp : BgSource, out int bw, out int bh);
        int cw = bw, ch = bw * 9 / 16;
        if (ch > bh) { ch = bh; cw = bh * 16 / 9; }
        cw -= cw % 16; ch = cw / 16 * 9;
        int left = (bw - cw) / 2, top = (bh - ch) / 2;
        Color32[] bg = Scale(b, bw, left, bh - top - ch, cw, ch, 1920, 1080);
        for (int i = 0; i < bg.Length; i++) bg[i].a = 255;
        Save(Dir + "Bg_GameOver.png", bg, 1920, 1080, false);

        // 6. 미리보기: 배경 위에 투명 그림을 화면에 맞춰 얹는다.
        Preview(bg, clear, w, h, "게임오버_합성.png");
        Preview(bg, ga, w, h, "게임오버_합성_가.png");
        Preview(bg, na, w, h, "게임오버_합성_나.png");

        Debug.Log($"GameOverCut: {w}x{h} removed={removed} shadow={shadow} edge={edged} bg={(temp ? "갇힌_매장(임시)" : "게임오버_배경")} {bw}x{bh} cut left={left} top={top} {cw}x{ch}");
    }

    static Color32 Over(Color32 under, Color32 over)
    {
        float ao = over.a / 255f, au = under.a / 255f;
        float a = ao + au * (1 - ao);
        if (a <= 0f) return new Color32(0, 0, 0, 0);
        Func<byte, byte, byte> mix = (u, o) => (byte)Mathf.Clamp(Mathf.Round((o * ao + u * au * (1 - ao)) / a), 0, 255);
        return new Color32(mix(under.r, over.r), mix(under.g, over.g), mix(under.b, over.b), (byte)Mathf.Round(a * 255));
    }

    static Color32[] Scale(Color32[] src, int sw, int x0, int y0, int cw, int ch, int ow, int oh)
    {
        var dst = new Color32[ow * oh];
        for (int y = 0; y < oh; y++)
        {
            float fy = Mathf.Max(0, (y + 0.5f) * ch / oh - 0.5f);
            int ya = (int)fy, yb = Math.Min(ya + 1, ch - 1); float ty = fy - ya;
            for (int x = 0; x < ow; x++)
            {
                float fx = Mathf.Max(0, (x + 0.5f) * cw / ow - 0.5f);
                int xa = (int)fx, xb = Math.Min(xa + 1, cw - 1); float tx = fx - xa;
                Color32 a = src[(y0 + ya) * sw + x0 + xa], b = src[(y0 + ya) * sw + x0 + xb];
                Color32 c = src[(y0 + yb) * sw + x0 + xa], d = src[(y0 + yb) * sw + x0 + xb];
                Func<byte, byte, byte, byte, byte> f = (A, B, C, D) =>
                    (byte)Mathf.Round((A * (1 - tx) + B * tx) * (1 - ty) + (C * (1 - tx) + D * tx) * ty);
                dst[y * ow + x] = new Color32(f(a.r, b.r, c.r, d.r), f(a.g, b.g, c.g, d.g), f(a.b, b.b, c.b, d.b), f(a.a, b.a, c.a, d.a));
            }
        }
        return dst;
    }

    static void Preview(Color32[] bg, Color32[] pic, int w, int h, string name)
    {
        // 게임은 그림을 비율을 지켜 화면 안에 넣는다(preserveAspect). 1672x941 은 16:9 에 가까워 1920x1080 에 거의 꽉 찬다.
        float s = Mathf.Min(1920f / w, 1080f / h);
        int pw = Mathf.RoundToInt(w * s), ph = Mathf.RoundToInt(h * s);
        Color32[] sp = Scale(pic, w, 0, 0, w, h, pw, ph);
        int ox = (1920 - pw) / 2, oy = (1080 - ph) / 2;
        var outp = (Color32[])bg.Clone();
        for (int y = 0; y < ph; y++)
            for (int x = 0; x < pw; x++)
            {
                int i = (y + oy) * 1920 + x + ox;
                Color32 o = Over(outp[i], sp[y * pw + x]);
                o.a = 255;
                outp[i] = o;
            }
        Save(Dir + name, outp, 1920, 1080, false);
    }
}
