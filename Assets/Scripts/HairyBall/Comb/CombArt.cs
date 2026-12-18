// 얼굴 달린 넓적한 파란 빗과 감정 반응 그림을 실행 때 픽셀 단위로 그린다.
// 빗 25x11: 남색 외곽선 1칸, 위 절반(4줄 밝은 하늘색 + 1줄 중간 파랑)이 몸통과 얼굴, 아래 절반(4줄)이 빗살(남색 바탕에 밝은 세로 줄 12개).
// 느낌표 3x7, 땀방울 3x5, 십자 반짝이 5x5. 필터는 Point, 압축은 없다.
// 색은 #74D9F5(밝은 몸통, 빗살 줄), #318BD1(중간), #244378(외곽선, 빗살 바탕), 눈과 입 #1A2035, 눈 안 흰 점 #FFFFFF, 볼 #F28B9B, 반짝이와 느낌표 #FFF2CE다.
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall.Comb
{
    /// <summary>빗 얼굴. 보통(네모난 눈, 가로줄 입), 당황(크게 뜬 눈, 오므린 입), 웃음(^ ^ 눈, 웃는 입).</summary>
    public enum CombFace { Normal, Panic, Happy }

    public static class CombArt
    {
        public const int CombWidth = 25;
        public const int CombHeight = 11;
        // 위에서부터: 0 외곽선, 1~4 밝은 몸통, 5 중간 파랑 띠, 6~9 빗살, 10 외곽선.
        const int BandRow = 5;
        const int TeethTop = 6;

        public static readonly Color32 Light = new Color32(0x74, 0xD9, 0xF5, 0xFF);
        public static readonly Color32 Body = new Color32(0x31, 0x8B, 0xD1, 0xFF);
        public static readonly Color32 Shade = new Color32(0x24, 0x43, 0x78, 0xFF);
        public static readonly Color32 Spark = new Color32(0xFF, 0xF2, 0xCE, 0xFF);
        public static readonly Color32 Eye = new Color32(0x1A, 0x20, 0x35, 0xFF);
        public static readonly Color32 Cheek = new Color32(0xF2, 0x8B, 0x9B, 0xFF);
        public static readonly Color32 White = new Color32(0xFF, 0xFF, 0xFF, 0xFF);

        // 위 줄부터 적는다. L 밝은 면, B 몸, D 그림자, S 반짝이 색, . 빈 칸.
        static readonly string[] ExclamationRows = { "SSS", "SSS", "SSS", ".S.", ".S.", "...", ".S." };
        static readonly string[] SweatRows = { ".L.", "LLB", "LBB", "BBD", ".D." };
        static readonly string[] SparkleRows = { "..S..", "..S..", "SSSSS", "..S..", "..S.." };

        static readonly Dictionary<CombFace, Sprite> combs = new Dictionary<CombFace, Sprite>();
        static Sprite exclamation, sweat, sparkle;

        public static Sprite Comb(CombFace face)
        {
            if (combs.TryGetValue(face, out Sprite s) && s != null) return s;
            s = Make(DrawComb(face), CombWidth, CombHeight, "Comb" + face);
            combs[face] = s;
            return s;
        }

        public static Sprite Exclamation => exclamation != null ? exclamation : exclamation = FromRows(ExclamationRows, "CombExclamation");
        public static Sprite Sweat => sweat != null ? sweat : sweat = FromRows(SweatRows, "CombSweat");
        public static Sprite Sparkle => sparkle != null ? sparkle : sparkle = FromRows(SparkleRows, "CombSparkle");

        static Color32[] DrawComb(CombFace face)
        {
            var p = new Color32[CombWidth * CombHeight];
            for (int y = 0; y < CombHeight; y++)
                for (int x = 0; x < CombWidth; x++)
                {
                    Color32 c;
                    if (x == 0 || y == 0 || x == CombWidth - 1 || y == CombHeight - 1) c = Shade;
                    else if (y < BandRow) c = Light;
                    else if (y < TeethTop) c = Body;
                    // 빗살: 남색 바탕에 한 칸 걸러 밝은 세로 줄.
                    else c = x % 2 == 1 ? Light : Shade;
                    Set(p, CombWidth, x, y, c);
                }
            // 얼굴은 가운데 칸(x=12)을 축으로 좌우가 같다. 볼은 눈 바깥 아래.
            Dots(p, Cheek, 5, 4, 6, 4, 18, 4, 19, 4);
            switch (face)
            {
                case CombFace.Panic:
                    BigEye(p, 7);
                    BigEye(p, 15);
                    Dots(p, Eye, 12, 3, 11, 4, 13, 4, 12, 5);
                    break;
                case CombFace.Happy:
                    Dots(p, Eye, 7, 3, 8, 2, 9, 3, 15, 3, 16, 2, 17, 3);
                    Dots(p, Eye, 10, 3, 11, 4, 12, 4, 13, 4, 14, 3);
                    break;
                default:
                    // 네모난 눈 2x2, 왼쪽 위 칸이 흰 점. 눈 사이 아래 가로줄 입.
                    Dots(p, Eye, 8, 2, 9, 2, 8, 3, 9, 3, 15, 2, 16, 2, 15, 3, 16, 3);
                    Dots(p, White, 8, 2, 15, 2);
                    Dots(p, Eye, 11, 4, 12, 4, 13, 4);
                    break;
            }
            return p;
        }

        // 3x3 어두운 눈, 가운데만 흰 점. 크게 뜬 눈.
        static void BigEye(Color32[] p, int x0)
        {
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                    Set(p, CombWidth, x0 + x, 1 + y, x == 1 && y == 1 ? White : Eye);
        }

        static void Dots(Color32[] p, Color32 c, params int[] xy)
        {
            for (int i = 0; i + 1 < xy.Length; i += 2) Set(p, CombWidth, xy[i], xy[i + 1], c);
        }

        static void Set(Color32[] p, int width, int x, int y, Color32 c) => p[y * width + x] = c;

        static Sprite FromRows(string[] rows, string name)
        {
            int h = rows.Length, w = rows[0].Length;
            var p = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = rows[y][x];
                    if (ch == '.') continue;
                    Set(p, w, x, y, ch == 'L' ? Light : ch == 'B' ? Body : ch == 'D' ? Shade : Spark);
                }
            return Make(p, w, h, name);
        }

        // 위 줄부터 적은 픽셀을 텍스처 차례(아래 줄부터)로 뒤집어 Point 필터 스프라이트로 만든다.
        static Sprite Make(Color32[] topDown, int w, int h, string name)
        {
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[(h - 1 - y) * w + x] = topDown[y * w + x];
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.DontSave;
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
