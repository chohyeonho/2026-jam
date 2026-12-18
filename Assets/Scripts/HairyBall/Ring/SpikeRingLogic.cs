// 털을 모을 곳(꼬리 자리, HairyBallGoal.TailDirection)에 하나만 고정해 띄우는 픽셀 동그라미의 자리 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 동그라미는 털이 뾰족하게 솟는 지점을 따라다니지 않는다. 공의 로컬 방향 하나에 붙어 공과 함께 돌고, 그 자리가 카메라에서 보아 공 뒤쪽이면 없다(Visible). 그리기는 SpikeRingLayer가 한다.
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public struct SpikeRing
    {
        public Vector3 local; // 로컬 단위 구 위 자리(털을 모을 곳의 방향)
        public Vector3 world; // 동그라미 중심
    }

    public static class SpikeRingLogic
    {
        /// <summary>동그라미 속(투명한 구멍)의 지름 / 공 지름. 꼬리 뿌리가 그 안에 들어가게, 꼬리 뿌리 지름의 1.3배다.
        /// 꼬리 뿌리 반지름은 BallCatLook.tailRadius 0.16(공 반지름 1 기준)이라 뿌리 지름 / 공 지름도 0.16이고, 0.16 x 1.3 = 0.208이다.
        /// 너무 느슨 0.32(뿌리의 두 배라 어디서 꼬리가 나오는지 흐려진다), 너무 빡빡 0.16(뿌리가 고리에 딱 닿아 고리를 가린다), 중간 0.208.</summary>
        public const float HoleDiameterPerBall = 0.208f;
        /// <summary>동그라미 중심을 공 겉에서 띄우는 높이(공 반지름 1 기준). 꼬리 뿌리가 공 겉에 있으니 띄우지 않는다. 띄우면 비스듬히 볼 때 동그라미가 뿌리에서 옆으로 어긋난다. 깊이 판정을 꺼 그려 털에 묻히지 않는다.</summary>
        public const float Lift = 0f;
        /// <summary>공 가장자리 여유(도). 법선과 카메라 쪽 방향의 각이 90도에서 이만큼 모자라야 보인다.</summary>
        public const float EdgeMarginDegrees = 5f;

        /// <summary>그림 한 변의 픽셀 수. 고리 바깥 지름 21픽셀에 가장자리 1픽셀씩 비운다.</summary>
        public const int TextureSize = 23;
        /// <summary>고리 바깥 지름(픽셀).</summary>
        public const int RingPixels = 21;
        /// <summary>고리 속(투명한 구멍)의 지름(픽셀). 바깥 지름에서 고리 두께 4픽셀(외곽선 1, 흰색 2, 외곽선 1)을 양쪽으로 뺀다. 사각형 크기는 이 지름이 HoleDiameterPerBall이 되게 잡는다.</summary>
        public const int HolePixels = RingPixels - 8;

        /// <summary>보이는 동그라미를 rings에 채운다(먼저 비운다). 많아야 하나다: 털을 모을 곳 spot(공의 로컬 방향)이 카메라 쪽을 볼 때만 그 하나이고, 공 뒤쪽이면 비어 있다.</summary>
        /// <param name="spot">털을 모을 곳의 방향(공의 로컬, HairyBallGoal.TailDirection). 길이는 상관없다.</param>
        public static void Visible(Vector3 spot, Vector3 center, Quaternion rotation, float radius,
            Vector3 cameraPosition, Vector3 cameraForward, bool orthographic, List<SpikeRing> rings)
        {
            rings.Clear();
            if (spot.sqrMagnitude < 1e-12f) return;
            Vector3 local = spot.normalized;
            Vector3 normal = rotation * local;
            Vector3 surface = center + normal * radius;
            if (!Faces(normal, surface, cameraPosition, cameraForward, orthographic)) return;
            rings.Add(new SpikeRing
            {
                local = local,
                world = center + normal * (radius * (1f + Lift)),
            });
        }

        /// <summary>공 겉의 점 surface(법선 normal)가 카메라 쪽을 보는지. 가장자리 여유 EdgeMarginDegrees를 둔다.</summary>
        public static bool Faces(Vector3 normal, Vector3 surface, Vector3 cameraPosition, Vector3 cameraForward, bool orthographic)
        {
            Vector3 toCamera = orthographic ? -cameraForward : cameraPosition - surface;
            if (toCamera.sqrMagnitude < 1e-12f) return false;
            return Vector3.Angle(normal, toCamera) < 90f - EdgeMarginDegrees;
        }

        /// <summary>동그라미 사각형 한 변의 월드 길이. 고리 속 지름이 공 지름의 HoleDiameterPerBall이 된다.</summary>
        public static float QuadSize(float radius)
        {
            return 2f * radius * HoleDiameterPerBall * TextureSize / HolePixels;
        }

        /// <summary>그림의 픽셀 (x, y)가 무엇인지: 0 투명, 1 어두운 외곽선, 2 흰 고리. 안쪽 외곽선 1픽셀, 흰색 2픽셀, 바깥 외곽선 1픽셀이고 속은 비어 있다.</summary>
        public static int RingPixel(int x, int y)
        {
            float c = (TextureSize - 1) * 0.5f;
            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
            float outer = RingPixels * 0.5f; // 10.5
            if (d >= outer || d < outer - 4f) return 0;
            if (d >= outer - 1f || d < outer - 3f) return 1;
            return 2;
        }
    }
}
