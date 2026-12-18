// 방 그림 배경을 털 방향대로 일그러뜨리는 셈. 단위는 최종 픽셀 한 칸이다: 화면 세로를 CellsHigh(240)칸으로 보고 가로는 화면비대로 센다.
// 같은 식을 Assets/Art/HairyBallBackdrop/BallBackdrop.shader가 픽셀마다 한다. 여기를 바꾸면 그쪽도 같이 바꾼다.
// 씬도 카메라도 쓰지 않는 순수 함수라 EditMode 시험(Assets/Editor/Tests/BackdropWarpLogicTests.cs)이 그대로 부른다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>집는 점 하나. position은 화면 자리(칸), direction은 그 근처의 단위 털 방향, strength/length/breadth는 미는 칸 수와 털 방향 쪽, 옆쪽 퍼짐(칸).</summary>
    public struct BackdropPinch
    {
        public Vector2 position;
        public Vector2 direction;
        public float strength;
        public float length;
        public float breadth;
    }

    public static class BackdropWarpLogic
    {
        /// <summary>화면 세로의 칸 수.</summary>
        public const float CellsHigh = 240f;
        /// <summary>공 둘레에서 털 방향을 읽는 곳의 수. 셰이더의 배열 길이와 같다.</summary>
        public const int RimCount = 24;
        /// <summary>집는 점의 수. 셰이더의 배열 길이와 같다.</summary>
        public const int PinchCount = 2;
        /// <summary>세기가 목표를 따라가는 시간(초).</summary>
        public const float FollowSeconds = 0.2f;

        /// <summary>평평한 구간의 세기.</summary>
        public const float FlatLevel = 0.45f;

        /// <summary>
        /// 진행도(HairyBallGoal.Achievement, 0~1)에 따른 세기 0~1. 공간의 왜곡 정도 층(WarpLevel)이 없을 때만 쓰는 옛 셈이다.
        /// 층이 있으면 배경은 그 Level을 쓴다(BallBackdropWarp.WantedLevel). 꼴은 WarpLevelLogic.DefaultCurve와 같다:
        /// 0~0.05는 0, 0.05에서 계단으로 0.45, 0.3까지 평평, 0.5에서 1로 둥글게 올랐다가 0.7에서 0.45로 내려와 평평, 0.95부터 0.
        /// </summary>
        public static float LevelFor(float progress)
        {
            float p = Mathf.Clamp01(progress);
            if (p < 0.05f || p >= 0.95f) return 0f;
            if (p <= 0.3f || p >= 0.7f) return FlatLevel;
            if (p <= 0.5f) return Mathf.Lerp(FlatLevel, 1f, Smooth(0.3f, 0.5f, p));
            return Mathf.Lerp(1f, FlatLevel, Smooth(0.5f, 0.7f, p));
        }

        /// <summary>끄면 0, 켜면 LevelFor.</summary>
        public static float LevelFor(bool enabled, float progress) => enabled ? LevelFor(progress) : 0f;

        /// <summary>보이는 세기를 목표 쪽으로 deltaSeconds만큼 부드럽게 옮긴다.</summary>
        public static float Follow(float shown, float target, float deltaSeconds)
        {
            if (deltaSeconds <= 0f) return shown;
            return Mathf.Lerp(shown, target, 1f - Mathf.Exp(-deltaSeconds / FollowSeconds));
        }

        public static float Smooth(float a, float b, float x)
        {
            if (b <= a) return x >= b ? 1f : 0f;
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>공 중심에서 distance(칸) 떨어진 자리의 몫. 안쪽 거리(공 반지름 배) 안은 1, 바깥 거리 밖은 0.</summary>
        public static float Reach(float distance, float ballRadius, float inner, float outer)
        {
            if (ballRadius <= 0f) return 0f;
            return 1f - Smooth(inner * ballRadius, outer * ballRadius, distance);
        }

        static float Frac(float x) => x - Mathf.Floor(x);

        static float Hash(float x, float y) => Frac(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f);

        /// <summary>화면에 고정된 낮은 주파수의 값 잡음 0~1. spacing은 잡음 간격(칸). 시간에 따라 움직이지 않는다.</summary>
        public static float Noise(Vector2 cell, float spacing)
        {
            float s = Mathf.Max(spacing, 1f);
            float px = cell.x / s, py = cell.y / s;
            float ix = Mathf.Floor(px), iy = Mathf.Floor(py);
            float fx = px - ix, fy = py - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Mathf.Lerp(Hash(ix, iy), Hash(ix + 1f, iy), fx);
            float b = Mathf.Lerp(Hash(ix, iy + 1f), Hash(ix + 1f, iy + 1f), fx);
            return Mathf.Lerp(a, b, fy);
        }

        /// <summary>공 중심에서 본 offset 쪽의 털 방향: 화면 각도로 이웃한 둘레 표본 둘을 보간한다. rim은 길이 RimCount, 표본 i는 화면 각도 i/RimCount 바퀴에 있다.</summary>
        public static Vector2 RimDirection(Vector4[] rim, Vector2 offset)
        {
            if (rim == null || rim.Length < RimCount) return Vector2.zero;
            float t = Mathf.Atan2(offset.y, offset.x) * (RimCount / (2f * Mathf.PI));
            if (t < 0f) t += RimCount;
            float floor = Mathf.Floor(t);
            int a = (int)floor % RimCount;
            int b = (a + 1) % RimCount;
            return Vector2.Lerp(rim[a], rim[b], t - floor);
        }

        /// <summary>털 변위(칸): 세기 * 닿는 몫 * 잡음(0.65~1.35) * 털 변위 칸 수 * 그 자리의 털 방향.</summary>
        public static Vector2 HairOffset(Vector2 cell, Vector2 ballCenter, float ballRadius, float level, float hairCells,
            float inner, float outer, float noiseSpacing, Vector4[] rim)
        {
            if (level <= 0f || ballRadius <= 0f) return Vector2.zero;
            Vector2 d = cell - ballCenter;
            float m = Reach(d.magnitude, ballRadius, inner, outer);
            if (m <= 0f) return Vector2.zero;
            float n = Mathf.Lerp(0.65f, 1.35f, Noise(cell, noiseSpacing));
            return RimDirection(rim, d) * (level * m * n * hairCells);
        }

        /// <summary>집는 점 하나가 moved(털 변위로 이미 민 자리, 칸)를 더 미는 양(칸). reach는 밀기 전 자리의 닿는 몫이다.</summary>
        public static Vector2 PinchOffset(Vector2 moved, BackdropPinch pinch, float level, float reach)
        {
            if (level <= 0f || reach <= 0f || pinch.strength == 0f) return Vector2.zero;
            Vector2 a = pinch.direction;
            var b = new Vector2(-a.y, a.x);
            Vector2 q = moved - pinch.position;
            float u = Vector2.Dot(q, a) / Mathf.Max(pinch.length, 0.001f);
            float v = Vector2.Dot(q, b) / Mathf.Max(pinch.breadth, 0.001f);
            float w = Mathf.Exp(-0.5f * (u * u + v * v));
            return a * (level * reach * pinch.strength * w);
        }

        /// <summary>화면 자리 cell(칸)에서 그림을 읽는 자리가 밀리는 양(칸): 털 변위에 집는 점들의 밀기를 더한다. 닿는 거리 밖과 세기 0에서는 0이다.</summary>
        public static Vector2 Offset(Vector2 cell, Vector2 ballCenter, float ballRadius, float level, float hairCells,
            float inner, float outer, float noiseSpacing, Vector4[] rim, BackdropPinch[] pinches)
        {
            if (level <= 0f || ballRadius <= 0f) return Vector2.zero;
            float m = Reach((cell - ballCenter).magnitude, ballRadius, inner, outer);
            if (m <= 0f) return Vector2.zero;
            Vector2 hair = HairOffset(cell, ballCenter, ballRadius, level, hairCells, inner, outer, noiseSpacing, rim);
            Vector2 moved = cell + hair;
            Vector2 total = hair;
            if (pinches != null)
                for (int i = 0; i < pinches.Length; i++) total += PinchOffset(moved, pinches[i], level, m);
            return total;
        }
    }
}
