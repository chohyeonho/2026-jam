// 빗는 동안 고양이 얼굴이 짓는 나른한 표정의 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 왼쪽 단추로 끌어 실제로 빗는 동안(HairyBallBrush.IsCombing) 눈이 나른한 꼴이고, 빗기를 멈춘 뒤 combFaceHoldSeconds 가 지나면 평소 눈으로 돌아온다.
// 다른 표정(별똥별이 닿을 때의 놀란 표정)과 겹치면 그쪽이 이긴다: Look 의 startled 인자로 받는다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class CombFaceLogic
    {
        /// <summary>평소 눈.</summary>
        public const int Normal = 0;
        /// <summary>나른한 눈.</summary>
        public const int Drowsy = 1;
        /// <summary>아직 한 번도 빗지 않았을 때의 '빗기를 멈춘 뒤 지난 시간'.</summary>
        public const float NotYet = float.PositiveInfinity;

        /// <summary>나른한 눈의 그림 칸: 아래로 굽은 선 7x3. 고양이 얼굴 그림의 왼쪽 위 빈 자리(볼 위, 리본 왼쪽)라 평소 조각의 칸도 그림의 크기도 그대로다.</summary>
        public static readonly RectInt DrowsyEyeCells = new RectInt(0, 15, 7, 3);

        /// <summary>빗기를 멈춘 뒤 지난 시간(초)을 한 프레임 나아가게 한다. 빗는 중이면 0, 아니면 deltaTime 만큼 는다.</summary>
        public static float Step(float sinceComb, float deltaTime, bool combing)
        {
            if (combing) return 0f;
            return sinceComb + Mathf.Max(0f, deltaTime);
        }

        /// <summary>나른한 표정인지: 빗는 중이거나, 멈춘 뒤 holdSeconds 가 아직 안 지났다.</summary>
        public static bool IsDrowsy(bool combing, float sinceComb, float holdSeconds)
        {
            return combing || sinceComb < holdSeconds;
        }

        /// <summary>지금 그릴 눈. startled(놀란 표정 중)이면 나른한 눈을 그리지 않는다(놀란 표정이 이긴다).</summary>
        public static int Look(bool combing, float sinceComb, float holdSeconds, bool startled)
        {
            if (startled) return Normal;
            return IsDrowsy(combing, sinceComb, holdSeconds) ? Drowsy : Normal;
        }

        /// <summary>나른한 눈 칸 안의 (x, y)가 어두운 색인지(1) 투명인지(0). y는 아래에서 위로다. 양 끝이 살짝 올라간, 아래로 굽은 두 칸 굵기의 선이고 좌우가 같다.</summary>
        public static int DrowsyTexel(int x, int y)
        {
            if (x < 0 || x > 6 || y < 0 || y > 2) return 0;
            if (y == 2) return x <= 1 || x >= 5 ? 1 : 0;
            if (y == 1) return 1;
            return x >= 1 && x <= 5 ? 1 : 0;
        }

        /// <summary>방향 local 에 칸 cells 크기의 사각형 네 모서리(월드). 틀과 차례는 BallCatFaceLogic.Quad 와 같다(왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래). 나른한 눈을 평소 눈 자리에 놓는다.</summary>
        public static void EyeQuad(Vector3 local, RectInt cells, Vector3 center, Quaternion rotation, float radius, Vector3[] corners)
        {
            if (corners == null || corners.Length < 4) return;
            BallFaceLogic.Frame(rotation, 0f, out Vector3 right, out Vector3 up, out _);
            Vector3 c = center + rotation * local * (radius * (1f + BallFaceLogic.Lift));
            float texel = radius * BallFaceLogic.TexelPerRadius;
            Vector3 hx = right * (cells.width * texel * 0.5f);
            Vector3 hy = up * (cells.height * texel * 0.5f);
            corners[0] = c - hx - hy;
            corners[1] = c - hx + hy;
            corners[2] = c + hx + hy;
            corners[3] = c + hx - hy;
        }
    }
}
