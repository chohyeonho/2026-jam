// 오른쪽 끌기로 공을 돌리는 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 공의 돌림은 두 값에서 매번 새로 만든다: 좌우 돌기(yaw, 공의 세로축 둘레)와 끄덕임(pitch, 화면의 가로축인 세계 x축 둘레, 위아래 끝이 막혀 있다).
// 끄덕임은 공의 가로축이 아니라 화면의 가로축 둘레다. 공의 가로축 둘레로 끄덕이면 공을 반 바퀴 돌려 뒤쪽을 앞에 둔 때에 위로 끌어도 보이는 면이 아래로 간다(끄는 반대로 돈다).
// 끌 때마다 작은 돌림을 앞의 돌림에 곱해 쌓지 않으므로, 끌기를 아무리 섞어도 옆으로 눕는 기울음(roll)이 생기지 않는다: 공의 세로축은 카메라 쪽이나 그 반대로만 숙고, 화면에서는 늘 곧게 서 있다.
// 카메라는 -z 쪽에서 +z를 본다고 본다(OrbitCamera의 yaw 0, 씬 값이다).
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class BallTurnLogic
    {
        /// <summary>끄덕임의 위아래 끝(도). OrbitCamera의 maxNodDegrees 기본값이다.</summary>
        public const float DefaultMaxPitch = 60f;

        /// <summary>좌우 돌기 yaw(도)와 끄덕임 pitch(도)에서 낸 공의 돌림. 먼저 세로축으로 돌고 그다음 화면의 가로축(세계 x축)으로 끄덕인다. 화면에서 본 기울음은 늘 0이다.
        /// 둘 다 0이면 돌리지 않은 처음 모습이고, yaw가 180이면 얼굴 정반대편(꼬리 자리)이 카메라 쪽으로 바로 선 채 온다.</summary>
        public static Quaternion Rotation(float yaw, float pitch) => Quaternion.Euler(pitch, 0f, 0f) * Quaternion.Euler(0f, yaw, 0f);

        /// <summary>끌기 pixels(화면 픽셀, 오른쪽과 위가 +)만큼 yaw와 pitch를 옮긴다. 공이 어느 쪽으로 돌아가 있든 오른쪽으로 끌면 보이는 앞면이 오른쪽으로, 위로 끌면 앞면이 위로 간다.
        /// pitch는 -maxPitch에서 maxPitch 사이에서 멈추고, yaw는 -180에서 180 사이로 감아 한없이 돈다.</summary>
        public static void Drag(ref float yaw, ref float pitch, Vector2 pixels, float degreesPerPixel, float maxPitch)
        {
            yaw = Wrap(yaw - pixels.x * degreesPerPixel);
            pitch = ClampPitch(pitch + pixels.y * degreesPerPixel, maxPitch);
        }

        /// <summary>pitch를 -maxPitch에서 maxPitch 사이로 자른다. maxPitch는 0에서 89 사이로 본다.</summary>
        public static float ClampPitch(float pitch, float maxPitch)
        {
            float max = Mathf.Clamp(maxPitch, 0f, 89f);
            return Mathf.Clamp(pitch, -max, max);
        }

        /// <summary>각(도)을 -180에서 180 사이로 감는다.</summary>
        public static float Wrap(float degrees) => Mathf.Repeat(degrees + 180f, 360f) - 180f;

        /// <summary>이미 돌아가 있는 공의 돌림 rotation에서 yaw와 pitch를 읽는다(기울음은 버린다). 다른 코드가 공의 돌림을 직접 바꾼 뒤에 거기서 이어 돌리려고 쓴다.
        /// pitch는 공의 세로축(로컬 +y)이 카메라 쪽이나 반대로 숙은 각으로 읽어 maxPitch 안으로 자르고, yaw는 그 끄덕임을 푼 뒤 공의 앞뒤 축(로컬 +z)이 향하는 곳으로 읽는다.</summary>
        public static void FromRotation(Quaternion rotation, float maxPitch, out float yaw, out float pitch)
        {
            Vector3 up = rotation * Vector3.up;
            float nod = new Vector2(up.y, up.z).sqrMagnitude < 1e-10f ? 0f : Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg;
            pitch = ClampPitch(nod, maxPitch);
            Vector3 forward = Quaternion.Inverse(Quaternion.Euler(pitch, 0f, 0f)) * (rotation * Vector3.forward);
            yaw = new Vector2(forward.x, forward.z).sqrMagnitude < 1e-10f ? 0f : Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }
    }
}
