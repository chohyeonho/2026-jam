// 화살표 겹의 판정. 구 위 한 자리에서 털결이 아직 꼬리를 향하지 않았는지를 순수 함수로 가린다.
// 꼬리 쪽 방향은 그 자리 p에서 꼬리 방향으로 가는 큰 원의 접선(꼬리 방향을 p의 접평면에 내린 것)이다.
// 털결(장의 접선 성분)과 꼬리 쪽 방향 사이 각이 ShowAngleDegrees보다 크면 화살표가 켜지고, HideAngleDegrees보다 작으면 꺼진다.
// 두 각 사이에서는 앞 상태를 지켜 문턱 근처에서 깜빡이지 않는다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class ArrowGuideLogic
    {
        // 보이기 시작하는 각(도). 너무 느슨 30(조금만 비껴도 켜져 다 빗은 곳에도 화살표가 남는다),
        // 너무 빡빡 100(거꾸로 누운 털에만 켜져 옆으로 누운 털은 알려 주지 않는다), 중간 60.
        public const float ShowAngleDegrees = 60f;
        // 사라지는 각(도). 보이기 각보다 작아야 한다. 너무 느슨 55(보이기 각과 붙어 문턱에서 깜빡인다),
        // 너무 빡빡 10(거의 똑바로 빗어야 꺼져 화살표가 지워지지 않는다), 중간 40.
        public const float HideAngleDegrees = 40f;
        // 장 벡터 길이가 평균 길이의 이 몫보다 짧으면 털결 방향이 없다고 본다(털이 뾰족하게 솟는 지점 둘레).
        public const float MinFieldRatio = 0.25f;
        // 꼬리와 그 맞은편에서 이 각도(도) 안은 꼬리 쪽 방향이 정해지지 않아 화살표를 두지 않는다.
        public const float PoleExclusionDegrees = 12f;

        /// <summary>자리 p(구 위 방향)에서 꼬리 쪽 방향(접선, 단위 벡터). 꼬리나 그 맞은편 가까이면 false.</summary>
        public static bool TryTailward(Vector3 p, Vector3 tail, out Vector3 direction)
        {
            direction = Vector3.zero;
            if (p.sqrMagnitude < 1e-12f || tail.sqrMagnitude < 1e-12f) return false;
            p.Normalize();
            tail.Normalize();
            float fromTail = Vector3.Angle(p, tail);
            if (fromTail < PoleExclusionDegrees || fromTail > 180f - PoleExclusionDegrees) return false;
            direction = Vector3.ProjectOnPlane(tail, p).normalized;
            return true;
        }

        /// <summary>자리 p의 털결(장 벡터의 접선 성분)과 꼬리 쪽 방향 사이 각(도). 방향이 정해지지 않으면 -1.</summary>
        public static float AngleFromTailward(Vector3 p, Vector3 fieldVector, float meanLength, Vector3 tail)
        {
            if (!TryTailward(p, tail, out Vector3 tailward)) return -1f;
            Vector3 grain = Vector3.ProjectOnPlane(fieldVector, p.normalized);
            float length = grain.magnitude;
            if (length < 1e-6f) return -1f;
            if (meanLength > 1e-6f && length < meanLength * MinFieldRatio) return -1f;
            return Vector3.Angle(grain, tailward);
        }

        /// <summary>지금 상태 shown을 받아 다음 상태를 돌려준다. 각이 정해지지 않으면 끈다.</summary>
        public static bool Next(bool shown, float angleDegrees)
        {
            if (angleDegrees < 0f) return false;
            if (angleDegrees > ShowAngleDegrees) return true;
            if (angleDegrees < HideAngleDegrees) return false;
            return shown;
        }

        public static bool Next(bool shown, Vector3 p, Vector3 fieldVector, float meanLength, Vector3 tail)
        {
            return Next(shown, AngleFromTailward(p, fieldVector, meanLength, tail));
        }

        /// <summary>자리 p(구 위 방향)가 구역(가운데 방향 zoneCenter, 각반경 zoneRadiusDegrees) 안인지. 얼굴 구역 안의 자리에는 화살표를 띄우지 않는다.
        /// 각반경이 0 이하이거나 방향이 없으면 false(구역이 없다).</summary>
        public static bool InZone(Vector3 p, Vector3 zoneCenter, float zoneRadiusDegrees)
        {
            if (zoneRadiusDegrees <= 0f) return false;
            if (p.sqrMagnitude < 1e-12f || zoneCenter.sqrMagnitude < 1e-12f) return false;
            return Vector3.Angle(p, zoneCenter) <= zoneRadiusDegrees;
        }

        /// <summary>구 위에 고르게 퍼진 자리 count개(피보나치 격자, 단위 벡터).</summary>
        public static Vector3[] FibonacciPoints(int count)
        {
            count = Mathf.Max(1, count);
            var points = new Vector3[count];
            float goldenAngle = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count;
                float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float phi = i * goldenAngle;
                points[i] = new Vector3(Mathf.Cos(phi) * ring, y, Mathf.Sin(phi) * ring).normalized;
            }
            return points;
        }

        // 화살표 그림의 방향 수. 화면에서 45도마다 한 장이다.
        public const int DirectionCount = 8;

        /// <summary>화면에서 본 방향(x 오른쪽, y 위)에 가장 가까운 8방향 번호. 0 오른쪽, 1 오른쪽 위, 2 위, ... 7 오른쪽 아래(반시계로 45도씩). 길이가 0이면 0.</summary>
        public static int ScreenDirectionIndex(Vector2 screenDirection)
        {
            if (screenDirection.sqrMagnitude < 1e-12f) return 0;
            float degrees = Mathf.Atan2(screenDirection.y, screenDirection.x) * Mathf.Rad2Deg;
            int index = Mathf.RoundToInt(degrees / 45f) % DirectionCount;
            return index < 0 ? index + DirectionCount : index;
        }

        /// <summary>자리 법선 normal이 카메라 쪽 방향 toCamera에서 maxDegrees 안으로 벌어졌는지. 그보다 벌어진 가장자리 자리와 뒤쪽 자리는 false.</summary>
        public static bool FacesCamera(Vector3 normal, Vector3 toCamera, float maxDegrees)
        {
            if (normal.sqrMagnitude < 1e-12f || toCamera.sqrMagnitude < 1e-12f) return false;
            return Vector3.Angle(normal, toCamera) <= maxDegrees;
        }

        /// <summary>화면 좌표 pixel을 한 변이 cellPixels인 격자에서 그 좌표가 든 칸의 한가운데로 맞춘다.</summary>
        public static float SnapToCellCenter(float pixel, float cellPixels)
        {
            if (cellPixels <= 0f) return pixel;
            return (Mathf.Floor(pixel / cellPixels) + 0.5f) * cellPixels;
        }
    }
}
