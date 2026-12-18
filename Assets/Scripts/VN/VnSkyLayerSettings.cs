namespace BeforeJam.VN
{
    /// <summary>
    /// 배경 뒤 하늘 겹(VnSkyLayer)이 일렁이는 세기와 빠르기. 모두 이 한 곳에 둔다.
    /// 값을 고칠 때는 이 파일의 칸만 바꾼다. 차원문 전환(VnPortalWarp)의 물결과 같은 결이되 훨씬 느리고 약하다
    /// (전환은 물결 세기 0.03, 촘촘함 28, 빠르기 9).
    /// </summary>
    public static class VnSkyLayerSettings
    {
        /// <summary>가운데에서 퍼지는 물결이 그림을 미는 길이. 하늘 그림 높이에 대한 비율(0.004 = 0.4%, 1080 화면에서 4픽셀쯤).</summary>
        public static readonly float Amplitude = 0.004f;

        /// <summary>물결의 촘촘함. 클수록 물결 사이가 좁다(12면 화면 높이에 물결이 두 줄쯤).</summary>
        public static readonly float RippleFrequency = 12f;

        /// <summary>물결이 흐르는 빠르기(라디안/초). 1.3이면 한 자리에 물결 마루가 4.8초쯤에 한 번 지나간다.</summary>
        public static readonly float Speed = 1.3f;

        /// <summary>엇물결(가로세로로 천천히 흔들리는 잔물결)의 세기. Amplitude에 곱한다.</summary>
        public static readonly float CrossRipple = 0.5f;

        /// <summary>하늘 겹을 앞 그림보다 크게 까는 배율(1.04 = 4%). 가장자리가 일렁여도 앞 그림 뒤로 빈틈이 보이지 않게 한다.</summary>
        public static readonly float Overscan = 1.04f;
    }
}
