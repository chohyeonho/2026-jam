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

        /// <summary>배경 그림 한 장 전체(WholeRippleBackgrounds)가 일렁일 때 물결이 그림을 미는 길이. 하늘 겹(Amplitude 0.004)의 1.5배. 두 배(0.008)는 어지러워 처음과 두 배의 가운데로 내렸다(현호님 10:23). 하늘 겹은 그대로다.</summary>
        public static readonly float WholeAmplitude = 0.006f;

        /// <summary>배경 그림 한 장 전체가 일렁일 때의 빠르기(라디안/초). 하늘 겹(Speed 1.3)의 1.1배로, 1.2배(1.56)와 처음의 가운데로 내려 어지럽지 않게 한다(현호님 10:23).</summary>
        public static readonly float WholeSpeed = 1.43f;

        /// <summary>배경 그림 한 장 전체가 일렁일 때 가운데를 키워 그리는 배율(1.06 = 6%). 물결 폭을 1.5배(0.006)로 내린 만큼 처음(1.04)과 1.08 의 가운데로 되돌렸다(현호님 10:28). 가장자리가 비지 않게 한다.</summary>
        public static readonly float WholeOverscan = 1.06f;

        /// <summary>가게 앞 밤하늘 겹(sky 그림)만의 물결 세기. 공용 Amplitude(0.004)의 두 배. 1층처럼 그림 한 장 전체를 일렁이는 배경은 WholeAmplitude 를 쓴다.</summary>
        public static readonly float SkyAmplitude = 0.008f;

        /// <summary>가게 앞 밤하늘 겹만의 물결 빠르기(라디안/초). 공용 Speed(1.3)의 1.2배.</summary>
        public static readonly float SkySpeed = 1.56f;

        /// <summary>가게 앞 밤하늘 겹만의 크게 까는 배율(1.08 = 8%). 물결이 세어져도 하늘 가장자리가 비치지 않게 공용 Overscan(1.04)보다 넉넉히.</summary>
        public static readonly float SkyOverscan = 1.08f;

        /// <summary>
        /// 배경 그림 한 장 전체를 하늘 겹과 같은 셰이더로, 더 세게(WholeAmplitude, WholeSpeed) 일렁이게 할 배경 이름(대본의 &lt;&lt;background 이름&gt;&gt;, &lt;&lt;move 이름&gt;&gt;).
        /// 그림은 WholeOverscan 만큼 가운데를 키워 그려 가장자리가 일렁여도 비지 않는다. 여기 없는 배경은 그대로다.
        /// floor1: 1층, 선반이 소용돌이처럼 뒤틀린 가게 안(Bg_Floor1.png).
        /// </summary>
        public static readonly string[] WholeRippleBackgrounds = { "floor1" };

        /// <summary>그 이름의 배경이 그림 한 장 전체로 일렁이면 참.</summary>
        public static bool RipplesWhole(string backgroundName)
        {
            if (string.IsNullOrEmpty(backgroundName)) return false;
            return System.Array.IndexOf(WholeRippleBackgrounds, backgroundName) >= 0;
        }
    }
}
