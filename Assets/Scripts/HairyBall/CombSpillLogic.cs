// 빗이 민 털이 둘레로 밀려 쌓이는 셈. 빗 자리 앞쪽(끄는 쪽)과 양옆의 털은 끄는 방향에서 옆으로 갈라져 눕고 짧아져(서서) 흐트러진다.
// 뒤쪽(이미 지나온 쪽)은 흐트러지지 않는다. 그래서 먼저 빗어 둔 곳의 뒤에서 그쪽으로 빗으면 빗어 둔 곳이 다시 흐트러진다.
// 무작위가 없다. 같은 입력이면 같은 결과다. Unity 장면 없이 부르는 순수 함수다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class CombSpillLogic
    {
        /// <summary>흐트러진 털이 짧아지는 몫. 세기 w로 흐트러지면 길이에 (1 - LiftShare * w)를 곱한다. 짧은 털은 선다(standUpLength).</summary>
        public const float LiftShare = 0.5f;
        /// <summary>정확히 옆(끄는 방향과 90도)에서 이 코사인만큼 더 뒤로 가면 흐트러짐이 0이 된다. 0.5면 120도부터 0이다.</summary>
        public const float BehindCut = 0.5f;

        /// <summary>
        /// 빗 자리 center(단위 구 위)를 drag 쪽으로 끌 때, 구 위 한 점 point가 받는 흐트러짐의 세기(0~1)와 밀리는 방향 push(point 접평면 위 단위 벡터)를 낸다.
        /// 세기 = strength * 거리 몫 * 방향 몫.
        /// 거리 몫: 빗 한가운데 0, 빗 가장자리(brushRadius)에서 1, 닿는 거리(brushRadius * reachScale)에서 0. 그 밖은 0.
        /// 방향 몫: 바로 앞 1, 정확히 옆 sideRatio, 옆에서 뒤로 갈수록 줄어 120도부터 0.
        /// 밀리는 방향: 끄는 방향에 직각이고 그 점이 있는 옆쪽을 향한다(털이 빗 앞에서 양옆으로 갈라진다).
        /// </summary>
        public static float Weight(Vector3 center, Vector3 drag, Vector3 point, float brushRadius, float reachScale,
            float strength, float sideRatio, bool enabled, out Vector3 push)
        {
            push = Vector3.zero;
            if (!enabled || strength <= 0f) return 0f;
            if (center.sqrMagnitude < 1e-12f || point.sqrMagnitude < 1e-12f) return 0f;
            Vector3 c = center.normalized;
            Vector3 n = point.normalized;
            float radius = Mathf.Max(brushRadius, 1e-4f);
            float outer = radius * Mathf.Max(reachScale, 1f);
            float distance = Mathf.Acos(Mathf.Clamp(Vector3.Dot(n, c), -1f, 1f));
            if (distance >= outer) return 0f;

            Vector3 t = Vector3.ProjectOnPlane(drag, c);
            if (t.sqrMagnitude < 1e-12f) return 0f;
            t.Normalize();
            Vector3 offset = Vector3.ProjectOnPlane(n - c, c);
            if (offset.sqrMagnitude < 1e-12f) return 0f;
            Vector3 u = offset.normalized;

            float weight = Mathf.Clamp01(strength) * DistanceShare(distance, radius, outer) * BearingShare(Vector3.Dot(u, t), sideRatio);
            if (weight <= 0f) return 0f;

            Vector3 left = Vector3.Cross(c, t);
            float side = Vector3.Dot(u, left) >= 0f ? 1f : -1f;
            Vector3 atPoint = Vector3.ProjectOnPlane(side * left, n);
            if (atPoint.sqrMagnitude < 1e-12f) return 0f;
            push = atPoint.normalized;
            return weight;
        }

        /// <summary>거리 몫 0~1. 빗 한가운데 0, 빗 가장자리 1, 닿는 거리 끝 0.</summary>
        public static float DistanceShare(float distance, float radius, float outer)
        {
            if (distance < 0f || distance >= outer) return 0f;
            if (distance <= radius) return SmoothStep01(distance / Mathf.Max(radius, 1e-6f));
            float band = outer - radius;
            if (band < 1e-6f) return 0f;
            return 1f - SmoothStep01((distance - radius) / band);
        }

        /// <summary>방향 몫 0~1. forward는 끄는 방향과 그 점 쪽 방향의 코사인이다. 바로 앞(1) 1, 옆(0) sideRatio, 뒤로 BehindCut 넘게 가면 0.</summary>
        public static float BearingShare(float forward, float sideRatio)
        {
            float side = Mathf.Clamp01(sideRatio);
            forward = Mathf.Clamp(forward, -1f, 1f);
            if (forward >= 0f) return Mathf.Lerp(side, 1f, forward);
            return side * Mathf.Clamp01(1f + forward / BehindCut);
        }

        /// <summary>털 벡터 vector를 세기 weight로 흐트러뜨린다. push 쪽(길이 mean)으로 섞고, 길이를 (1 - LiftShare * weight)배로 줄인다.</summary>
        public static Vector3 Disturb(Vector3 vector, Vector3 push, float weight, float mean)
        {
            weight = Mathf.Clamp01(weight);
            if (weight <= 0f) return vector;
            Vector3 mixed = Vector3.Lerp(vector, push * mean, weight);
            return mixed * (1f - LiftShare * weight);
        }

        static float SmoothStep01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
