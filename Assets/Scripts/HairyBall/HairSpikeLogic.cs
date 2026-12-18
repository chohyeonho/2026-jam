// 솟는 털(털이 뾰족하게 솟는 지점의 가닥)의 길이와, 그 지점 둘레 털을 어두운 띠 쪽으로 미는 값의 셈. HairRenderer가 읽는다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class HairSpikeLogic
    {
        /// <summary>솟는 털 한 가닥 기본 길이의 위 한도(구 반지름 1 기준). 지점 동그라미(반지름 0.2) 안에 든다.</summary>
        public const float MaxLength = 0.13f;
        /// <summary>솟는 털이 일반 털보다 적어도 이 배율만큼은 길다. 가닥 기본 길이가 위 한도보다 길어도 솟는 털이 둘레 털에 묻히지 않는다.</summary>
        public const float MinRatio = 1.25f;

        /// <summary>솟는 털 한 가닥의 기본 길이. 가닥 기본 길이 x 배율이고 MaxLength를 넘지 않되, 가닥 기본 길이의 MinRatio배보다 짧아지지 않는다.</summary>
        public static float SpikeLength(float hairLength, float spikeLengthScale)
        {
            hairLength = Mathf.Max(0f, hairLength);
            float length = Mathf.Min(MaxLength, hairLength * Mathf.Max(1f, spikeLengthScale));
            return Mathf.Max(length, hairLength * MinRatio);
        }

        public static float SpikeLength(HairyBallSettings settings) => SpikeLength(settings.hairLength, settings.spikeLengthScale);

        /// <summary>다발 하나의 올 수의 위 끝. 긴 올 하나와 양옆의 짧은 올 둘에서 넷이다.</summary>
        public const int TuftMaxStrands = 5;
        /// <summary>다발이 기우는 쪽을 정할 때 화면 위쪽을 섞는 몫. 공 한가운데(정면)에서는 바깥쪽이 없어 위쪽으로만 기운다.
        /// 너무 느슨 0(정면에서 기울 쪽이 없어 점으로 줄어든다), 너무 빡빡 1(공 아래쪽 다발까지 위로 누워 공 안으로 파고든다), 중간 0.35.</summary>
        public const float TuftUpBias = 0.35f;
        /// <summary>올이 바깥쪽 축에서 기우는 쪽으로 눕는 몫(축 1에 대한 비). 너무 느슨 0.3(정면에서 짧은 점), 너무 빡빡 1.6(표면에 누워 솟아 보이지 않는다), 중간 0.8(약 39도).</summary>
        public const float TuftTilt = 0.8f;
        /// <summary>옆 올이 가운데 올에서 옆으로 벌어지는 몫(한 칸마다). 너무 느슨 0.15(올이 겹쳐 막대 하나), 너무 빡빡 0.9(사방으로 벌어져 별로 읽힌다), 중간 0.38.</summary>
        public const float TuftSpread = 0.38f;

        /// <summary>k번째 올이 가운데에서 몇 칸 옆인지. 0번이 가운데(0), 1과 2번이 한 칸, 3과 4번이 두 칸이다.</summary>
        public static int TuftRank(int k) => (Mathf.Max(0, k) + 1) / 2;

        /// <summary>k번째 올 길이 / 가운데 올 길이. 가운데가 가장 길고 옆으로 갈수록 짧다. h(0~1)는 올마다 고정된 값으로, 옆 올 길이를 0.9~1.1배로 흔든다.</summary>
        public static float TuftLengthShare(int k, float h)
        {
            int rank = TuftRank(k);
            if (rank == 0) return 1f;
            float share = rank == 1 ? 0.72f : 0.55f;
            return share * (0.9f + 0.2f * Mathf.Clamp01(h));
        }

        /// <summary>다발이 함께 기우는 쪽(단위 벡터, 보는 쪽에 수직): 화면에서 공 중심 반대쪽(바깥쪽)에 화면 위쪽을 조금 섞은 방향이다.
        /// axis 지점의 바깥쪽 축, toCamera 지점에서 카메라로 가는 방향, cameraUp 카메라의 위쪽(모두 같은 좌표계, 길이는 상관없다).
        /// 카메라가 없으면 toCamera에 axis를 준다.</summary>
        public static Vector3 TuftLean(Vector3 axis, Vector3 toCamera, Vector3 cameraUp)
        {
            Vector3 a = axis.sqrMagnitude > 1e-12f ? axis.normalized : Vector3.up;
            Vector3 view = toCamera.sqrMagnitude > 1e-12f ? toCamera.normalized : a;
            Vector3 up = Vector3.ProjectOnPlane(cameraUp, view);
            if (up.sqrMagnitude < 1e-8f) up = Vector3.Cross(view, Mathf.Abs(view.x) < 0.9f ? Vector3.right : Vector3.up);
            up.Normalize();
            Vector3 lean = Vector3.ProjectOnPlane(a, view) + up * TuftUpBias;
            // 공 아래쪽 한 자리에서는 바깥쪽과 위쪽이 지워진다. 그때는 옆으로 기운다.
            if (lean.sqrMagnitude < 1e-4f) lean = Vector3.Cross(view, up);
            return lean.normalized;
        }

        /// <summary>k번째 올이 뿌리에서 끝으로 가는 방향(단위 벡터). 모든 올이 lean 쪽 반평면 안에 있고(lean과의 내적이 양수), 옆 올은 가운데 올의 양옆으로 조금씩 벌어진다.
        /// 축이 카메라를 정면으로 볼 때도 lean 쪽 접선 성분이 남아 점으로 줄어들지 않는다. h(0~1)는 올마다 고정된 값으로 기울기와 벌어짐을 조금 흔든다.</summary>
        public static Vector3 TuftDirection(int k, Vector3 axis, Vector3 lean, Vector3 toCamera, float h)
        {
            Vector3 a = axis.sqrMagnitude > 1e-12f ? axis.normalized : Vector3.up;
            Vector3 view = toCamera.sqrMagnitude > 1e-12f ? toCamera.normalized : a;
            Vector3 sideways = Vector3.Cross(view, lean);
            int rank = TuftRank(k);
            float sign = (k & 1) == 1 ? 1f : -1f;
            h = Mathf.Clamp01(h);
            float tilt = TuftTilt * (1f - 0.12f * rank) * (0.9f + 0.2f * h);
            float spread = sign * rank * TuftSpread * (0.85f + 0.3f * h);
            return (a + lean * tilt + sideways * spread).normalized;
        }

        /// <summary>털이 뾰족하게 솟는 지점 둘레 몫 swirl(가운데 1, 반경 끝 0)인 털의 띠를 어두운 쪽으로 미는 값. 셰이더가 _BandShift에 더한다.</summary>
        public static float Darken(float spikeDarken, float swirl) => Mathf.Max(0f, spikeDarken) * Mathf.Clamp01(swirl);
    }
}
