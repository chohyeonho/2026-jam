using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 가운데 인물 그림이 나오고 사라지는 움직임. 아무도 없다가 나오거나 다른 인물로 바뀌면 fadeIn초 동안
    /// 투명에서 불투명으로, riseFrom픽셀 아래에서 제자리로 올라온다. 사라질 때는 fadeOut초 동안 흐려진다.
    /// 같은 인물의 표정만 바뀌면 움직이지 않는다. 시간 배율을 따른다.
    /// </summary>
    [CreateAssetMenu(fileName = "VnPortraitSettings", menuName = "BeforeJam/VN Portrait Settings")]
    public sealed class VnPortraitSettings : ScriptableObject
    {
        [Tooltip("나올 때 걸리는 시간(초). 0이면 바로 나온다")]
        [Min(0f)]
        [SerializeField] float fadeIn = 0.25f;
        [Tooltip("사라질 때 걸리는 시간(초). 0이면 바로 사라진다")]
        [Min(0f)]
        [SerializeField] float fadeOut = 0.2f;
        [Tooltip("나올 때 제자리보다 얼마나 아래에서 시작하나(픽셀, 1920x1080 기준)")]
        [SerializeField] float riseFrom = 16f;

        public float FadeIn => fadeIn;
        public float FadeOut => fadeOut;
        public float RiseFrom => riseFrom;
    }
}
