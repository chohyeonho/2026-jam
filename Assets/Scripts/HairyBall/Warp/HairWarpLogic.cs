// 털 방향대로 휘는 배경(HairWarpBackground)의 셈. 화면도 Unity 오브젝트도 쓰지 않는 순수 함수라 EditMode 시험이 그대로 부른다.
// 좌표는 공의 윤곽을 기준으로 한다: 공의 가운데가 (0, 0)이고 공의 윤곽(둘레)이 반지름 1인 원이다.
// 밀림은 둘레의 털 방향을 따른다. 가운데로 당기지 않는다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>배경 무늬의 종류.</summary>
    public enum HairWarpPattern
    {
        /// <summary>숫자 0과 1의 줄.</summary>
        Digits = 0,
        /// <summary>격자 선.</summary>
        Grid = 1,
    }

    public static class HairWarpLogic
    {
        /// <summary>진행값 0일 때 세기의 몫. 처음부터 빗질에 배경이 조금은 따라 휘어야 원인이 읽힌다.</summary>
        public const float RestFraction = 0.25f;
        /// <summary>둘레에서 털 방향을 읽는 표본 수.</summary>
        public const int DefaultSamples = 24;
        /// <summary>표본을 윤곽에서 카메라 쪽으로 들이는 각도(도). 윤곽 바로 위는 털이 화면에 거의 서 보여 방향이 약하다.</summary>
        public const float RimInsetDegrees = 25f;
        /// <summary>배경 판 테두리에서 밀림이 0에서 다 살아나기까지의 폭(판 크기에 대한 몫).</summary>
        public const float EdgeMargin = 0.12f;
        /// <summary>픽셀 처리의 가로, 세로 칸 수(1920x1080 기준).</summary>
        public const int GridColumns = 240;
        public const int GridRows = 135;
        /// <summary>무늬 그림에서 픽셀 처리 한 칸이 차지하는 점의 수. 2면 반 칸씩 밀리는 것이 칸 평균에서 부드럽게 읽힌다.</summary>
        public const int TexelsPerCell = 2;

        /// <summary>휨의 세기. 끄면 0이고, 진행값 0에서 가장 약하고(maxStrength x RestFraction) 1에서 가장 세다(maxStrength).</summary>
        public static float Strength(bool enabled, float maxStrength, float achievement)
        {
            if (!enabled || maxStrength <= 0f) return 0f;
            return maxStrength * Mathf.Lerp(RestFraction, 1f, Mathf.Clamp01(achievement));
        }

        /// <summary>공의 윤곽에서 distance만큼 떨어진 점의 밀림 몫 0~1. 윤곽에서 1, 닿는 거리(reach)와 그 밖에서 0이고 그 사이는 매끄럽게 준다.</summary>
        public static float Falloff(float distance, float reach)
        {
            if (reach <= 0f || distance >= reach) return 0f;
            float t = 1f - Mathf.Clamp01(distance / reach);
            return t * t * (3f - 2f * t);
        }

        /// <summary>둘레 표본 i의 자리(단위 원 위). 표본은 화면의 각도에 고정되어 있어 공을 돌려도 자리가 바뀌지 않는다.</summary>
        public static Vector2 RimPoint(int i, int count)
        {
            float a = i * Mathf.PI * 2f / Mathf.Max(1, count);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>점 p 쪽 둘레의 털 방향. 둘레 표본들을 p의 각도에 가까운 순으로 매끄럽게 섞는다(가까운 표본 서넛이 거의 다 차지한다).
        /// 표본 하나만 고르지 않으므로 각도가 바뀌어도 값이 튀지 않는다. rimDirections[i]는 RimPoint(i, 길이) 자리의 화면 털 방향이다.</summary>
        public static Vector2 Direction(Vector2 p, Vector2[] rimDirections)
        {
            if (rimDirections == null || rimDirections.Length == 0) return Vector2.zero;
            int count = rimDirections.Length;
            float length = p.magnitude;
            Vector2 sum = Vector2.zero;
            float weights = 0f;
            for (int i = 0; i < count; i++)
            {
                float w = 1f;
                if (length > 1e-4f)
                {
                    float c = Vector2.Dot(p, RimPoint(i, count)) / length;
                    if (c <= 0f) continue;
                    c *= c; // 2제곱
                    c *= c; // 4제곱
                    w = c * c; // 8제곱
                }
                sum += rimDirections[i] * w;
                weights += w;
            }
            return weights > 1e-8f ? sum / weights : Vector2.zero;
        }

        /// <summary>점 p의 무늬가 밀리는 양(공 윤곽 반지름 1 기준). 방향은 그쪽 둘레의 털 방향, 크기는 세기 x 거리 몫이다. 공 안쪽은 윤곽과 같은 몫을 받는다.</summary>
        public static Vector2 Offset(Vector2 p, Vector2[] rimDirections, float strength, float reach)
        {
            if (strength <= 0f) return Vector2.zero;
            float falloff = Falloff(Mathf.Max(0f, p.magnitude - 1f), reach);
            if (falloff <= 0f) return Vector2.zero;
            return Direction(p, rimDirections) * (strength * falloff);
        }

        /// <summary>배경 판 테두리를 붙드는 몫 0~1. u, v는 판 위 자리 0~1이다. 테두리에서 0이고 margin만큼 들어오면 1이다.</summary>
        public static float EdgeHold(float u, float v, float margin)
        {
            float d = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            if (d <= 0f) return 0f;
            if (margin <= 0f) return 1f;
            float t = Mathf.Clamp01(d / margin);
            return t * t * (3f - 2f * t);
        }

        /// <summary>길이가 max를 넘으면 max로 줄인다.</summary>
        public static Vector2 ClampLength(Vector2 v, float max)
        {
            float m = v.magnitude;
            return m > max && m > 1e-8f ? v * (max / m) : v;
        }

        /// <summary>칸마다 0 또는 1을 고르는 고정된 값.</summary>
        public static int Bit(int column, int row)
        {
            unchecked
            {
                int h = column * 73856093 ^ row * 19349663;
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return h & 1;
            }
        }

        // 3x5 숫자 꼴. 윗줄부터, 한 줄은 왼쪽 점이 높은 자리다.
        static readonly int[] GlyphZero = { 0b111, 0b101, 0b101, 0b101, 0b111 };
        static readonly int[] GlyphOne = { 0b010, 0b110, 0b010, 0b010, 0b111 };

        /// <summary>무늬 그림의 점마다 무늬가 있으면 255, 없으면 0. 줄은 아래에서 위로(Texture2D와 같다) 놓인다.
        /// cellSize는 무늬 한 칸의 가로 크기(픽셀 처리 칸 수), texelsPerCell은 픽셀 처리 한 칸의 점 수다.
        /// 숫자는 가로 cellSize, 세로 cellSize x 1.5 칸에 3x5 꼴을 획 굵기 cellSize / 5칸(1 이상)으로 그린다. 격자는 cellSize마다 굵기 cellSize / 8칸(1 이상)의 선이다.</summary>
        public static byte[] Pattern(HairWarpPattern kind, int width, int height, int cellSize, int texelsPerCell)
        {
            width = Mathf.Max(1, width);
            height = Mathf.Max(1, height);
            int k = Mathf.Max(1, texelsPerCell);
            int cell = Mathf.Max(4, cellSize);
            var mask = new byte[width * height];
            if (kind == HairWarpPattern.Grid)
            {
                int step = cell * k;
                int thick = Mathf.Max(1, cell / 8) * k;
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        if (x % step < thick || y % step < thick) mask[y * width + x] = 255;
                return mask;
            }

            int cellW = cell * k;
            int cellH = cell * 3 / 2 * k;
            int unit = Mathf.Max(1, cell / 5) * k;
            int glyphW = unit * 3;
            int glyphH = unit * 5;
            int padX = Mathf.Max(0, (cellW - glyphW) / 2);
            int padY = Mathf.Max(0, (cellH - glyphH) / 2);
            for (int y = 0; y < height; y++)
            {
                int fromTop = height - 1 - y;
                int row = fromTop / cellH;
                int gy = fromTop % cellH - padY;
                if (gy < 0 || gy >= glyphH) continue;
                int line = gy / unit;
                for (int x = 0; x < width; x++)
                {
                    int column = x / cellW;
                    int gx = x % cellW - padX;
                    if (gx < 0 || gx >= glyphW) continue;
                    int[] glyph = Bit(column, row) == 0 ? GlyphZero : GlyphOne;
                    if ((glyph[line] >> (2 - gx / unit) & 1) != 0) mask[y * width + x] = 255;
                }
            }
            return mask;
        }
    }
}
