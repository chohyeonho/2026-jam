// 정리가 끝난 순간 공이 스스로 돌아 꼬리 쪽을 화면에 보이는 셈. 순수 함수뿐이고 도는 것은 ClearTurn이 한다.
// 꼬리가 카메라를 똑바로 찌르면 길이가 안 보이므로, 카메라 쪽에서 옆으로 sideDegrees만큼 비낀 방향을 꼬리의 목표로 삼는다.
// 비끼는 쪽은 지금 꼬리가 있는 쪽(화면의 왼쪽이나 오른쪽)이라 가장 짧은 길로 돈다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class ClearTurnLogic
    {
        /// <summary>다 돈 뒤 꼬리가 향할 월드 방향(단위 벡터): 카메라 쪽 toCamera에서 화면의 위 viewUp을 축으로 sideDegrees(도)만큼 옆으로 비낀 방향.
        /// 지금 꼬리 tailWorld가 있는 쪽으로 비끼고, 꼬리가 딱 가운데(정면이나 정반대)면 한쪽으로 정한다.</summary>
        public static Vector3 TailGoal(Vector3 tailWorld, Vector3 toCamera, Vector3 viewUp, float sideDegrees)
        {
            Vector3 front = toCamera.sqrMagnitude > 1e-12f ? toCamera.normalized : Vector3.back;
            Vector3 up = UpOf(front, viewUp);
            Vector3 side = Vector3.Cross(up, front);
            float sign = Vector3.Dot(tailWorld, side) < -1e-4f ? -1f : 1f;
            return (Quaternion.AngleAxis(sign * Mathf.Clamp(sideDegrees, 0f, 89f), up) * front).normalized;
        }

        /// <summary>다 돈 뒤의 공 회전: 처음 회전 start에서 꼬리 tailWorld(처음 회전일 때의 월드 방향)가 TailGoal로 가는 가장 짧은 돌림을 더한 것.
        /// 꼬리가 이미 그 방향이면 start 그대로다.</summary>
        public static Quaternion Target(Quaternion start, Vector3 tailWorld, Vector3 toCamera, Vector3 viewUp, float sideDegrees)
        {
            if (tailWorld.sqrMagnitude < 1e-12f) return start;
            Vector3 tail = tailWorld.normalized;
            Vector3 goal = TailGoal(tail, toCamera, viewUp, sideDegrees);
            float angle = Vector3.Angle(tail, goal);
            if (angle < 1e-3f) return start;
            // 정반대면 돌림 축이 정해지지 않으니 화면의 위를 축으로 반 바퀴 돈다.
            Quaternion turn = angle > 179.9f
                ? Quaternion.AngleAxis(180f, UpOf(goal, viewUp))
                : Quaternion.FromToRotation(tail, goal);
            return turn * start;
        }

        /// <summary>도는 도중의 회전. t는 0~1(처음과 끝이 부드럽게 SmoothStep으로 편다). enabled가 꺼져 있으면 돌지 않고 start 그대로다.</summary>
        public static Quaternion At(Quaternion start, Quaternion target, float t, bool enabled)
        {
            if (!enabled) return start;
            return Quaternion.Slerp(start, target, Smooth(t));
        }

        /// <summary>지난 시간 elapsed(초)를 도는 시간 seconds(초)로 나눈 0~1. seconds가 0 이하면 바로 1이다.</summary>
        public static float Progress(float elapsed, float seconds)
        {
            if (seconds <= 1e-5f) return 1f;
            return Mathf.Clamp01(elapsed / seconds);
        }

        /// <summary>0~1을 처음과 끝이 느린 0~1로 편다.</summary>
        public static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // front와 직각인 화면의 위. viewUp이 front와 나란하면 다른 축에서 고른다.
        static Vector3 UpOf(Vector3 front, Vector3 viewUp)
        {
            Vector3 up = Vector3.ProjectOnPlane(viewUp, front);
            if (up.sqrMagnitude < 1e-8f) up = Vector3.ProjectOnPlane(Vector3.up, front);
            if (up.sqrMagnitude < 1e-8f) up = Vector3.ProjectOnPlane(Vector3.right, front);
            return up.normalized;
        }
    }
}
