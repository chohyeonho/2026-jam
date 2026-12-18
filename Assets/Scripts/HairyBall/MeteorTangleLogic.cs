// 별똥별이 떨어져 털이 다시 뭉치는 것의 셈. 상태 없는 순수 함수만 둔다(MeteorTangle이 부른다).
// 언제 떨어지는가(Step), 어디에 떨어지는가(RandomDirection), 닿은 둘레의 털이 어떻게 흐트러지는가(Scrambled), 뽈록 솟는 높이의 곡선(BumpCurve).
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class MeteorTangleLogic
    {
        /// <summary>시간을 deltaSeconds만큼 보내고, 이번에 별똥별을 띄울 때면 true. 꺼져 있거나, 아직 한 번도 빗지 않았거나, 정리가 끝났으면 시간이 흐르지 않고 늘 false다.
        /// 처음 빗은 뒤 intervalSeconds가 지날 때마다 한 번 true가 된다.</summary>
        public static bool Step(ref float sinceLast, float deltaSeconds, float intervalSeconds, bool enabled, bool brushed, bool cleared)
        {
            if (!enabled || !brushed || cleared) return false;
            float interval = Mathf.Max(intervalSeconds, 0.05f);
            sinceLast += Mathf.Max(0f, deltaSeconds);
            if (sinceLast < interval) return false;
            sinceLast = 0f;
            return true;
        }

        /// <summary>공 겉의 고른 랜덤 방향(단위 벡터). 보이는 면과 안 보이는 면을 가리지 않는다. 같은 씨앗의 rng면 같은 차례로 같은 자리가 나온다.</summary>
        public static Vector3 RandomDirection(System.Random rng)
        {
            if (rng == null) return Vector3.up;
            float y = 1f - 2f * (float)rng.NextDouble();
            float phi = 2f * Mathf.PI * (float)rng.NextDouble();
            float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            return new Vector3(Mathf.Cos(phi) * ring, y, Mathf.Sin(phi) * ring).normalized;
        }

        /// <summary>닿은 자리 center(단위 벡터) 둘레 radius(각거리, 라디안) 안의 한 점 n의 털 벡터 v를 흐트러뜨린 값.
        /// 털이 닿은 자리에서 사방으로 밀려 눕고, 한가운데로 갈수록 짧아져 그 자리에 털이 솟는 지점이 생긴다.
        /// 세기 strength(0~1)는 한가운데에서 그만큼, 반지름 끝에서 0만큼 섞는다. mean은 장 벡터의 평균 길이. 반지름 밖이면 v 그대로이고 changed가 false다.</summary>
        public static Vector3 Scrambled(Vector3 n, Vector3 v, Vector3 center, float radius, float strength, float mean, out bool changed)
        {
            changed = false;
            if (radius <= 0f || strength <= 0f || center.sqrMagnitude < 1e-12f || n.sqrMagnitude < 1e-12f) return v;
            Vector3 c = center.normalized;
            Vector3 p = n.normalized;
            float distance = Mathf.Acos(Mathf.Clamp(Vector3.Dot(p, c), -1f, 1f));
            if (distance >= radius) return v;
            float u = distance / radius;
            float weight = Mathf.Clamp01(strength) * (1f - u * u * (3f - 2f * u));
            Vector3 outward = Vector3.ProjectOnPlane(p - c, p);
            Vector3 target = outward.sqrMagnitude > 1e-12f ? outward.normalized * (mean * u) : Vector3.zero;
            changed = true;
            return Vector3.Lerp(v, target, weight);
        }

        /// <summary>뽈록의 곡선: 시간 몫 t(0~1)에서 솟는 높이의 몫 0~1. 0에서 0, 가운데에서 1, 1에서 다시 0(부풀었다 가라앉는다).</summary>
        public static float BumpCurve(float t)
        {
            return Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
        }
    }
}
