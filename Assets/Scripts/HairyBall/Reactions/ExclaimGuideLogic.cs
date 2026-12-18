// 느낌표가 안내하는 길의 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 길(Path)은 봇 대본 '꼬리에서 먼 곳부터 띠로'의 획 차례다: 꼬리 자리에서 먼 띠부터 띠마다 한 바퀴, 획마다 꼬리 쪽으로 긋는다.
// 획의 시작과 끝은 공의 자기 좌표(로컬 단위 벡터)라 공을 돌려도 겉에 붙어 있다. 봇 시험(TailGatherTests, ExclaimGuideTests)과 게임(SpikeExclaim)이 이 함수를 같이 쓴다.
// 판정(Matches)은 안내 획과 플레이어 빗질의 시작과 끝을 받아 맞았는지 본다. Feed는 끌기 한 번의 자리들을 차례로 받아, 맞는 순간 true를 낸다.
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>안내하는 획 하나. 시작과 끝은 공 로컬 단위 벡터다.</summary>
    public struct GuideStroke
    {
        public Vector3 from;
        public Vector3 to;

        public GuideStroke(Vector3 from, Vector3 to)
        {
            this.from = from;
            this.to = to;
        }

        /// <summary>획의 길이(공 겉의 각도, 도).</summary>
        public float LengthDegrees => Vector3.Angle(from, to);
        /// <summary>시작 자리에서 긋는 방향(시작 자리의 겉면 위 단위 벡터).</summary>
        public Vector3 Direction => Vector3.ProjectOnPlane(to - from, from).normalized;
    }

    /// <summary>끌기 한 번을 지켜보는 상태. anchor는 이 끌기에서 안내 획의 시작 자리에 가장 가까웠던 자리다.</summary>
    public struct GuideFollow
    {
        public bool anchored;
        public Vector3 anchor;
    }

    public static class ExclaimGuideLogic
    {
        /// <summary>획 하나가 띠 가운데에서 앞뒤로 뻗는 각도(도). 획 길이는 이 값의 두 배다.</summary>
        public const float HalfDegrees = 15f;
        /// <summary>획이 꼬리 자리와 그 정반대 자리에 이 각도(도)보다 가까이 가지 않는다.</summary>
        public const float EdgeDegrees = 2f;

        /// <summary>꼬리 자리 tail에서 각거리 theta(도), 꼬리 둘레 방위 phi(도)인 공 위의 점.</summary>
        public static Vector3 OnBall(Vector3 tail, float theta, float phi)
        {
            Vector3 side = Vector3.Cross(tail, Vector3.up);
            if (side.sqrMagnitude < 1e-8f) side = Vector3.Cross(tail, Vector3.right);
            side.Normalize();
            Vector3 other = Vector3.Cross(tail, side).normalized;
            float t = theta * Mathf.Deg2Rad, p = phi * Mathf.Deg2Rad;
            return (tail * Mathf.Cos(t) + (side * Mathf.Cos(p) + other * Mathf.Sin(p)) * Mathf.Sin(t)).normalized;
        }

        /// <summary>방위 phi에서, 꼬리에서 theta + half인 곳에서 theta - half인 곳까지 꼬리 쪽으로 긋는 획.</summary>
        public static GuideStroke StrokeAt(Vector3 tail, float theta, float phi, float half = HalfDegrees)
        {
            return new GuideStroke(
                OnBall(tail, Mathf.Clamp(theta + half, EdgeDegrees, 180f - EdgeDegrees), phi),
                OnBall(tail, Mathf.Clamp(theta - half, EdgeDegrees, 180f - EdgeDegrees), phi));
        }

        /// <summary>길: 꼬리에서 먼 띠부터 띠를 한 바퀴씩. 띠 사이 간격과 띠 안의 획 사이 간격은 붓 반지름(brushRadius, 라디안)이다.
        /// pass가 홀수면 띠 안에서 반 칸 비켜 놓는다(봇이 두 바퀴째에 쓰는 자리).</summary>
        public static List<GuideStroke> Path(Vector3 tail, float brushRadius, float half = HalfDegrees, int pass = 0)
        {
            var path = new List<GuideStroke>();
            if (tail.sqrMagnitude < 1e-12f) return path;
            tail = tail.normalized;
            float bandStep = Mathf.Max(brushRadius * Mathf.Rad2Deg, 1f);
            for (float theta = 180f - bandStep; theta > bandStep * 0.5f; theta -= bandStep)
            {
                int around = Mathf.Max(1, Mathf.CeilToInt(360f * Mathf.Sin(theta * Mathf.Deg2Rad) / bandStep));
                for (int k = 0; k < around; k++)
                    path.Add(StrokeAt(tail, theta, 360f * (k + (pass % 2) * 0.5f) / around, half));
            }
            return path;
        }

        /// <summary>from에서 겉면 위 방향 direction으로 degrees만큼 간 공 위의 점. 화면에 보이는 것(시작 자리, 방향, 길이)으로 획의 끝을 낸다.</summary>
        public static Vector3 End(Vector3 from, Vector3 direction, float degrees)
        {
            Vector3 axis = Vector3.Cross(from, direction);
            if (axis.sqrMagnitude < 1e-12f) return from.normalized;
            return (Quaternion.AngleAxis(degrees, axis.normalized) * from).normalized;
        }

        /// <summary>플레이어의 빗질(strokeFrom에서 strokeTo)이 안내 획에 맞는지.
        /// 시작 자리가 안내 시작에서 startDegrees(공 겉 각도) 안이고, 긋는 방향이 안내 방향과 angleDegrees 안이고, 길이가 안내 길이의 lengthShare 이상이어야 한다. 더 길게 긋는 것은 맞는 것으로 본다.</summary>
        public static bool Matches(Vector3 guideFrom, Vector3 guideTo, Vector3 strokeFrom, Vector3 strokeTo, float startDegrees, float angleDegrees, float lengthShare)
        {
            if (guideFrom.sqrMagnitude < 1e-12f || guideTo.sqrMagnitude < 1e-12f || strokeFrom.sqrMagnitude < 1e-12f || strokeTo.sqrMagnitude < 1e-12f) return false;
            if (Vector3.Angle(guideFrom, strokeFrom) > startDegrees) return false;
            float need = Vector3.Angle(guideFrom, guideTo) * Mathf.Max(0f, lengthShare);
            if (Vector3.Angle(strokeFrom, strokeTo) < need) return false;
            Vector3 want = Vector3.ProjectOnPlane(guideTo - guideFrom, guideFrom);
            Vector3 did = Vector3.ProjectOnPlane(strokeTo - strokeFrom, strokeFrom);
            if (want.sqrMagnitude < 1e-12f || did.sqrMagnitude < 1e-12f) return false;
            return Vector3.Angle(want, did) <= angleDegrees;
        }

        /// <summary>끌기의 자리 하나를 받는다. combing이 false면(손을 뗐으면) 상태를 비운다.
        /// 끌기가 안내 시작 자리 곁(startDegrees 안)을 지나면 그 가운데 가장 가까웠던 자리를 빗질의 시작으로 삼고, 거기서 지금 자리까지가 안내에 맞는 순간 true를 내고 상태를 비운다.
        /// 시작 자리 곁을 스치기만 하거나, 다른 쪽으로 긋거나, 짧게 그으면 true가 나오지 않는다.</summary>
        public static bool Feed(ref GuideFollow follow, GuideStroke guide, bool combing, Vector3 point, float startDegrees, float angleDegrees, float lengthShare)
        {
            if (!combing || point.sqrMagnitude < 1e-12f)
            {
                follow.anchored = false;
                return false;
            }
            float near = Vector3.Angle(point, guide.from);
            if (near <= startDegrees && (!follow.anchored || near < Vector3.Angle(follow.anchor, guide.from)))
            {
                follow.anchored = true;
                follow.anchor = point;
            }
            if (!follow.anchored) return false;
            if (!Matches(guide.from, guide.to, follow.anchor, point, startDegrees, angleDegrees, lengthShare)) return false;
            follow.anchored = false;
            return true;
        }
    }
}
