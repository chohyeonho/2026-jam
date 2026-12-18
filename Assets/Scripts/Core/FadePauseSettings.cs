using TMPro;
using UnityEngine;

namespace BeforeJam.Core
{
    /// <summary>
    /// 씬 전환 페이드(ScreenFade)와 일시 정지 메뉴(PauseMenu)의 값.
    /// Resources/FadePauseSettings 에셋이 있으면 그것을 읽고, 없으면 이 클래스의 기본값을 쓴다.
    /// </summary>
    [CreateAssetMenu(fileName = "FadePauseSettings", menuName = "BeforeJam/Fade Pause Settings")]
    public sealed class FadePauseSettings : ScriptableObject
    {
        /// <summary>Resources 아래 에셋 이름.</summary>
        public const string ResourcePath = "FadePauseSettings";

        [Header("페이드")]
        [Tooltip("어둡게, 밝게 하는 데 걸리는 시간(초, 시간 배율과 상관없다)")]
        [SerializeField, Min(0f)] float fadeDuration = 0.4f;
        [Tooltip("화면을 덮는 색. 알파는 페이드가 정한다")]
        [SerializeField] Color fadeColor = Color.black;
        [Tooltip("페이드 캔버스의 sortingOrder. 다른 모든 캔버스보다 위")]
        [SerializeField] int fadeSortingOrder = 32000;

        [Header("일시 정지 메뉴")]
        [Tooltip("제목과 단추 글꼴(NeoDunggeunmo Raster). 비우면 TMP 기본 글꼴")]
        [SerializeField] TMP_FontAsset titleFont;
        [Tooltip("그 밖의 글 글꼴(Galmuri11 Raster). 비우면 TMP 기본 글꼴")]
        [SerializeField] TMP_FontAsset bodyFont;
        [Tooltip("메뉴 캔버스의 sortingOrder. 페이드보다 아래")]
        [SerializeField] int pauseSortingOrder = 31000;
        [Tooltip("메뉴 뒤 화면을 가리는 색")]
        [SerializeField] Color dimColor = new Color(0f, 0f, 0f, 0.6f);
        [Tooltip("단추 바탕색")]
        [SerializeField] Color buttonColor = new Color(0.15f, 0.15f, 0.2f, 0.95f);

        public float FadeDuration => fadeDuration;
        public Color FadeColor => fadeColor;
        public int FadeSortingOrder => fadeSortingOrder;
        public TMP_FontAsset TitleFont => titleFont;
        public TMP_FontAsset BodyFont => bodyFont;
        public int PauseSortingOrder => pauseSortingOrder;
        public Color DimColor => dimColor;
        public Color ButtonColor => buttonColor;

        static FadePauseSettings current;

        /// <summary>Resources의 에셋, 없으면 기본값을 든 새 인스턴스.</summary>
        public static FadePauseSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<FadePauseSettings>(ResourcePath);
                    if (current == null)
                    {
                        current = CreateInstance<FadePauseSettings>();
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
