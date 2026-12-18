// 털이 모여 뾰족하게 솟는 지점(지수가 0이 아닌 영점)마다 띄울 픽셀 동그라미의 자리 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 영점 목록, 공의 중심과 돌림과 반지름, 카메라 자리를 받아 '보이는 동그라미 목록'을 돌려준다. 그리기는 SpikeRingLayer가 한다.
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public struct SpikeRing
    {
        public int zero;      // 영점 목록에서의 차례
        public Vector3 local; // 로컬 단위 구 위 자리
        public Vector3 world; // 동그라미 중심(털 끝보다 살짝 바깥)
        public float scale;   // 1, 잡혀 끌리는 지점은 GrabbedScale
    }

    public static class SpikeRingLogic
    {
        /// <summary>동그라미 지름 / 공 지름. 너무 느슨 0.3(둘레 털결까지 덮어 어디가 지점인지 흐려진다), 너무 빡빡 0.12(RasterPixel 144칸에서 고리 속이 두세 칸뿐이라 점처럼 보인다), 중간 0.2.</summary>
        public const float DiameterPerBall = 0.2f;
        /// <summary>동그라미 중심을 공 겉에서 띄우는 높이(공 반지름 1 기준). 솟는 털 끝이 hairLength 0.12 x swirlHeightScale 1.8 = 0.216이라 그보다 살짝 바깥이다.</summary>
        public const float Lift = 0.24f;
        /// <summary>공 가장자리 여유(도). 법선과 카메라 쪽 방향의 각이 90도에서 이만큼 모자라야 보인다.</summary>
        public const float EdgeMarginDegrees = 5f;
        /// <summary>잡고 끄는 동안 잡힌 지점의 동그라미 배율.</summary>
        public const float GrabbedScale = 1.15f;
        /// <summary>잡힌 자리(GrabbedZero)에서 이 각도(도) 안의 가장 가까운 지점을 잡힌 지점으로 본다.</summary>
        public const float GrabMatchDegrees = 20f;

        /// <summary>그림 한 변의 픽셀 수. 고리 바깥 지름 21픽셀에 가장자리 1픽셀씩 비운다.</summary>
        public const int TextureSize = 23;
        /// <summary>고리 바깥 지름(픽셀). 사각형 크기는 이 지름이 DiameterPerBall이 되게 잡는다.</summary>
        public const int RingPixels = 21;

        /// <summary>보이는 동그라미를 rings에 채운다(먼저 비운다). 지수가 0이 아닌 지점마다 하나이고, 공 뒤쪽 지점은 빠지고, cleared면 비어 있다.</summary>
        /// <param name="grabbed">잡혀 끌리는 지점의 영점 목록 차례. 없으면 -1.</param>
        public static void Visible(IReadOnlyList<Zero> zeros, Vector3 center, Quaternion rotation, float radius,
            Vector3 cameraPosition, Vector3 cameraForward, bool orthographic, bool cleared, int grabbed, List<SpikeRing> rings)
        {
            rings.Clear();
            if (cleared || zeros == null) return;
            for (int i = 0; i < zeros.Count; i++)
            {
                if (zeros[i].index == 0) continue; // 털이 서지 않는 짧은 벡터 자리
                Vector3 local = zeros[i].position;
                if (local.sqrMagnitude < 1e-12f) continue;
                local.Normalize();
                Vector3 normal = rotation * local;
                Vector3 surface = center + normal * radius;
                if (!Faces(normal, surface, cameraPosition, cameraForward, orthographic)) continue;
                rings.Add(new SpikeRing
                {
                    zero = i,
                    local = local,
                    world = center + normal * (radius * (1f + Lift)),
                    scale = i == grabbed ? GrabbedScale : 1f,
                });
            }
        }

        /// <summary>공 겉의 점 surface(법선 normal)가 카메라 쪽을 보는지. 가장자리 여유 EdgeMarginDegrees를 둔다.</summary>
        public static bool Faces(Vector3 normal, Vector3 surface, Vector3 cameraPosition, Vector3 cameraForward, bool orthographic)
        {
            Vector3 toCamera = orthographic ? -cameraForward : cameraPosition - surface;
            if (toCamera.sqrMagnitude < 1e-12f) return false;
            return Vector3.Angle(normal, toCamera) < 90f - EdgeMarginDegrees;
        }

        /// <summary>잡고 끄는 중이면 grabbedLocal에 가장 가까운 지수가 0이 아닌 지점의 차례. 잡지 않았거나 GrabMatchDegrees 안에 없으면 -1.</summary>
        public static int GrabbedIndex(IReadOnlyList<Zero> zeros, bool isGrabbing, Vector3 grabbedLocal)
        {
            if (!isGrabbing || zeros == null || grabbedLocal.sqrMagnitude < 1e-12f) return -1;
            int best = -1;
            float bestAngle = GrabMatchDegrees;
            for (int i = 0; i < zeros.Count; i++)
            {
                if (zeros[i].index == 0) continue;
                float angle = Vector3.Angle(zeros[i].position, grabbedLocal);
                if (angle > bestAngle) continue;
                bestAngle = angle;
                best = i;
            }
            return best;
        }

        /// <summary>동그라미 사각형 한 변의 월드 길이. 고리 바깥 지름이 공 지름의 DiameterPerBall이 된다.</summary>
        public static float QuadSize(float radius)
        {
            return 2f * radius * DiameterPerBall * TextureSize / RingPixels;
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
