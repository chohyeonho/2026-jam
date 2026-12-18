// 별똥별이 공에 닿는 순간 고양이 얼굴이 잠깐 놀란 표정('엣큥')이 되었다가 돌아오는 상태의 셈. 씬도 시간도 만지지 않는 순수 함수다.
// 상태는 '놀란 표정이 남은 시간(초)' 하나다. 0이면 평소 얼굴이다. 닿은 자리가 얼굴이든 아니든, 얼굴이 카메라 반대쪽이든 닿기만 하면 바뀐다.
// 닿았는지는 닿은 별똥별 수(MeteorTangle.Fallen)가 늘었는지로 안다. 그리기는 BallFaceLayer가 한다. 값은 HairyBallSettings의 meteorFaceStyle, meteorFaceSeconds다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class MeteorFaceLogic
    {
        /// <summary>평소 얼굴.</summary>
        public const int Normal = 0;
        /// <summary>꼴 1: 눈을 꼭 감은 모양( &gt; &lt; ).</summary>
        public const int Squeeze = 1;
        /// <summary>꼴 2: 놀라 동그래진 눈(작은 흰 반짝임)과 작은 입.</summary>
        public const int Round = 2;

        /// <summary>한 프레임 뒤의 남은 시간(초). 닿은 별똥별 수가 늘었으면(fallenNow &gt; fallenBefore) seconds로 처음부터 다시 세고,
        /// 아니면 deltaTime만큼 줄인다. 0 아래로 내려가지 않는다.</summary>
        public static float Step(float remaining, float deltaTime, int fallenBefore, int fallenNow, float seconds)
        {
            if (fallenNow > fallenBefore) return Mathf.Max(0f, seconds);
            return Mathf.Max(0f, remaining - Mathf.Max(0f, deltaTime));
        }

        /// <summary>지금 놀란 표정인지.</summary>
        public static bool IsStartled(float remaining)
        {
            return remaining > 0f;
        }

        /// <summary>지금 그릴 얼굴: 남은 시간이 없으면 Normal, 있으면 설정의 꼴(2면 Round, 그 밖의 값은 Squeeze).</summary>
        public static int Look(float remaining, int style)
        {
            if (!IsStartled(remaining)) return Normal;
            return style == Round ? Round : Squeeze;
        }
    }
}
