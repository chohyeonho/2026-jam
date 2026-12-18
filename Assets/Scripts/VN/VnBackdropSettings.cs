using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 초상 뒤 그림자와 대사 중 배경 낮추기(VnPortraitBackdrop)의 값. 모두 이 한 곳에 둔다.
    /// 값을 고칠 때는 이 파일의 칸만 바꾼다.
    /// </summary>
    public static class VnBackdropSettings
    {
        /// <summary>그림자 색(1c1433, 짙은 보라). 그림자는 초상 그림에 이 색을 곱해 그리므로 이 색보다 밝아지지 않는다.</summary>
        public static readonly Color ShadowColor = new Color(0x1c / 255f, 0x14 / 255f, 0x33 / 255f, 1f);

        /// <summary>그림자 한가운데(모든 겹이 겹친 곳)의 불투명.</summary>
        public static readonly float ShadowOpacity = 0.6f;

        /// <summary>그림자를 오른쪽 아래로 미는 길이. 초상 높이에 대한 비율(0.015 = 1.5%).</summary>
        public static readonly float ShadowOffset = 0.015f;

        /// <summary>흐림을 흉내 내는 겹 수. 1이면 같은 크기 한 장(가장자리가 또렷하다).</summary>
        public static readonly int ShadowLayers = 2;

        /// <summary>가장 바깥 겹이 초상보다 커지는 비율(0.03 = 3%). 겹마다 고르게 나눠 키운다.</summary>
        public static readonly float ShadowSpread = 0.03f;

        /// <summary>대사 창이 떠 있는 동안 배경의 밝기(0.85 = 85%).</summary>
        public static readonly float BackgroundBrightness = 0.85f;

        /// <summary>대사 창이 떠 있는 동안 배경을 회색 쪽으로 섞는 비율(0.15 = 채도를 약 15% 낮춤).</summary>
        public static readonly float BackgroundDesaturate = 0.15f;

        /// <summary>채도를 낮출 때 섞는 회색의 밝기(배경 그림의 평균 밝기쯤). 밝기를 곱한 값으로 섞어 평균 밝기는 그대로 둔다.</summary>
        public static readonly float BackgroundGreyLevel = 0.4f;

        /// <summary>배경이 낮아지고 돌아오는 데 걸리는 시간(초).</summary>
        public static readonly float DimFadeSeconds = 0.25f;

        /// <summary>줄과 줄 사이에 대사 창이 잠깐 꺼져도 배경을 그대로 낮춰 두는 시간(초).</summary>
        public static readonly float DimHoldSeconds = 0.3f;
    }
}
