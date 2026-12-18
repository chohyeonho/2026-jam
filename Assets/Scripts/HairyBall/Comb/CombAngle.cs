// 빗이 끄는 방향에 맞춰 도는 각도를 셈한다. 순수 함수라 씬 없이 테스트한다.
// 규칙: 빗살(그림의 '아래')이 앞서고 빗 몸통(얼굴 쪽, 그림의 '위')이 뒤따른다. 곧 그림의 '아래'가 움직이는 방향을 향하고,
// 빗의 긴 변은 움직이는 방향과 직각이 된다.
// 각도는 Unity의 z 회전(도, 반시계가 +, 0 이상 360 미만)이다. 화면 움직임은 픽셀이고 y는 위가 +다.
//   아래로 끌면 0도(그림 그대로, 빗살이 아래), 오른쪽으로 끌면 90도(반시계 90도, 빗살이 오른쪽), 위로 끌면 180도(빗살이 위), 왼쪽으로 끌면 270도(빗살이 왼쪽).
// 아직 움직이지 않은 처음 각도는 0도(똑바로)다.
using UnityEngine;

namespace BeforeJam.HairyBall.Comb
{
    public static class CombAngle
    {
        // 움직임 문턱(프레임당 픽셀). 이보다 작게 움직이면 지금 각도를 지킨다.
        //   0.5: 너무 느슨하다. 손 떨림에도 빗이 휙휙 돈다.
        //   8: 너무 빡빡하다. 천천히 빗으면 빗이 방향을 따라오지 않는다.
        //   2: 중간. 지금 값.
        public const float MoveThresholdPixels = 2f;

        // 목표 각도로 도는 속도 한도(초당 도).
        //   180: 너무 느슨하다. 방향을 바꾼 뒤 한참 뒤에야 빗이 따라온다.
        //   1440: 너무 빡빡하다. 거의 한 프레임에 꺾여 빗이 깜박이듯 튄다.
        //   540: 중간. 지금 값. 반 바퀴에 3분의 1초.
        public const float MaxDegreesPerSecond = 540f;

        /// <summary>움직임이 문턱 이상인지.</summary>
        public static bool Moves(Vector2 move) => move.sqrMagnitude >= MoveThresholdPixels * MoveThresholdPixels;

        /// <summary>화면 움직임 move 쪽으로 그림의 '아래'(빗살)가 향하는 각도(0 이상 360 미만).</summary>
        public static float Target(Vector2 move)
            => Wrap(Mathf.Atan2(move.y, move.x) * Mathf.Rad2Deg + 90f);

        /// <summary>지금 각도 current에서 seconds 뒤의 각도. 움직임이 문턱보다 작으면 current 그대로, 아니면 목표 쪽 짧은 길로 속도 한도만큼만 돈다.</summary>
        public static float Next(float current, Vector2 move, float seconds)
        {
            if (!Moves(move)) return current;
            float step = MaxDegreesPerSecond * Mathf.Max(seconds, 0f);
            return Wrap(Mathf.MoveTowardsAngle(current, Target(move), step));
        }

        /// <summary>각도를 0 이상 360 미만으로 접는다.</summary>
        public static float Wrap(float degrees)
        {
            float r = Mathf.Repeat(degrees, 360f);
            return r >= 360f ? 0f : r;
        }
    }
}
