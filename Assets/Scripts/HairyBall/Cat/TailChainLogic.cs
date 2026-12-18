// 꼬리 사슬 셈. 꼬리를 마디 몇 개로 이은 줄로 보고, 마디마다 쉬는 자세로 당기는 스프링과 감쇠를 주어 스크립트로 흔든다(물리 엔진 관절이 아니다).
// 순수 함수만 둔다: 마디 자리와 속도, 쉬는 자세의 마디 자리, 뻣뻣함, 감쇠, 지난 시간을 받아 마디 자리와 속도를 다음 값으로 고친다.
// 뿌리(0번 마디)는 쉬는 자세의 뿌리에 붙고, 마디 사이 길이는 쉬는 자세의 마디 사이 길이로 늘 맞춘다. 좌표는 부르는 쪽이 정한다(BallCatParts는 월드).
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class TailChainLogic
    {
        /// <summary>한 번에 셈하는 시간의 한도(초). 프레임이 이보다 길면 나눠 셈한다.</summary>
        public const float MaxStep = 1f / 120f;
        /// <summary>한 프레임에 나눠 셈하는 횟수의 한도. 프레임이 아주 길면(끊김) 그만큼만 셈하고 나머지 시간은 버린다.</summary>
        public const int MaxSubSteps = 8;
        /// <summary>끝 마디의 뻣뻣함 몫. 뿌리 쪽은 1이고 끝으로 갈수록 이 값까지 줄어 끝이 더 늦게 따라온다. 너무 흐물 0.2, 너무 뻣뻣 1, 중간 0.6.</summary>
        public const float TipSoftness = 0.6f;
        /// <summary>마디 속도의 한도: 초당 마디 사이 길이의 이 배수. 공이 한 프레임에 크게 돌아도 꼬리가 채찍처럼 휘돌지 않게 한다.</summary>
        public const float MaxSpeedPerSegment = 30f;

        /// <summary>사슬을 deltaSeconds만큼 나아가게 한다. positions와 velocities를 그 자리에서 고친다. 세 배열의 길이는 같고 0번이 뿌리다.
        /// rest는 쉬는 자세의 마디 자리(뿌리 포함)이고, 마디 사이 길이는 rest의 이웃 마디 사이 거리다.
        /// stiffness는 쉬는 자세로 당기는 세기(거리 1마다 가속도), damping은 속도를 줄이는 세기(속도 1마다 감속)다.</summary>
        public static void Step(Vector3[] positions, Vector3[] velocities, Vector3[] rest, float stiffness, float damping, float deltaSeconds)
        {
            if (positions == null || velocities == null || rest == null) return;
            int count = Mathf.Min(positions.Length, Mathf.Min(velocities.Length, rest.Length));
            if (count == 0) return;
            positions[0] = rest[0];
            velocities[0] = Vector3.zero;
            if (deltaSeconds <= 0f)
            {
                Constrain(positions, rest, count);
                return;
            }
            int steps = Mathf.Clamp(Mathf.CeilToInt(deltaSeconds / MaxStep), 1, MaxSubSteps);
            float h = Mathf.Min(deltaSeconds / steps, MaxStep);
            stiffness = Mathf.Max(stiffness, 0f);
            damping = Mathf.Max(damping, 0f);
            for (int s = 0; s < steps; s++)
            {
                for (int i = 1; i < count; i++)
                {
                    float k = stiffness * Mathf.Lerp(1f, TipSoftness, i / (float)(count - 1));
                    Vector3 acceleration = (rest[i] - positions[i]) * k - velocities[i] * damping;
                    Vector3 velocity = velocities[i] + acceleration * h;
                    Vector3 moved = positions[i] + velocity * h;
                    // 마디 사이 길이를 맞춘다: 앞 마디(이미 옮긴 자리)에서 길이만큼 떨어진 자리로 당긴다.
                    Vector3 restLink = rest[i] - rest[i - 1];
                    float length = restLink.magnitude;
                    Vector3 link = moved - positions[i - 1];
                    float distance = link.magnitude;
                    Vector3 direction = distance > 1e-6f ? link / distance : (length > 1e-6f ? restLink / length : Vector3.zero);
                    Vector3 placed = positions[i - 1] + direction * length;
                    // 속도는 실제로 옮겨 간 만큼으로 다시 잡는다(당겨진 몫이 속도에 든다).
                    velocity = (placed - positions[i]) / h;
                    float maxSpeed = MaxSpeedPerSegment * length;
                    if (velocity.sqrMagnitude > maxSpeed * maxSpeed) velocity = velocity.normalized * maxSpeed;
                    positions[i] = placed;
                    velocities[i] = velocity;
                }
            }
        }

        /// <summary>사슬을 쉬는 자세에 그대로 놓고 속도를 0으로 한다.</summary>
        public static void Reset(Vector3[] positions, Vector3[] velocities, Vector3[] rest)
        {
            if (positions == null || velocities == null || rest == null) return;
            int count = Mathf.Min(positions.Length, Mathf.Min(velocities.Length, rest.Length));
            for (int i = 0; i < count; i++)
            {
                positions[i] = rest[i];
                velocities[i] = Vector3.zero;
            }
        }

        /// <summary>쉬는 자세에서 가장 멀리 벗어난 마디의 거리.</summary>
        public static float MaxOffset(Vector3[] positions, Vector3[] rest)
        {
            float max = 0f;
            int count = Mathf.Min(positions.Length, rest.Length);
            for (int i = 0; i < count; i++) max = Mathf.Max(max, (positions[i] - rest[i]).magnitude);
            return max;
        }

        /// <summary>뿌리에서 direction 쪽으로 곧게 뻗은 쉬는 자세. 마디 사이 길이는 모두 segmentLength다.</summary>
        public static Vector3[] StraightRest(Vector3 root, Vector3 direction, float segmentLength, int segments)
        {
            Vector3 unit = direction.sqrMagnitude < 1e-8f ? Vector3.back : direction.normalized;
            var rest = new Vector3[Mathf.Max(segments, 1) + 1];
            for (int i = 0; i < rest.Length; i++) rest[i] = root + unit * (segmentLength * i);
            return rest;
        }

        // 시간이 흐르지 않을 때: 자리만 마디 사이 길이에 맞춘다.
        static void Constrain(Vector3[] positions, Vector3[] rest, int count)
        {
            for (int i = 1; i < count; i++)
            {
                Vector3 restLink = rest[i] - rest[i - 1];
                float length = restLink.magnitude;
                Vector3 link = positions[i] - positions[i - 1];
                float distance = link.magnitude;
                Vector3 direction = distance > 1e-6f ? link / distance : (length > 1e-6f ? restLink / length : Vector3.zero);
                positions[i] = positions[i - 1] + direction * length;
            }
        }
    }
}
