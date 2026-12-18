// 꼬리 사슬 셈. 꼬리를 길이가 고정된 마디 몇 개로 보고, 마디마다 '방향'만 흔든다(물리 엔진 관절이 아니다). 로프가 아니라 탄성 있는 가는 막대에 가깝다.
// 순수 함수만 둔다. 상태(TailChainState)는 마디마다 단위 방향과 각속도다. 자리는 뿌리에서부터 방향 x 마디 길이를 차례로 더해 조립하니 길이는 늘 고정이다.
// 첫 마디(0번)는 꼬리 자리의 바깥 방향(공 겉 법선)에 고정한다. 나머지 마디는 부모 마디를 따라 도는 쉬는 꼴로 당기는 스프링 댐퍼(진동수 Hz, 감쇠비)로 움직이고,
// 이웃 마디 사이 각도 제한과 공 파고듦 막기를 같은 걸음에서 한다. 중력은 없다. 좌표는 부르는 쪽이 정한다(BallCatParts는 월드).
using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>꼬리 흔들림 값 묶음. HairyBallSettings의 꼬리 흔들림 칸에서 읽는다(From). 설정이 없으면 Default다.</summary>
    [System.Serializable]
    public struct TailChainTuning
    {
        /// <summary>마디 수(첫 고정 마디 포함).</summary>
        public int nodes;
        /// <summary>뿌리 쪽 마디의 고유 진동수(Hz).</summary>
        public float rootHz;
        /// <summary>끝 마디의 고유 진동수(Hz).</summary>
        public float tipHz;
        /// <summary>뿌리 쪽 마디의 감쇠비(1이면 임계 감쇠, 작을수록 더 출렁인다).</summary>
        public float rootDamping;
        /// <summary>끝 마디의 감쇠비.</summary>
        public float tipDamping;
        /// <summary>뿌리 쪽 이웃 마디 사이 각도 제한(도).</summary>
        public float rootLimitDegrees;
        /// <summary>끝 쪽 이웃 마디 사이 각도 제한(도).</summary>
        public float tipLimitDegrees;
        /// <summary>고정 걸음(초).</summary>
        public float stepSeconds;
        /// <summary>한 프레임에 밟는 걸음의 한도. 넘는 시간은 버린다.</summary>
        public int maxSteps;

        public static TailChainTuning Default => new TailChainTuning
        {
            nodes = 7,
            rootHz = 6.5f,
            tipHz = 3.5f,
            rootDamping = 0.75f,
            tipDamping = 0.55f,
            rootLimitDegrees = 18f,
            tipLimitDegrees = 32f,
            stepSeconds = 1f / 120f,
            maxSteps = 8,
        };

        /// <summary>설정 에셋의 꼬리 흔들림 칸을 읽는다. 에셋이 없으면 Default.</summary>
        public static TailChainTuning From(HairyBallSettings settings)
        {
            if (settings == null) return Default;
            return new TailChainTuning
            {
                nodes = Mathf.Clamp(settings.tailSwayNodes, 2, 16),
                rootHz = settings.tailSwayRootHz,
                tipHz = settings.tailSwayTipHz,
                rootDamping = settings.tailSwayRootDamping,
                tipDamping = settings.tailSwayTipDamping,
                rootLimitDegrees = settings.tailSwayRootLimitDegrees,
                tipLimitDegrees = settings.tailSwayTipLimitDegrees,
                stepSeconds = 1f / Mathf.Clamp(settings.tailSwayStepsPerSecond, 30, 480),
                maxSteps = Mathf.Max(settings.tailSwayMaxSteps, 1),
            };
        }
    }

    /// <summary>꼬리 사슬의 상태: 마디마다 단위 방향과 각속도(방향이 초당 도는 빠르기, 방향에 수직인 벡터, 라디안/초).</summary>
    public class TailChainState
    {
        public readonly Vector3[] directions;
        public readonly Vector3[] angularVelocities;
        /// <summary>아직 걸음으로 밟지 않고 남은 시간(초).</summary>
        public float carry;
        /// <summary>쉬는 꼴로 한 번이라도 초기화했는지. 아니면 첫 Step이 초기화한다.</summary>
        public bool ready;
        /// <summary>마지막 걸음에서 모든 마디가 쉬는 꼴에 멈춰 잤는지.</summary>
        public bool asleep;

        public int Count => directions.Length;

        public TailChainState(int nodes)
        {
            nodes = Mathf.Max(nodes, 1);
            directions = new Vector3[nodes];
            angularVelocities = new Vector3[nodes];
            for (int i = 0; i < nodes; i++) directions[i] = Vector3.back;
        }
    }

    public static class TailChainLogic
    {
        /// <summary>재우는 문턱: 쉬는 꼴과의 각도 차(라디안). 이보다 작고 각속도도 SleepSpeed보다 작으면 쉬는 꼴에 놓고 각속도를 0으로 한다.</summary>
        public const float SleepAngle = 0.001f;
        /// <summary>재우는 문턱: 각속도(라디안/초).</summary>
        public const float SleepSpeed = 0.03f;
        /// <summary>한 걸음에 방향이 도는 각의 한도(라디안).</summary>
        public const float MaxTurnPerStep = 1f;

        /// <summary>쉬는 자세의 마디 자리(뿌리 포함, 마디 수 + 1개)에서 마디마다의 쉬는 방향(단위 벡터)을 뽑아 directions에 채운다.</summary>
        public static void RestDirections(Vector3[] restPoints, Vector3[] directions)
        {
            if (restPoints == null || directions == null) return;
            Vector3 last = Vector3.back;
            for (int i = 0; i < directions.Length; i++)
            {
                if (i + 1 < restPoints.Length)
                {
                    Vector3 link = restPoints[i + 1] - restPoints[i];
                    if (link.sqrMagnitude > 1e-12f) last = link.normalized;
                }
                directions[i] = last;
            }
        }

        /// <summary>쉬는 꼴: 첫 마디를 normal에 놓고, 다음 마디들은 rest의 이웃 마디 사이 꺾임을 그대로 지켜 차례로 놓은 방향들을 directions에 채운다.</summary>
        public static void RestPose(Vector3 normal, Vector3[] rest, Vector3[] directions)
        {
            if (rest == null || directions == null) return;
            int count = Mathf.Min(rest.Length, directions.Length);
            if (count == 0) return;
            directions[0] = Unit(normal, Vector3.back);
            for (int i = 1; i < count; i++) directions[i] = Target(rest[i - 1], rest[i], directions[i - 1]);
        }

        /// <summary>상태를 쉬는 꼴에 놓고 각속도와 남은 시간을 0으로 한다. 꼬리가 길이 0에서 자라기 시작할 때 부른다.</summary>
        public static void Reset(TailChainState state, Vector3 normal, Vector3[] rest)
        {
            if (state == null || rest == null) return;
            RestPose(normal, rest, state.directions);
            for (int i = 0; i < state.Count; i++) state.angularVelocities[i] = Vector3.zero;
            state.carry = 0f;
            state.ready = true;
            state.asleep = true;
        }

        /// <summary>사슬을 deltaSeconds만큼 나아가게 한다. 밟은 걸음 수를 돌려준다.
        /// normal은 꼬리 자리의 바깥 방향(첫 마디가 여기에 고정된다), rest는 마디마다의 쉬는 방향(공과 함께 돈 지금 값, 이웃 사이 꺾임만 쓴다),
        /// root는 뿌리 자리, segmentLength는 마디 길이, center와 radius는 공이다(radius가 0 이하면 공을 보지 않는다).
        /// 시간은 고정 걸음(tuning.stepSeconds)으로만 밟고 남는 시간은 다음 부름으로 넘긴다. 한 번에 tuning.maxSteps까지만 밟고 그보다 밀린 시간은 버린다.</summary>
        public static int Step(TailChainState state, Vector3 normal, Vector3[] rest, Vector3 root, float segmentLength, Vector3 center, float radius, TailChainTuning tuning, float deltaSeconds)
        {
            if (state == null || rest == null) return 0;
            int count = Mathf.Min(state.Count, rest.Length);
            if (count == 0) return 0;
            normal = Unit(normal, Vector3.back);
            if (!state.ready)
            {
                Reset(state, normal, rest);
                return 0;
            }
            state.directions[0] = normal;
            state.angularVelocities[0] = Vector3.zero;

            float h = Mathf.Clamp(tuning.stepSeconds, 1f / 1000f, 1f / 30f);
            int maxSteps = Mathf.Max(tuning.maxSteps, 1);
            int steps = 0;
            if (deltaSeconds > 0f && float.IsFinite(deltaSeconds))
            {
                state.carry += deltaSeconds;
                steps = Mathf.FloorToInt(state.carry / h + 1e-4f);
                if (steps > maxSteps)
                {
                    steps = maxSteps;
                    state.carry = 0f; // 밀린 시간은 버린다
                }
                else state.carry = Mathf.Max(state.carry - steps * h, 0f);
            }
            for (int s = 0; s < steps; s++) Pass(state, rest, count, root, segmentLength, center, radius, tuning, h, true);
            // 걸음을 밟지 않았어도 뿌리는 돌았을 수 있으니 각도 제한과 공 파고듦 막기는 한 번 한다.
            if (steps == 0) Pass(state, rest, count, root, segmentLength, center, radius, tuning, h, false);
            return steps;
        }

        /// <summary>마디 자리를 조립한다: positions[0]은 뿌리, 그다음은 앞 자리에 방향 x 마디 길이를 더한 자리다. positions의 길이는 마디 수 + 1이다.</summary>
        public static void Assemble(TailChainState state, Vector3 root, float segmentLength, Vector3[] positions)
        {
            if (state == null || positions == null || positions.Length == 0) return;
            positions[0] = root;
            for (int i = 1; i < positions.Length; i++)
            {
                Vector3 direction = state.directions[Mathf.Min(i - 1, state.Count - 1)];
                positions[i] = positions[i - 1] + direction * segmentLength;
            }
        }

        /// <summary>쉬는 꼴에서 가장 멀리 벗어난 마디의 각도(도).</summary>
        public static float MaxAngleFromRest(TailChainState state, Vector3 normal, Vector3[] rest)
        {
            if (state == null || rest == null) return 0f;
            int count = Mathf.Min(state.Count, rest.Length);
            float max = 0f;
            Vector3 pose = Unit(normal, Vector3.back);
            for (int i = 0; i < count; i++)
            {
                if (i > 0) pose = Target(rest[i - 1], rest[i], pose);
                max = Mathf.Max(max, Vector3.Angle(pose, state.directions[i]));
            }
            return max;
        }

        /// <summary>마디 i(1부터)의 이웃 각도 제한(도). 뿌리 쪽 값에서 끝 값으로 고르게 넓어진다.</summary>
        public static float LimitDegrees(TailChainTuning tuning, int i, int count)
        {
            return Mathf.Lerp(tuning.rootLimitDegrees, tuning.tipLimitDegrees, Along(i, count));
        }

        // 마디 i(1부터)가 뿌리 쪽(0)에서 끝(1) 사이 어디인지.
        static float Along(int i, int count) => count > 2 ? Mathf.Clamp01((i - 1) / (float)(count - 2)) : 0f;

        // 한 걸음. dynamics가 꺼져 있으면 스프링은 건너뛰고 각도 제한과 공 파고듦 막기만 한다.
        static void Pass(TailChainState state, Vector3[] rest, int count, Vector3 root, float length, Vector3 center, float radius, TailChainTuning tuning, float h, bool dynamics)
        {
            Vector3[] d = state.directions;
            Vector3[] w = state.angularVelocities;
            Vector3 position = root + d[0] * length; // 지금 마디가 시작하는 자리
            bool allQuiet = true;
            for (int i = 1; i < count; i++)
            {
                float t = Along(i, count);
                Vector3 target = Target(rest[i - 1], rest[i], d[i - 1]);
                Vector3 direction = d[i];
                Vector3 velocity = w[i];
                if (!IsFinite(direction) || !IsFinite(velocity) || direction.sqrMagnitude < 1e-8f)
                {
                    direction = target;
                    velocity = Vector3.zero;
                }
                if (dynamics)
                {
                    float omega = 2f * Mathf.PI * Mathf.Max(Mathf.Lerp(tuning.rootHz, tuning.tipHz, t), 0.01f);
                    float zeta = Mathf.Max(Mathf.Lerp(tuning.rootDamping, tuning.tipDamping, t), 0f);
                    Vector3 error = TangentToward(direction, target);
                    // 반암시적 오일러: 각속도를 먼저 고치고(스프링, 그다음 지수 감쇠) 그 각속도로 방향을 돌린다.
                    velocity += error * (omega * omega * h);
                    velocity *= Mathf.Exp(-2f * zeta * omega * h);
                    velocity -= direction * Vector3.Dot(velocity, direction);
                    if (error.magnitude < SleepAngle && velocity.magnitude < SleepSpeed)
                    {
                        // 잔떨림을 재운다.
                        direction = target;
                        velocity = Vector3.zero;
                    }
                    else
                    {
                        allQuiet = false;
                        direction = Turn(direction, velocity, h);
                    }
                }

                Vector3 before = direction;
                direction = ClampCone(direction, d[i - 1], LimitDegrees(tuning, i, count));
                // 공을 파고들지 않게: 마디 끝이 공 안이면 방향에서 공 쪽 몫을 빼, 마디가 시작 자리보다 공 중심에 가까워지지 않게 한다. 각도 제한과 다투면 이쪽이 이긴다.
                if (radius > 0f && length > 1e-6f)
                {
                    Vector3 from = position - center;
                    if ((from + direction * length).sqrMagnitude < radius * radius)
                    {
                        Vector3 outward = Unit(from, d[0]);
                        float inward = Vector3.Dot(direction, outward);
                        if (inward < 0f)
                        {
                            Vector3 tangent = direction - outward * inward;
                            direction = tangent.sqrMagnitude > 1e-8f ? tangent.normalized : outward;
                        }
                    }
                }
                Vector3 pushed = direction - before;
                if (pushed.sqrMagnitude > 1e-12f)
                {
                    // 되돌려진 쪽으로 나가던 각속도를 죽인다.
                    Vector3 push = pushed.normalized;
                    float outgoing = Vector3.Dot(velocity, push);
                    if (outgoing < 0f) velocity -= push * outgoing;
                    if (!dynamics) allQuiet = false;
                }
                velocity -= direction * Vector3.Dot(velocity, direction);
                d[i] = direction;
                w[i] = velocity;
                position += direction * length;
            }
            if (dynamics) state.asleep = allQuiet;
            else if (!allQuiet) state.asleep = false;
        }

        // 마디의 쉬는 방향: 부모의 쉬는 방향을 부모의 지금 방향으로 돌리는 가장 짧은 회전을 이 마디의 쉬는 방향에 건다(부모를 따라 도는 쉬는 꼴).
        static Vector3 Target(Vector3 parentRest, Vector3 ownRest, Vector3 parentNow)
        {
            Vector3 from = Unit(parentRest, parentNow);
            Vector3 own = Unit(ownRest, from);
            Vector3 target = Quaternion.FromToRotation(from, parentNow) * own;
            return Unit(target, parentNow);
        }

        // direction에서 target 쪽으로 가는 접선 벡터. 길이는 두 방향 사이 각(라디안)이다.
        static Vector3 TangentToward(Vector3 direction, Vector3 target)
        {
            float c = Vector3.Dot(direction, target);
            Vector3 tangent = target - direction * c;
            float m = tangent.magnitude;
            if (m < 1e-7f) return Vector3.zero;
            return tangent * (Mathf.Atan2(m, c) / m);
        }

        // 방향을 각속도로 h초 돌린다.
        static Vector3 Turn(Vector3 direction, Vector3 velocity, float h)
        {
            float speed = velocity.magnitude;
            if (speed < 1e-9f) return direction;
            float angle = Mathf.Min(speed * h, MaxTurnPerStep);
            Vector3 turned = direction * Mathf.Cos(angle) + velocity * (Mathf.Sin(angle) / speed);
            return Unit(turned, direction);
        }

        // direction이 axis에서 limitDegrees보다 더 벌어졌으면 그 각까지로 되돌린다.
        static Vector3 ClampCone(Vector3 direction, Vector3 axis, float limitDegrees)
        {
            limitDegrees = Mathf.Clamp(limitDegrees, 0f, 180f);
            if (Vector3.Angle(axis, direction) <= limitDegrees) return direction;
            return Unit(Vector3.RotateTowards(axis, direction, limitDegrees * Mathf.Deg2Rad, 0f), axis);
        }

        static Vector3 Unit(Vector3 v, Vector3 fallback)
        {
            if (!IsFinite(v) || v.sqrMagnitude < 1e-12f) return fallback;
            return v.normalized;
        }

        static bool IsFinite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }
}
