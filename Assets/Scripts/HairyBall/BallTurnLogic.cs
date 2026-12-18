// 오른쪽 끌기로 공을 돌리는 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 자유 굴리기다: 끌 때마다 화면(카메라)의 세로축과 가로축 둘레의 작은 돌림을 지금 돌림에 덧곱한다. 손으로 공 겉을 잡고 미는 것처럼, 끄는 쪽으로 보이는 면이 따라온다.
// 좌우도 위아래도 각도 제한이 없어 끝없이 돌고, 공이 어떻게 돌아가 있든 같다. 공을 굴리는 대로 얼굴도 함께 돈다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class BallTurnLogic
    {
        /// <summary>돌림 rotation인 공을 끌기 pixels(화면 픽셀, 오른쪽과 위가 +)만큼 굴린 뒤의 돌림. view는 카메라의 돌림이다.
        /// 오른쪽으로 끌면 카메라 쪽 면이 화면 오른쪽으로(화면 세로축 둘레 -x), 위로 끌면 화면 위로(화면 가로축 둘레 +y) 간다. 막는 각이 없다.</summary>
        public static Quaternion Drag(Quaternion rotation, Vector2 pixels, float degreesPerPixel, Quaternion view)
        {
            Quaternion spin = Quaternion.AngleAxis(-pixels.x * degreesPerPixel, view * Vector3.up)
                * Quaternion.AngleAxis(pixels.y * degreesPerPixel, view * Vector3.right);
            return spin * rotation;
        }

        /// <summary>좌우 yaw(도, 세계 세로축 둘레)와 위아래 pitch(도)로 적은 돌림. 공을 한 모습으로 바로 놓을 때만 쓴다(OrbitCamera.SetTurn). 둘 다 0이면 처음 모습이고, 막는 각이 없다.</summary>
        public static Quaternion Rotation(float yaw, float pitch) => Quaternion.Euler(pitch, yaw, 0f);
    }
}
