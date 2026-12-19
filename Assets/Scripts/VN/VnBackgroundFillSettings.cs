namespace BeforeJam.VN
{
    /// <summary>
    /// 세로로 좁은 배경의 양옆 채움(VnBackgroundFill)의 값. 모두 이 한 곳에 둔다. 값을 고칠 때는 이 파일의 칸만 바꾼다.
    /// 채움은 같은 배경 그림을 화면을 덮게 크게 키워, 흐리고 어둡게 한 판이다. 그림이 화면보다 좁게 그려질 때만 저절로 깔린다.
    /// </summary>
    public static class VnBackgroundFillSettings
    {
        /// <summary>채움을 깔지. false면 예전처럼 양옆이 어두운 단색 바탕이다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>
        /// 흐림 세기. 그림을 반씩 줄여 이 너비(픽셀) 가까이까지 작게 만든 뒤 다시 키운다. 작을수록 더 흐리다(16~48 상당).
        /// </summary>
        public static readonly int BlurWidth = 24;

        /// <summary>줄인 그림을 두 배씩 다시 키우는 횟수. 키울 때마다 한 번 더 부드럽게 퍼져, 크게 늘였을 때의 모난 결이 줄어든다.</summary>
        public static readonly int UpsampleSteps = 2;

        /// <summary>어둡기. 흐린 판의 색에 곱하는 밝기(0~1). 작을수록 어둡다. 1이면 그림의 밝기 그대로다.</summary>
        public static readonly float Brightness = 0.4f;

        /// <summary>흐린 판이 화면을 꼭 덮는 크기에서 더 키우는 배율(1 이상). 크면 그림의 더 가운데 부분이 양옆에 퍼진다.</summary>
        public static readonly float Zoom = 1.15f;
    }
}
