using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 대본의 &lt;&lt;shake&gt;&gt;(부들부들 떨림)가 쓰는 자리 셈. 지난 시간으로 가로 어긋남(정수 픽셀)을 낸다.
    /// 좌우로 번갈아 튀고, 끝으로 갈수록 폭이 줄어든다. 시작(0)과 끝(길이 이상)에서는 0이다.
    /// </summary>
    public static class VnShake
    {
        /// <summary>떨림의 길이(초).</summary>
        public const float DefaultDuration = 0.8f;
        /// <summary>좌우 진폭. 캔버스 기준(1920x1080)의 픽셀.</summary>
        public const int DefaultAmplitude = 6;
        /// <summary>1초에 좌우를 바꾸는 횟수.</summary>
        public const float StepsPerSecond = 30f;

        /// <summary>
        /// 떨림이 시작한 뒤 elapsed초가 지났을 때의 가로 어긋남. 늘 정수이고 절댓값이 amplitude를 넘지 않는다.
        /// elapsed가 0 이하이거나 duration 이상이면 0이다.
        /// </summary>
        public static int OffsetX(float elapsed, float duration, int amplitude)
        {
            if (duration <= 0f || amplitude <= 0 || elapsed <= 0f || elapsed >= duration) return 0;
            int size = Mathf.Clamp(Mathf.CeilToInt(amplitude * (1f - elapsed / duration)), 1, amplitude);
            int step = Mathf.FloorToInt(elapsed * StepsPerSecond);
            return step % 2 == 0 ? size : -size;
        }
    }
}
