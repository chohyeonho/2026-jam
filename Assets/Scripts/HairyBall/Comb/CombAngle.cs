// 빗이 끄는 방향에 맞춰 도는 각도를 셈한다. 순수 함수라 씬 없이 테스트한다.
// 규칙: 빗살(그림의 '아래')이 앞서고 빗 몸통(얼굴 쪽, 그림의 '위')이 뒤따른다. 곧 그림의 '아래'가 움직이는 방향을 향하고,
// 빗의 긴 변은 움직이는 방향과 직각이 된다.
// 각도는 Unity의 z 회전(도, 반시계가 +, 0 이상 360 미만)이다. 화면 움직임은 픽셀이고 y는 위가 +다.
//   아래로 끌면 0도(그림 그대로, 빗살이 아래), 오른쪽으로 끌면 90도(반시계 90도, 빗살이 오른쪽), 위로 끌면 180도(빗살이 위), 왼쪽으로 끌면 270도(빗살이 왼쪽).
// 아직 움직이지 않은 처음 각도는 0도(똑바로)다.
// 도는 양은 시간이 아니라 그 프레임에 포인터가 움직인 거리에 달려 있다: 포인터가 멈춘 프레임부터 각도는 바뀌지 않는다(Step).
// 도는 쪽은 늘 가까운 쪽(180도 이하)이다. 왼쪽이나 오른쪽 한쪽으로 정해 두지 않는다.
using UnityEngine;

namespace BeforeJam.HairyBall.Comb
{
    /// <summary>빗 회전의 상태. CombAngle.Step이 한 프레임씩 넘긴다.</summary>
    public struct CombTurn
    {
        /// <summary>지금 각도(0 이상 360 미만).</summary>
        public float angle;
        /// <summary>따라가는 목표 각도. 멈춘 채 StillSeconds가 지난 뒤에는 angle과 같다.</summary>
        public float target;
        /// <summary>문턱을 넘을 때까지 모으는 이동(픽셀).</summary>
        public Vector2 pending;
        /// <summary>포인터가 멈춘 채로 지난 시간(초).</summary>
        public float stillFor;

        public static CombTurn At(float angle)
        {
            float a = CombAngle.Wrap(angle);
            return new CombTurn { angle = a, target = a, pending = Vector2.zero, stillFor = 0f };
        }
    }

    public static class CombAngle
    {
        // 움직임 문턱(화면 픽셀, 1920x1080 기준). 모은 이동이 이보다 작으면 방향을 새로 잡지 않는다.
        //   2: 너무 느슨하다. 손 떨림에도 빗이 돈다.
        //   16: 너무 빡빡하다. 천천히 빗으면 빗이 방향을 따라오지 않는다.
        //   6: 중간. 지금 값.
        public const float MoveThresholdPixels = 6f;
        public const float ReferenceScreenHeight = 1080f;

        // 한 프레임 이동이 이보다 작으면 그 프레임은 멈춘 것으로 센다(픽셀). 멈춘 프레임에는 돌지 않는다.
        public const float StillPixelsPerFrame = 0.5f;

        // 멈춘 프레임이 이만큼(초) 이어지면 모으던 이동과 남은 목표를 버린다. 각도는 이와 상관없이 멈춘 프레임부터 이미 서 있다.
        //   0.02: 너무 느슨하다. 프레임이 빠르면 천천히 끄는 사이사이에도 모으던 이동을 버린다.
        //   0.4: 너무 빡빡하다. 한참 쉰 뒤의 손 떨림이 옛 이동에 더해진다.
        //   0.1: 중간. 지금 값.
        public const float StillSeconds = 0.1f;

        // 포인터가 1픽셀 움직일 때 목표 쪽으로 도는 각(도, 1920x1080 기준).
        //   1: 너무 느슨하다. 90도를 도는 데 90픽셀을 끌어야 해서 빗이 방향을 한참 늦게 따라온다.
        //   30: 너무 빡빡하다. 3픽셀에 90도라 거의 한 프레임에 꺾여 빗이 깜박이듯 튄다.
        //   4: 중간. 지금 값. 22픽셀쯤 끌면 90도를 돈다.
        public const float DegreesPerPixel = 4f;

        /// <summary>화면 높이 screenHeight에서의 움직임 문턱(픽셀). 1080에서 MoveThresholdPixels.</summary>
        public static float ThresholdFor(float screenHeight)
            => screenHeight > 0f ? MoveThresholdPixels * screenHeight / ReferenceScreenHeight : MoveThresholdPixels;

        /// <summary>화면 높이 screenHeight에서 1픽셀에 도는 각(도). 1080에서 DegreesPerPixel. 화면이 크면 같은 손 움직임이 더 많은 픽셀이라 그만큼 작다.</summary>
        public static float DegreesPerPixelFor(float screenHeight)
            => screenHeight > 0f ? DegreesPerPixel * ReferenceScreenHeight / screenHeight : DegreesPerPixel;

        /// <summary>움직임이 문턱 이상인지.</summary>
        public static bool Moves(Vector2 move) => Moves(move, MoveThresholdPixels);

        public static bool Moves(Vector2 move, float threshold) => move.sqrMagnitude >= threshold * threshold;

        /// <summary>한 프레임 이동 move가 멈춘 것으로 셀 만큼 작은지.</summary>
        public static bool IsStill(Vector2 move) => move.sqrMagnitude < StillPixelsPerFrame * StillPixelsPerFrame;

        /// <summary>화면 움직임 move 쪽으로 그림의 '아래'(빗살)가 향하는 각도(0 이상 360 미만).</summary>
        public static float Target(Vector2 move)
            => Wrap(Mathf.Atan2(move.y, move.x) * Mathf.Rad2Deg + 90f);

        /// <summary>current에서 target 쪽으로 가까운 길(180도 이하)로 maxDegrees만큼만 돈 각도. 목표를 넘지 않는다.</summary>
        public static float Toward(float current, float target, float maxDegrees)
            => Wrap(Mathf.MoveTowardsAngle(current, target, Mathf.Max(maxDegrees, 0f)));

        /// <summary>
        /// 한 프레임을 넘긴다. move는 이 프레임의 포인터 이동(픽셀), seconds는 프레임 시간, threshold는 움직임 문턱(픽셀),
        /// degreesPerPixel은 1픽셀에 도는 각(도).
        /// 이동은 문턱을 넘을 때까지 모았다가 넘으면 그 방향을 목표로 잡는다.
        /// 이 프레임에 도는 각은 min(목표까지 남은 각, degreesPerPixel × 이 프레임 이동 픽셀)이고, 가까운 쪽으로 돈다.
        /// 멈춘 프레임(이동이 StillPixelsPerFrame 아래)에는 돌지 않는다. 곧 포인터가 멈춘 프레임부터 각도가 바뀌지 않는다.
        /// 멈춘 프레임이 StillSeconds 이어지면 모으던 이동을 버리고 목표를 지금 각도로 맞춘다.
        /// </summary>
        public static CombTurn Step(CombTurn turn, Vector2 move, float seconds, float threshold, float degreesPerPixel)
        {
            if (IsStill(move))
            {
                turn.stillFor += Mathf.Max(seconds, 0f);
                if (turn.stillFor >= StillSeconds)
                {
                    turn.pending = Vector2.zero;
                    turn.target = turn.angle;
                }
                return turn;
            }
            turn.stillFor = 0f;
            turn.pending += move;
            if (Moves(turn.pending, threshold))
            {
                turn.target = Target(turn.pending);
                turn.pending = Vector2.zero;
            }
            turn.angle = Toward(turn.angle, turn.target, degreesPerPixel * move.magnitude);
            return turn;
        }

        public static CombTurn Step(CombTurn turn, Vector2 move, float seconds)
            => Step(turn, move, seconds, MoveThresholdPixels, DegreesPerPixel);

        /// <summary>각도를 0 이상 360 미만으로 접는다.</summary>
        public static float Wrap(float degrees)
        {
            float r = Mathf.Repeat(degrees, 360f);
            return r >= 360f ? 0f : r;
        }
    }
}
