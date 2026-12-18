using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 초상 뒤 그림자, 말하는 쪽 그러데이션, 대사 중 배경 낮추기(VnPortraitBackdrop)의 값. 모두 이 한 곳에 둔다.
    /// 값을 고칠 때는 이 파일의 칸만 바꾼다. 길이는 화면 높이 1080 기준의 픽셀이다.
    /// 쌓는 차례: 배경 → 딤 → 그러데이션 → 그림자 → 초상 → 대사창.
    /// </summary>
    public static class VnBackdropSettings
    {
        /// <summary>초상 뒤 그림자를 그릴지. 그러데이션과 겹쳐 머리 뒤가 너무 어두우면 false로 끄고 그러데이션만 둔다.</summary>
        public static readonly bool ShadowEnabled = true;

        /// <summary>그림자 색(21182D, 짙은 보라). 그림자는 초상 그림에 이 색을 곱해 그리므로 이 색보다 밝아지지 않는다.</summary>
        public static readonly Color ShadowColor = new Color(0x21 / 255f, 0x18 / 255f, 0x2d / 255f, 1f);

        /// <summary>그림자 한가운데(모든 겹이 겹친 곳)의 불투명.</summary>
        public static readonly float ShadowOpacity = 0.2f;

        /// <summary>그림자를 오른쪽 아래로 미는 거리(1080 기준 픽셀, 0~4).</summary>
        public static readonly float ShadowDistancePixels = 2f;

        /// <summary>
        /// 흐림의 반지름(1080 기준 픽셀, 12~24 상당). 같은 그림을 이 반지름 안의 여러 자리에 옅게 겹쳐 찍어 흐림을 흉내 낸다.
        /// </summary>
        public static readonly float ShadowBlurPixels = 18f;

        /// <summary>흐림을 흉내 내는 둥근 고리 수. 고리마다 ShadowRingSamples 장을 고르게 돌려 찍고, 가운데에 한 장을 더 찍는다.</summary>
        public static readonly int ShadowRings = 2;

        /// <summary>고리 하나에 찍는 장 수.</summary>
        public static readonly int ShadowRingSamples = 8;

        /// <summary>말하는 초상 쪽 그러데이션의 색(20182E).</summary>
        public static readonly Color GradientColor = new Color(0x20 / 255f, 0x18 / 255f, 0x2e / 255f, 1f);

        /// <summary>그러데이션의 가장 짙은 곳 알파.</summary>
        public static readonly float GradientMaxAlpha = 0.22f;

        /// <summary>그러데이션이 옅어지기 시작하는 곳. 초상 쪽 화면 끝(0)에서 화면 가운데(1)까지의 비율.</summary>
        public static readonly float GradientFadeStart = 0.35f;

        /// <summary>그러데이션이 0이 되는 곳. 화면 가운데(1)에 닿기 전이다.</summary>
        public static readonly float GradientFadeEnd = 0.85f;

        /// <summary>그러데이션이 아래에서 위로 다 짙어지는 높이(그림 높이에 대한 비율). 그 아래는 대사창 쪽이라 옅게 시작한다.</summary>
        public static readonly float GradientBottomFade = 0.25f;

        /// <summary>그러데이션이 위 끝에서 옅어지는 폭(그림 높이에 대한 비율).</summary>
        public static readonly float GradientTopFade = 0.1f;

        /// <summary>대사 창이 떠 있는 동안 배경 위에 덮는 검은 막의 알파(0.12 = 12%).</summary>
        public static readonly float BackgroundDimAlpha = 0.12f;

        /// <summary>대사 창이 떠 있는 동안 배경을 회색 쪽으로 섞는 비율(0.15 = 채도를 약 15% 낮춰 85%를 남김).</summary>
        public static readonly float BackgroundDesaturate = 0.15f;

        /// <summary>채도를 낮출 때 섞는 회색의 밝기(배경 그림의 평균 밝기쯤). 검은 막을 지난 밝기로 섞어 평균 밝기는 그대로 둔다.</summary>
        public static readonly float BackgroundGreyLevel = 0.4f;

        /// <summary>배경이 낮아지고 돌아오는 데 걸리는 시간(초).</summary>
        public static readonly float DimFadeSeconds = 0.25f;

        /// <summary>줄과 줄 사이에 대사 창이 잠깐 꺼져도 배경을 그대로 낮춰 두는 시간(초).</summary>
        public static readonly float DimHoldSeconds = 0.3f;
    }
}
