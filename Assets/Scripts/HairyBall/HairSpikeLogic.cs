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

        /// <summary>털이 뾰족하게 솟는 지점 둘레 몫 swirl(가운데 1, 반경 끝 0)인 털의 띠를 어두운 쪽으로 미는 값. 셰이더가 _BandShift에 더한다.</summary>
        public static float Darken(float spikeDarken, float swirl) => Mathf.Max(0f, spikeDarken) * Mathf.Clamp01(swirl);
    }
}
