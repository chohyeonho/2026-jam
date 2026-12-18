// 털이 모여 뾰족하게 솟는 지점(지수가 0이 아닌 영점) 가운데 털이 가장 많이 모인 한 곳에만 띄울 픽셀 동그라미의 자리 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 지점마다 '모인 정도'를 재고(Gathering), 가장 모인 지점을 고르고(Pick: 모인 정도가 비기면 앞에서 보이는 지점), 그 지점이 보이면 동그라미 하나를 돌려준다(Visible). 그리기는 SpikeRingLayer가 한다.
using System;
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

        // 모인 정도: 지점 둘레 각반경 GatherRadiusDegrees의 고리 위 GatherSamples개 점에서,
        // 털결(장의 접선 성분을 길이 1로 맞춘 것)이 그 지점을 향하는 성분의 평균이다. 모두 지점 쪽을 향하면 1, 맴돌기만 하면 0, 모두 멀어지면 -1.
        /// <summary>모인 정도를 재는 고리의 각반경(도). 너무 느슨 25(이웃 지점의 털결까지 섞여 어느 지점의 값인지 흐려진다), 너무 빡빡 4(장 격자 한 칸 안이라 보간된 짧은 벡터의 잡음을 잰다), 중간 12.</summary>
        public const float GatherRadiusDegrees = 12f;
        /// <summary>고리 위 표본 수. 너무 느슨 4(네 방향뿐이라 한쪽에서만 쓸려 온 털결에 값이 튄다), 너무 빡빡 48(값은 거의 같은데 매 프레임 장 읽기만 네 배다), 중간 12.</summary>
        public const int GatherSamples = 12;
        /// <summary>고른 지점을 옮기는 배율. 다른 지점의 모인 정도가 지금 것의 이 배율에 SwitchMargin을 더한 값보다 커야 옮긴다. 너무 느슨 1.05(비슷한 두 지점 사이를 프레임마다 오간다), 너무 빡빡 2(훨씬 더 모인 지점이 생겨도 옛 지점에 붙어 있다), 중간 1.25.</summary>
        public const float SwitchRatio = 1.25f;
        /// <summary>옮길 때 더하는 작은 여유. 지금 것의 모인 정도가 0 근처여도 잡음으로 옮기지 않게 한다.</summary>
        public const float SwitchMargin = 0.05f;
        /// <summary>비김 여유. 모인 정도가 가장 큰 값에서 이 차이 안이면 비긴 것으로 보고, 그 가운데 앞에서 보이는 지점을 고른다. 너무 느슨 0.4(뒤쪽 지점이 훨씬 더 모였는데도 앞쪽에 동그라미가 떠 끌 자리를 잘못 알린다), 너무 빡빡 0.01(처음 장면처럼 둘 다 0 근처일 때 잡음 -0.018 하나로 뒤쪽이 골라져 동그라미가 안 뜬다), 중간 0.1.</summary>
        public const float TieMargin = 0.1f;
        /// <summary>지난 프레임에 고른 자리에서 이 각도(도) 안의 가장 가까운 지점을 같은 지점으로 본다.</summary>
        public const float KeepMatchDegrees = 15f;

        /// <summary>그림 한 변의 픽셀 수. 고리 바깥 지름 21픽셀에 가장자리 1픽셀씩 비운다.</summary>
        public const int TextureSize = 23;
        /// <summary>고리 바깥 지름(픽셀). 사각형 크기는 이 지름이 DiameterPerBall이 되게 잡는다.</summary>
        public const int RingPixels = 21;

        /// <summary>로컬 단위 구 위 지점 point 둘레의 모인 정도(-1..1). field는 방향을 주면 그 자리의 장 벡터를 돌려준다. field가 없으면 0.</summary>
        public static float GatheringAt(Vector3 point, Func<Vector3, Vector3> field)
        {
            if (field == null || point.sqrMagnitude < 1e-12f) return 0f;
            Vector3 p = point.normalized;
            Vector3 e1 = Vector3.Cross(p, Mathf.Abs(p.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 e2 = Vector3.Cross(p, e1);
            float r = GatherRadiusDegrees * Mathf.Deg2Rad;
            float cosR = Mathf.Cos(r), sinR = Mathf.Sin(r);
            float sum = 0f;
            for (int k = 0; k < GatherSamples; k++)
            {
                float a = 2f * Mathf.PI * k / GatherSamples;
                Vector3 s = p * cosR + (e1 * Mathf.Cos(a) + e2 * Mathf.Sin(a)) * sinR;
                Vector3 grain = Vector3.ProjectOnPlane(field(s), s);
                float length = grain.magnitude;
                if (length < 1e-6f) continue; // 털결이 없는 자리는 0으로 센다
                Vector3 toward = (p - s * Vector3.Dot(p, s)).normalized; // s의 접평면에서 지점을 향하는 방향
                sum += Vector3.Dot(grain, toward) / length;
            }
            return sum / GatherSamples;
        }

        /// <summary>영점마다 모인 정도를 gathering에 채운다(먼저 비운다). 지수가 0인 자리는 고르지 않으니 음의 무한대다.</summary>
        public static void Gathering(IReadOnlyList<Zero> zeros, Func<Vector3, Vector3> field, List<float> gathering)
        {
            gathering.Clear();
            if (zeros == null) return;
            for (int i = 0; i < zeros.Count; i++)
                gathering.Add(zeros[i].index == 0 ? float.NegativeInfinity : GatheringAt(zeros[i].position, field));
        }

        /// <summary>영점마다 앞에서 보이는 정도를 facing에 채운다(먼저 비운다). 카메라 쪽을 보는 지점(Faces)은 법선과 카메라 쪽 방향의 코사인(0보다 크고, 정면일수록 1에 가깝다), 뒤쪽이거나 가장자리 여유 밖이면 -1이다.</summary>
        public static void Facing(IReadOnlyList<Zero> zeros, Vector3 center, Quaternion rotation, float radius,
            Vector3 cameraPosition, Vector3 cameraForward, bool orthographic, List<float> facing)
        {
            facing.Clear();
            if (zeros == null) return;
            for (int i = 0; i < zeros.Count; i++)
            {
                Vector3 local = zeros[i].position;
                if (local.sqrMagnitude < 1e-12f)
                {
                    facing.Add(-1f);
                    continue;
                }
                Vector3 normal = rotation * local.normalized;
                Vector3 surface = center + normal * radius;
                if (!Faces(normal, surface, cameraPosition, cameraForward, orthographic))
                {
                    facing.Add(-1f);
                    continue;
                }
                Vector3 toCamera = orthographic ? -cameraForward : cameraPosition - surface;
                facing.Add(Vector3.Dot(normal, toCamera.normalized));
            }
        }

        /// <summary>다음에 고를 지점의 영점 목록 차례. 없으면 -1. 모인 정도가 가장 큰 값에서 TieMargin 안에 든 지점들 가운데 앞에서 보이는 것(facing이 0보다 큰 것)이 있으면 그 가운데 가장 정면인 것을 고르고,
        /// 없으면 가장 큰 지점을 고른다(공 뒤쪽이면 동그라미가 없다). 지금 고른 지점(current에서 KeepMatchDegrees 안의 가장 가까운 지점)이 아직 있으면 가장 큰 값이 SwitchThreshold보다 클 때만 옮기되,
        /// 지금 고른 지점이 뒤쪽이고 비기는 앞쪽 지점이 있으면 바로 앞쪽으로 옮긴다. 지수가 0인 자리와 모인 정도가 음의 무한대인 자리는 후보가 아니다.</summary>
        /// <param name="facing">영점마다 앞에서 보이는 정도(Facing). null이면 앞에서 보이는 지점이 없는 것으로 본다.</param>
        public static int Pick(IReadOnlyList<Zero> zeros, IReadOnlyList<float> gathering, bool hasCurrent, Vector3 current, IReadOnlyList<float> facing)
        {
            if (zeros == null || gathering == null) return -1;
            int count = Mathf.Min(zeros.Count, gathering.Count);
            int best = -1, kept = -1;
            float bestGathering = float.NegativeInfinity;
            float keptAngle = KeepMatchDegrees;
            bool lookForKept = hasCurrent && current.sqrMagnitude > 1e-12f;
            for (int i = 0; i < count; i++)
            {
                if (zeros[i].index == 0 || float.IsNegativeInfinity(gathering[i])) continue; // 털이 서지 않는 짧은 벡터 자리
                if (best < 0 || gathering[i] > bestGathering)
                {
                    best = i;
                    bestGathering = gathering[i];
                }
                if (!lookForKept) continue;
                float angle = Vector3.Angle(zeros[i].position, current);
                if (angle > keptAngle) continue;
                keptAngle = angle;
                kept = i;
            }
            if (best < 0) return -1;
            // 가장 큰 값과 비기는(차이가 TieMargin 안인) 지점들 가운데 앞에서 보이는 가장 정면인 지점.
            int front = -1;
            float frontFacing = 0f;
            if (facing != null)
            {
                int facingCount = Mathf.Min(count, facing.Count);
                for (int i = 0; i < facingCount; i++)
                {
                    if (zeros[i].index == 0 || float.IsNegativeInfinity(gathering[i])) continue;
                    if (gathering[i] < bestGathering - TieMargin) continue;
                    if (facing[i] <= frontFacing) continue;
                    frontFacing = facing[i];
                    front = i;
                }
            }
            int chosen = front >= 0 ? front : best;
            if (kept < 0 || kept == chosen) return chosen;
            bool keptIsFront = facing != null && kept < facing.Count && facing[kept] > 0f;
            if (!keptIsFront && front >= 0) return front; // 뒤쪽 지점을 붙들고 있는데 비기는 앞쪽 지점이 있다
            return bestGathering > SwitchThreshold(gathering[kept]) ? chosen : kept;
        }

        /// <summary>지금 고른 지점의 모인 정도가 current일 때, 다른 지점이 넘어야 옮기는 값. current가 음수여도 문턱이 current보다 높게 |current|로 잰다.</summary>
        public static float SwitchThreshold(float current)
        {
            return current + Mathf.Abs(current) * (SwitchRatio - 1f) + SwitchMargin;
        }

        /// <summary>보이는 동그라미를 rings에 채운다(먼저 비운다). 많아야 하나다: 고른 지점 picked가 카메라 쪽을 볼 때만 그 하나이고, 공 뒤쪽이면 비어 있다(다른 지점으로 바꾸지 않는다). cleared면 비어 있다.</summary>
        /// <param name="grabbed">잡혀 끌리는 지점의 영점 목록 차례. 없으면 -1.</param>
        /// <param name="picked">Pick이 고른 지점의 영점 목록 차례. 없으면 -1.</param>
        public static void Visible(IReadOnlyList<Zero> zeros, Vector3 center, Quaternion rotation, float radius,
            Vector3 cameraPosition, Vector3 cameraForward, bool orthographic, bool cleared, int grabbed, int picked, List<SpikeRing> rings)
        {
            rings.Clear();
            if (cleared || zeros == null || picked < 0 || picked >= zeros.Count) return;
            if (zeros[picked].index == 0) return; // 털이 서지 않는 짧은 벡터 자리
            Vector3 local = zeros[picked].position;
            if (local.sqrMagnitude < 1e-12f) return;
            local.Normalize();
            Vector3 normal = rotation * local;
            Vector3 surface = center + normal * radius;
            if (!Faces(normal, surface, cameraPosition, cameraForward, orthographic)) return;
            rings.Add(new SpikeRing
            {
                zero = picked,
                local = local,
                world = center + normal * (radius * (1f + Lift)),
                scale = picked == grabbed ? GrabbedScale : 1f,
            });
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
