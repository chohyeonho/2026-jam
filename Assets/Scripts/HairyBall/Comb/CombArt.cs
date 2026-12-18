// 얼굴 달린 파란 빗과 감정 반응 그림을 실행 때 픽셀 단위로 그린다. 크기는 320x180 화면 기준이다.
// 빗 40x18(위 10줄이 몸, 아래 8줄이 빗살), 느낌표 3x7, 땀방울 3x5, 십자 반짝이 5x5. 필터는 Point, 압축은 없다.
// 색은 빗 #74D9F5(밝은 면), #318BD1(몸), #244378(그림자, 눈, 입, 빗살), 반짝이와 느낌표 #FFF2CE다.
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall.Comb
{
    /// <summary>빗 얼굴. 보통(세로로 긴 눈, 작게 웃는 입), 당황(동그랗게 뜬 눈, 오므린 입), 웃음(^ ^ 눈, 활짝 웃는 입).</summary>
    public enum CombFace { Normal, Panic, Happy }

    public static class CombArt
    {
        public const int CombWidth = 40;
        public const int CombHeight = 18;
        const int BodyRows = 10;

        public static readonly Color32 Light = new Color32(0x74, 0xD9, 0xF5, 0xFF);
        public static readonly Color32 Body = new Color32(0x31, 0x8B, 0xD1, 0xFF);
        public static readonly Color32 Shade = new Color32(0x24, 0x43, 0x78, 0xFF);
        public static readonly Color32 Spark = new Color32(0xFF, 0xF2, 0xCE, 0xFF);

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
            // 몸: 모서리를 깎은 직사각형. 테두리는 그림자, 위와 왼쪽 안쪽 한 줄은 밝은 면, 나머지는 몸 색.
            for (int y = 0; y < BodyRows; y++)
                for (int x = 0; x < CombWidth; x++)
                {
                    int edgeX = Mathf.Min(x, CombWidth - 1 - x);
                    int edgeY = Mathf.Min(y, BodyRows - 1 - y);
                    if (edgeX + edgeY < 2) continue;
                    Color32 c = Body;
                    if (edgeX == 0 || edgeY == 0 || edgeX + edgeY == 2) c = Shade;
                    else if (y == 1 || x == 1 || (x == 2 && y == 2)) c = Light;
                    Set(p, CombWidth, x, y, c);
                }
            // 빗살: 두 칸마다 한 줄, 길이는 7과 8을 번갈아.
            for (int x = 2; x < CombWidth - 2; x += 2)
            {
                int length = x % 4 == 2 ? 8 : 7;
                for (int y = BodyRows; y < BodyRows + length; y++) Set(p, CombWidth, x, y, Shade);
            }
            switch (face)
            {
                case CombFace.Panic:
                    Ring(p, 12, 3);
                    Ring(p, 25, 3);
                    Dots(p, Shade, 19, 6, 20, 6, 18, 7, 21, 7, 19, 8, 20, 8);
                    break;
                case CombFace.Happy:
                    Dots(p, Shade, 13, 3, 14, 3, 12, 4, 15, 4, 25, 3, 26, 3, 24, 4, 27, 4);
                    Dots(p, Shade, 16, 6, 23, 6, 17, 7, 18, 7, 19, 7, 20, 7, 21, 7, 22, 7, 18, 8, 19, 8, 20, 8, 21, 8);
                    break;
                default:
                    Dots(p, Shade, 13, 3, 14, 3, 13, 4, 14, 4, 13, 5, 14, 5, 25, 3, 26, 3, 25, 4, 26, 4, 25, 5, 26, 5);
                    Dots(p, Shade, 18, 6, 21, 6, 19, 7, 20, 7);
                    break;
            }
            return p;
        }

        // 3x3 그림자 고리, 가운데만 밝은 면. 동그랗게 뜬 눈.
        static void Ring(Color32[] p, int x0, int y0)
        {
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                    Set(p, CombWidth, x0 + x, y0 + y, x == 1 && y == 1 ? Light : Shade);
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
