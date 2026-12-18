// 벡터가 0인 지점의 종류를 가린다: 털이 그 지점에서 밖으로 퍼지거나 안으로 모여 솟는 곳(튀어나온 곳)인지, 털이 그 지점을 빙 돌기만 하는 곳인지.
// 지점 둘레 작은 원 위에서 털 방향을 읽어, 지점에서 멀어지는 쪽 성분(퍼짐)과 원을 따라 도는 쪽 성분(돎)의 평균을 견준다. 씬을 만지지 않는 순수 함수다.
// 빙 도는 곳에는 표시(둘레 어둡게 하기, 느낌표)를 두지 않는다. ZeroFinder가 이 셈으로 지점을 나눠 Spikes와 Tufts로 내준다.
using System;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class SpikeKindLogic
    {
        /// <summary>지점 둘레를 재는 원의 각반지름(라디안). 아이코스피어 한 칸(세분 3에서 약 0.14)쯤이다.</summary>
        public const float ProbeRadius = 0.12f;
        /// <summary>원 위에서 읽는 자리 수.</summary>
        public const int ProbeSamples = 16;

        /// <summary>center(단위 구 위) 둘레 원에서 털 방향의 퍼짐 성분 평균 spread(밖으로 +, 안으로 -)와 도는 성분 평균 turn(-1~1)을 잰다.
        /// field는 단위 구 위 자리에서 장 벡터를 읽는 함수다. 벡터가 없는 자리는 세지 않는다.</summary>
        public static void Measure(Func<Vector3, Vector3> field, Vector3 center, float radius, int samples, out float spread, out float turn)
        {
            spread = 0f;
            turn = 0f;
            if (field == null || center.sqrMagnitude < 1e-12f) return;
            Vector3 n = center.normalized;
            Vector3 e1 = Vector3.Cross(n, Mathf.Abs(n.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 e2 = Vector3.Cross(n, e1);
            samples = Mathf.Max(4, samples);
            int counted = 0;
            for (int k = 0; k < samples; k++)
            {
                float around = 2f * Mathf.PI * k / samples;
                Vector3 p = (n * Mathf.Cos(radius) + (e1 * Mathf.Cos(around) + e2 * Mathf.Sin(around)) * Mathf.Sin(radius)).normalized;
                Vector3 v = Vector3.ProjectOnPlane(field(p), p);
                if (v.sqrMagnitude < 1e-12f) continue;
                v.Normalize();
                // 그 자리에서 지점 반대쪽(밖)을 가리키는 접선과, 원을 따라 도는 접선.
                Vector3 outward = Vector3.ProjectOnPlane(p - n, p);
                if (outward.sqrMagnitude < 1e-12f) continue;
                outward.Normalize();
                Vector3 along = Vector3.Cross(p, outward);
                spread += Vector3.Dot(v, outward);
                turn += Vector3.Dot(v, along);
                counted++;
            }
            if (counted == 0) return;
            spread /= counted;
            turn /= counted;
        }

        /// <summary>털이 빙 돌기만 하는 곳인지. 지수가 양수이고 도는 성분이 퍼지거나 모이는 성분보다 클 때만 그렇다.
        /// 지수가 음수인 곳(털이 두 쪽에서 모여 다른 두 쪽으로 갈라지는 곳)은 도는 곳이 아니다.</summary>
        public static bool IsWhorl(int index, float spread, float turn)
        {
            return index > 0 && Mathf.Abs(turn) > Mathf.Abs(spread);
        }

        /// <summary>Measure와 IsWhorl을 한 번에: field의 center 지점(지수 index)이 빙 돌기만 하는 곳이면 true.</summary>
        public static bool IsWhorl(Func<Vector3, Vector3> field, Vector3 center, int index)
        {
            if (index <= 0) return false;
            Measure(field, center, ProbeRadius, ProbeSamples, out float spread, out float turn);
            return IsWhorl(index, spread, turn);
        }

        /// <summary>털 다발을 그릴 지점인지. 솟는 곳은 언제나 그린다. 빙 도는 곳은 표시가 없지만, 판정(HairyBallGoal)이 아직 꼬리 쪽으로 보내야 하는 지점으로 세는 동안
        /// (꼬리에서 goalRadiusDegrees 밖)에는 플레이어가 그 지점을 찾을 수 있게 다발만 남긴다.</summary>
        public static bool DrawsTuft(bool whorl, float degreesFromTail, float goalRadiusDegrees)
        {
            return !whorl || degreesFromTail > goalRadiusDegrees;
        }
    }
}
