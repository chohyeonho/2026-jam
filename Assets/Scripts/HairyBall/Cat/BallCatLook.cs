// 공 모양 고양이의 생김새 값 묶음. 털난 공(반지름 1)에 붙는 귀 둘과 꼬리의 크기와 자리를 정한다.
// 길이 값은 모두 공 반지름을 1로 본 값이다. 본보기 셋(Default, Chubby, Slim)은 부를 때마다 새 묶음을 돌려주니 고쳐 써도 서로 섞이지 않는다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    [System.Serializable]
    public class BallCatLook
    {
        /// <summary>본보기 이름.</summary>
        public string name = "Default";
        /// <summary>몸 크기 배율. 공(Ball)의 크기에 곱한다.</summary>
        public float bodyScale = 1f;
        /// <summary>귀 높이(밑면에서 끝까지).</summary>
        public float earHeight = 0.42f;
        /// <summary>귀 밑면 반지름.</summary>
        public float earRadius = 0.26f;
        /// <summary>두 귀가 꼭대기(+y)에서 좌우로 벌어진 각(도).</summary>
        public float earSpreadDegrees = 32f;
        /// <summary>귀가 앞(-z, 얼굴 쪽)으로 기운 각(도).</summary>
        public float earTiltDegrees = 8f;
        /// <summary>꼬리 길이(등뼈를 따라 잰 길이).</summary>
        public float tailLength = 0.9f;
        /// <summary>꼬리 뿌리의 반지름.</summary>
        public float tailRadius = 0.16f;
        /// <summary>꼬리 끝이 위로 말리는 정도. 0이면 곧고 1이면 끝이 거의 직각으로 선다.</summary>
        public float tailCurl = 0.5f;
        /// <summary>무늬 색 자리. 흰색이면 몸 재질 그대로다. 아직 쓰지 않는다.</summary>
        public Color tint = Color.white;
        /// <summary>귀를 만들지. 끄면 귀 메시를 만들지 않고 꼬리만 둔다(1층 털난 공).</summary>
        public bool ears = true;

        /// <summary>1층 털난 공: 귀가 없고 꼬리만 있다. 꼬리는 처음에 없다가 털을 모을 곳으로 모으면 나온다.</summary>
        public static BallCatLook Ball => new BallCatLook { name = "Ball", ears = false };

        /// <summary>털난 공이 든 씬의 본보기. 이름이 'BallCat'으로 시작하면 ForScene대로, 그 밖(HairyBallSandbox 등)은 Ball이다.</summary>
        public static BallCatLook ForBallScene(string sceneName) => ForScene(sceneName) ?? Ball;

        /// <summary>기본 고양이.</summary>
        public static BallCatLook Default => new BallCatLook();

        /// <summary>통통한 고양이: 몸이 크고 귀가 작고 꼬리가 짧고 굵다.</summary>
        public static BallCatLook Chubby => new BallCatLook
        {
            name = "Chubby",
            bodyScale = 1.15f,
            earHeight = 0.32f,
            earRadius = 0.24f,
            earSpreadDegrees = 38f,
            earTiltDegrees = 6f,
            tailLength = 0.6f,
            tailRadius = 0.22f,
            tailCurl = 0.35f,
        };

        /// <summary>날씬한 고양이: 몸이 작고 귀가 길고 꼬리가 길고 가늘다.</summary>
        public static BallCatLook Slim => new BallCatLook
        {
            name = "Slim",
            bodyScale = 0.9f,
            earHeight = 0.56f,
            earRadius = 0.22f,
            earSpreadDegrees = 26f,
            earTiltDegrees = 10f,
            tailLength = 1.25f,
            tailRadius = 0.11f,
            tailCurl = 0.7f,
        };

        /// <summary>씬 이름으로 본보기를 고른다. 이름이 'BallCat'으로 시작하지 않으면 null, 끝이 'Chubby'면 Chubby, 'Slim'이면 Slim, 그 밖(BallCatSandbox 등)은 Default다.</summary>
        public static BallCatLook ForScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith("BallCat", System.StringComparison.Ordinal)) return null;
            if (sceneName.EndsWith("Chubby", System.StringComparison.Ordinal)) return Chubby;
            if (sceneName.EndsWith("Slim", System.StringComparison.Ordinal)) return Slim;
            return Default;
        }

        /// <summary>퍼즐 층 번호로 본보기를 바꾼다. 1층과 2층이 같은 씬(BallCatSandbox)을 열어도 달라 보이게, 2층에서 기본 고양이(Default)는 날씬한 고양이(Slim)가 된다.
        /// 그 밖의 층, 퍼즐로 열리지 않은 때(floor 0), 씬 이름으로 이미 고른 Chubby와 Slim, 귀 없는 Ball은 그대로 돌려준다.</summary>
        public static BallCatLook ForFloor(BallCatLook look, int floor)
        {
            if (look == null || floor != 2 || look.name != "Default") return look;
            return Slim;
        }
    }
}
