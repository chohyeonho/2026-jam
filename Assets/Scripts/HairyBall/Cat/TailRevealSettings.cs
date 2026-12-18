using TMPro;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>
    /// 꼬리가 다 자란 순간의 연출 값: 꼬리 둘레가 한 번 반짝이는 길이와 세기, '꼬리를 잡아당겨 보세요!' 글의 크기와 자리 비킴.
    /// Resources/HairyBall/TailRevealSettings 에셋이 있으면 그것을 읽고, 없으면 여기 적힌 기본값을 쓴다. 크기와 자리는 1920x1080 화면 기준 픽셀이다.
    /// </summary>
    [CreateAssetMenu(fileName = "TailRevealSettings", menuName = "BeforeJam/Tail Reveal Settings")]
    public sealed class TailRevealSettings : ScriptableObject
    {
        /// <summary>Resources 아래 에셋 자리.</summary>
        public const string ResourcePath = "HairyBall/TailRevealSettings";

        [Header("반짝임")]
        [Tooltip("꼬리 둘레가 반짝이는 길이(초). 한 번만 반짝인다")]
        [SerializeField, Range(0.1f, 1f)] float flashSeconds = 0.4f;
        [Tooltip("반짝임이 가장 밝을 때의 불투명도(0~1)")]
        [SerializeField, Range(0f, 1f)] float flashIntensity = 0.9f;
        [Tooltip("꼬리 둘레에 뜨는 픽셀 별의 수")]
        [SerializeField, Range(1, 12)] int starCount = 6;
        [Tooltip("별 하나가 가장 클 때의 크기(1920x1080 기준 픽셀)")]
        [SerializeField, Min(1f)] float starSize = 28f;
        [Tooltip("별이 꼬리에서 떨어지는 거리: 화면의 꼬리 길이 절반에 더하는 값(1920x1080 기준 픽셀)")]
        [SerializeField, Min(0f)] float ringPadding = 24f;
        [Tooltip("반짝이는 동안 별 고리가 도는 각도(도)")]
        [SerializeField] float spinDegrees = 30f;

        [Header("글")]
        [SerializeField] string labelText = "꼬리를 잡아당겨 보세요!";
        [Tooltip("비우면 미니게임 화면의 조작 안내 줄(ControlsLabel)과 같은 잼 글꼴을 쓴다")]
        [SerializeField] TMP_FontAsset font;
        [Tooltip("글 크기(1920x1080 기준 픽셀)")]
        [SerializeField, Min(1f)] float labelFontSize = 36f;
        [SerializeField] Color labelColor = Color.white;
        [Tooltip("글 테두리 굵기(0이면 없음)")]
        [SerializeField, Range(0f, 1f)] float labelOutlineWidth = 0.25f;
        [SerializeField] Color labelOutlineColor = new Color(0.1f, 0.06f, 0.12f, 1f);
        [Tooltip("글 자리 비킴: 꼬리의 뿌리와 끝 가운데의 가로, 둘 가운데 높은 쪽의 세로에서 이만큼 옮긴 자리에 글 밑변 가운데를 둔다(1920x1080 기준 픽셀)")]
        [SerializeField] Vector2 labelOffset = new Vector2(0f, 40f);
        [Tooltip("글이 화면 위쪽 끝에서 이만큼 아래에 머문다(위쪽 가운데 시간 막대와 겹치지 않게, 1920x1080 기준 픽셀)")]
        [SerializeField, Min(0f)] float labelTopMargin = 140f;
        [Tooltip("글이 화면 옆과 아래 끝에서 이만큼 안에 머문다(1920x1080 기준 픽셀)")]
        [SerializeField, Min(0f)] float labelEdgeMargin = 24f;
        [Tooltip("연출 캔버스의 그리는 차례")]
        [SerializeField] int sortingOrder = 40;

        public float FlashSeconds => flashSeconds;
        public float FlashIntensity => flashIntensity;
        public int StarCount => starCount;
        public float StarSize => starSize;
        public float RingPadding => ringPadding;
        public float SpinDegrees => spinDegrees;
        public string LabelText => labelText;
        public TMP_FontAsset Font => font;
        public float LabelFontSize => labelFontSize;
        public Color LabelColor => labelColor;
        public float LabelOutlineWidth => labelOutlineWidth;
        public Color LabelOutlineColor => labelOutlineColor;
        public Vector2 LabelOffset => labelOffset;
        public float LabelTopMargin => labelTopMargin;
        public float LabelEdgeMargin => labelEdgeMargin;
        public int SortingOrder => sortingOrder;

        static TailRevealSettings current;

        /// <summary>Resources의 에셋, 없으면 기본값을 든 새 인스턴스.</summary>
        public static TailRevealSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<TailRevealSettings>(ResourcePath);
                    if (current == null)
                    {
                        current = CreateInstance<TailRevealSettings>();
                        current.hideFlags = HideFlags.DontSave;
                    }
                }

                return current;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
        }
    }
}
