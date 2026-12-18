// 별똥별이 떨어져 털이 다시 뭉치는 것의 셈. 상태 없는 순수 함수만 둔다(MeteorTangle이 부른다).
// 언제 떨어지는가(Step), 어디에 떨어지는가(RandomDirection), 닿은 둘레의 털이 어떻게 흐트러지는가(Scrambled, TangledDirection), 뽈록 솟는 높이의 곡선(BumpCurve).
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

        /// <summary>공 겉의 점 n(단위 벡터)에서의 '뭉친 털' 방향: 겉면 위의 단위 벡터이고, 이웃한 점끼리도 제각각인 방향이다(자리마다 정해진 값이라 같은 자리는 늘 같은 방향).
        /// 빗기 전의 흐트러진 털처럼 꼬리 쪽을 향한 것은 넷에 하나쯤뿐이다.</summary>
        public static Vector3 TangledDirection(Vector3 n)
        {
            if (n.sqrMagnitude < 1e-12f) return Vector3.zero;
            Vector3 p = n.normalized;
            Vector3 a = Vector3.Cross(p, Mathf.Abs(p.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 b = Vector3.Cross(p, a);
            float h = Mathf.Sin(p.x * 127.1f + p.y * 311.7f + p.z * 74.7f) * 43758.5453f;
            float angle = (h - Mathf.Floor(h)) * 2f * Mathf.PI;
            return (a * Mathf.Cos(angle) + b * Mathf.Sin(angle)).normalized;
        }

        /// <summary>닿은 자리 center(단위 벡터) 둘레 radius(각거리, 라디안) 안의 한 점 n의 털 벡터 v를 흐트러뜨린 값.
        /// 털이 빗기기 전의 뭉친 상태로 돌아간다: 꼬리를 향하던 방향을 잃고 자리마다 제각각인 방향(TangledDirection)으로 눕고, 한가운데에서는 짧아져 그 자리에 털이 솟는 지점이 생긴다.
        /// 세기 strength(0~1)는 반지름의 4분의 3쯤까지 거의 그만큼, 반지름 끝에서 0만큼 섞는다(1 - u^4). mean은 장 벡터의 평균 길이. 반지름 밖이면 v 그대로이고 changed가 false다.</summary>
        public static Vector3 Scrambled(Vector3 n, Vector3 v, Vector3 center, float radius, float strength, float mean, out bool changed)
        {
            changed = false;
            if (radius <= 0f || strength <= 0f || center.sqrMagnitude < 1e-12f || n.sqrMagnitude < 1e-12f) return v;
            Vector3 c = center.normalized;
            Vector3 p = n.normalized;
            float distance = Mathf.Acos(Mathf.Clamp(Vector3.Dot(p, c), -1f, 1f));
            if (distance >= radius) return v;
            float u = distance / radius;
            float u2 = u * u;
            float weight = Mathf.Clamp01(strength) * (1f - u2 * u2);
            Vector3 target = TangledDirection(p) * (mean * Mathf.Clamp01(u * 3f));
            changed = true;
            return Vector3.Lerp(v, target, weight);
        }

        /// <summary>뽈록의 곡선: 시간 몫 t(0~1)에서 솟는 높이의 몫 0~1. 0에서 0, 가운데에서 1, 1에서 다시 0(부풀었다 가라앉는다).</summary>
        public static float BumpCurve(float t)
        {
            return Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
        }

        // 털 뭉치가 튀는 곡선에서 첫 번 솟음이 차지하는 시간 몫과 다시 톡 튀는 높이의 몫.
        const float HopFirst = 0.62f;
        const float HopRebound = 0.3f;

        /// <summary>털 뭉치가 튀는 곡선: 시간 몫 t(0~1)에서 솟는 높이의 몫 0~1. 처음 HopFirst 동안 톡 솟아(t = HopFirst/2에서 1) 내려앉고, 남은 동안 HopRebound만큼 한 번 더 작게 튀었다가 0으로 앉는다.</summary>
        public static float HopCurve(float t)
        {
            t = Mathf.Clamp01(t);
            if (t < HopFirst)
            {
                float s = t / HopFirst;
                return 4f * s * (1f - s);
            }
            float r = (t - HopFirst) / (1f - HopFirst);
            return HopRebound * 4f * r * (1f - r);
        }

        /// <summary>흰 고리의 반지름(닿은 자리에서 잰 각거리, 라디안): 시간 몫 t(0~1)에서 끝 크기 end의 0.2배로 떠서 처음에 빠르고 곧 느려지며 end까지 커진다.</summary>
        public static float RingAngle(float t, float end)
        {
            float rest = 1f - Mathf.Clamp01(t);
            return Mathf.Lerp(end * 0.2f, end, 1f - rest * rest);
        }

        /// <summary>흰 고리의 진하기: 시간 몫 t(0~1)에서 1로 떠서 1에서 0이 된다(1 - t^power). power가 클수록 끝 가까이까지 또렷하다가 마지막에 빨리 옅어진다.</summary>
        public static float RingFade(float t, float power = 2f)
        {
            t = Mathf.Clamp01(t);
            return 1f - Mathf.Pow(t, Mathf.Max(power, 0.01f));
        }
    }
}
