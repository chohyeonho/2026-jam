// 털 방향대로 배경을 미는 셈. 화면 좌표는 '높이 단위'로 쓴다: 세로는 뷰포트 y(0~1), 가로는 뷰포트 x에 화면비를 곱한 값이라 가로세로 거리가 같다.
// 공 둘레에서 읽은 표본(화면 자리와 화면에 투영한 털 방향)을 받아, 화면의 한 점이 얼마나 어느 쪽으로 밀리는지 돌려준다.
// 같은 셈을 Assets/Art/HairyBallFur/HairyBallBackgroundWarp.shader가 정점과 픽셀마다 한다. 여기를 바꾸면 그쪽도 같이 바꾼다.
// 씬도 카메라도 쓰지 않는 순수 함수라 EditMode 시험(Assets/Tests/Editor/HairWarpLogicTests.cs)이 그대로 부른다.
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>공 둘레 표본 하나. position은 화면 자리(높이 단위), push는 그 자리 털이 화면에서 향하는 쪽(길이 0~1, 앞뒤 가중치가 곱해진 값).</summary>
    public struct HairWarpSample
    {
        public Vector2 position;
        public Vector2 push;

        public HairWarpSample(Vector2 position, Vector2 push)
        {
            this.position = position;
            this.push = push;
        }
    }

    public static class HairWarpLogic
    {
        /// <summary>진행값 0일 때의 세기 몫. 0이라 처음에는 전혀 휘지 않고, 진행값이 오르면서만 휜다(현호님이 고른 것).</summary>
        public const float StartShare = 0f;
        /// <summary>표본 가중치의 부드러움(공 반지름 배 거리의 제곱에 더한다). 작을수록 가장 가까운 표본 하나만 따른다.</summary>
        public const float Softness = 0.01f;
        /// <summary>픽셀 처리의 가로 칸 수. 한 칸씩 밀 때의 칸 크기를 여기서 센다.</summary>
        public const int GridWidth = 240;

        /// <summary>진행값(HairyBallGoal.Achievement, 0~1)에 따른 세기 몫. 0에서 StartShare, 1에서 1.</summary>
        public static float Gain(float achievement) => Mathf.Lerp(StartShare, 1f, Mathf.Clamp01(achievement));

        /// <summary>밀림의 크기(공 반지름 배). 끄면 0, 켜면 세기에 진행값 몫을 곱한다.</summary>
        public static float Amount(bool on, float strength, float achievement) => on ? Mathf.Max(0f, strength) * Gain(achievement) : 0f;

        /// <summary>공 겉에서 distance만큼 떨어진 점의 몫. 공에 붙어 있으면 1, 닿는 거리 reach에서 0, 그 밖은 0. 사이는 부드럽게 줄어든다.</summary>
        public static float Falloff(float distance, float reach)
        {
            if (reach <= 0f || distance >= reach) return 0f;
            float t = 1f - Mathf.Clamp01(distance / reach);
            return t * t * (3f - 2f * t);
        }

        /// <summary>표본이 카메라를 향하는 정도(facing: 법선과 카메라 쪽 방향의 내적)에 따른 가중치. 0 아래는 0, band 위는 1, 사이는 부드럽게 이어져 공이 돌 때 방향이 튀지 않는다.</summary>
        public static float FacingWeight(float facing, float band)
        {
            if (band <= 0f) return facing > 0f ? 1f : 0f;
            float t = Mathf.Clamp01(facing / band);
            return t * t * (3f - 2f * t);
        }

        /// <summary>한 칸씩 밀기: cell이 0보다 크면 가로세로를 cell의 배수로 맞춘다. 0이면 그대로 둔다.</summary>
        public static Vector2 Snap(Vector2 value, float cell)
        {
            if (cell <= 0f) return value;
            return new Vector2(Mathf.Floor(value.x / cell + 0.5f) * cell, Mathf.Floor(value.y / cell + 0.5f) * cell);
        }

        /// <summary>한 칸의 크기(높이 단위). 가로 GridWidth칸이 화면 가로(화면비)를 채운다.</summary>
        public static float CellSize(float aspect) => aspect / GridWidth;

        /// <summary>point에서의 미는 방향: 가까운 표본일수록 크게 따르는 가중 평균. 가중치는 1 / (거리² + Softness)², 거리는 공 반지름 배.</summary>
        public static Vector2 Direction(Vector2 point, IReadOnlyList<HairWarpSample> samples, int count, float ballRadius)
        {
            if (samples == null || ballRadius <= 1e-5f) return Vector2.zero;
            int n = Mathf.Min(count, samples.Count);
            Vector2 sum = Vector2.zero;
            float total = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = (point - samples[i].position) / ballRadius;
                float w = 1f / (d.sqrMagnitude + Softness);
                w *= w;
                sum += samples[i].push * w;
                total += w;
            }
            return total > 0f ? sum / total : Vector2.zero;
        }

        /// <summary>
        /// 화면의 한 점 point가 밀리는 양(높이 단위). ballCenter와 ballRadius는 화면 위 공의 가운데와 반지름,
        /// reachRadii는 닿는 거리(공 반지름 배), amount는 Amount()가 준 크기(공 반지름 배), cell은 한 칸씩 밀 때의 칸 크기(0이면 부드럽게).
        /// 공 겉에서 멀수록 작고 닿는 거리 밖은 0이다.
        /// </summary>
        public static Vector2 Displacement(Vector2 point, Vector2 ballCenter, float ballRadius, float reachRadii, float amount,
            IReadOnlyList<HairWarpSample> samples, int count, float cell)
        {
            if (amount <= 0f || ballRadius <= 1e-5f) return Vector2.zero;
            float distance = Mathf.Max(0f, (point - ballCenter).magnitude - ballRadius);
            float falloff = Falloff(distance, reachRadii * ballRadius);
            if (falloff <= 0f) return Vector2.zero;
            Vector2 push = Direction(point, samples, count, ballRadius) * (amount * ballRadius * falloff);
            return Snap(push, cell);
        }

        /// <summary>
        /// 둘레 표본 index(0..count-1)의 구 법선(단위 벡터). toCamera는 공 가운데에서 카메라 쪽 단위 벡터, right와 up은 그에 수직인 화면 가로세로 쪽 단위 벡터,
        /// radiusOverDistance는 공 반지름 / 카메라까지 거리(이 값이 윤곽의 자리다), inset은 윤곽에서 보이는 쪽으로 들인 몫.
        /// 표본은 공이 아니라 화면에 붙어 있어, 공을 돌려도 자리가 그대로이고 읽는 털 방향만 이어서 바뀐다.
        /// </summary>
        public static Vector3 RimNormal(int index, int count, Vector3 toCamera, Vector3 right, Vector3 up, float radiusOverDistance, float inset)
        {
            float angle = count > 0 ? index * Mathf.PI * 2f / count : 0f;
            float cos = Mathf.Clamp(radiusOverDistance + inset, 0f, 1f);
            float sin = Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos));
            Vector3 around = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
            return (toCamera * cos + around * sin).normalized;
        }
    }
}
