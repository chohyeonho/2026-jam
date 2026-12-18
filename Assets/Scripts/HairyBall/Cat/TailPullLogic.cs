// 꼬리 당기기의 셈. 순수 함수와 상태 하나만 둔다(편집기 없이 확인한다). 화면 자리는 픽셀, 끝점과 곡선은 월드 좌표다.
// 정리가 끝난 뒤(달성도 100%) 왼쪽 끌기는 빗기가 아니라 꼬리 당기기다: 화면에 보이는 꼬리 둘레를 잡고 끌면 꼬리 끝이 포인터를 따라온다.
// 끝점은 마우스 광선이 '꼬리 뿌리를 지나고 카메라를 바라보는 평면'과 만나는 점이고(TipOnPlane), 꼬리는 뿌리에서 그 끝점까지 휘어 이어진다(Curve).
// 당긴 양(0~1)은 누른 순간 만든 그 평면 위에서 '꼬리 끝(지금 교점)이 뿌리에서, 잡은 순간의 거리보다 더 멀어진 거리'로 세고(PulledFromRoot. 뿌리 쪽으로 끌면 0이다), 1에 닿으면 꼬리가 뽑힌다(한 번만).
// 그 전에 놓으면 당긴 양과 따라가는 몫이 0으로 되돌아간다(따라가는 몫은 SmoothDamp로 부드럽게). 입력과 그림은 TailPullLayer가 맡는다.
using DG.Tweening;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class TailPullLogic
    {
        /// <summary>꼬리 뿌리와 끝이 화면에서 이 픽셀보다 가까우면(꼬리가 카메라를 똑바로 보거나 등지면) 잡을 선이 없어 잡히지 않는다.</summary>
        public const float MinLinePixels = 2f;
        /// <summary>당겨진 꼬리의 곡선에서, 뿌리에서 법선 쪽으로 나오는 길이(뿌리에서 끝점까지 거리의 몫).</summary>
        public const float CurveBend = 0.3f;
        /// <summary>놓은 뒤 꼬리 끝이 제자리로 되돌아가는 부드러운 시간(초, SmoothDamp의 smoothTime).</summary>
        public const float ReturnSmoothSeconds = 0.12f;
        /// <summary>꼬리가 퉁 하고 제자리로 돌아가는 탄성의 길이(초). 충분히 당겨 클리어된 순간과, 덜 당기고 놓은 때에 같이 쓴다.</summary>
        public const float SnapSeconds = 0.6f;
        /// <summary>그 탄성이 한 번 떠는 주기(초). 0.6초 동안 제자리를 지나쳤다가(당긴 거리의 25%쯤) 되돌아 떨며(6%, 1.6%) 멎는다.</summary>
        public const float SnapPeriodSeconds = 0.24f;
        /// <summary>그 탄성의 진폭(DOTween의 OutElastic amplitude).</summary>
        public const float SnapAmplitude = 1f;

        /// <summary>퉁 돌아가는 탄성에서, 시작한 뒤 흐른 몫 t(0~1)일 때 꼬리 끝이 당겨진 자리 쪽에 남은 몫. 1에서 시작해 0에서 멎고, 사이에 0 아래로(제자리를 지나쳐) 내려갔다가 떤다.
        /// DOTween의 Ease.OutElastic 그대로다(TailPullLayer가 돌리는 트윈과 같은 곡선).</summary>
        public static float SnapFollow(float t)
        {
            return DOVirtual.EasedValue(1f, 0f, Mathf.Clamp01(t), Ease.OutElastic, SnapAmplitude, SnapPeriodSeconds / SnapSeconds);
        }

        /// <summary>점 p에서 선분 a-b까지의 거리.</summary>
        public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float length2 = ab.sqrMagnitude;
            if (length2 < 1e-8f) return (p - a).magnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / length2);
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>포인터 pointer가 꼬리를 잡을 수 있는 자리인지. 꼬리 가운데 선(뿌리 root에서 끝 tip)에서 reach 픽셀 안이면 잡힌다.
        /// 꼬리 뿌리가 공 뒤쪽에 있으면(rootFacing이 거짓) 공의 화면 원(ballCenter, ballRadius) 안은 공에 가려진 곳이라 잡히지 않는다.</summary>
        public static bool CanGrab(Vector2 pointer, Vector2 root, Vector2 tip, float reach, bool rootFacing, Vector2 ballCenter, float ballRadius)
        {
            if ((tip - root).magnitude < MinLinePixels) return false;
            if (!rootFacing && (pointer - ballCenter).magnitude <= ballRadius) return false;
            return DistanceToSegment(pointer, root, tip) <= Mathf.Max(reach, 0f);
        }

        /// <summary>당긴 양 0~1. 화면에서 뿌리 root와 지금 포인터 pointer 사이의 거리가 잡은 때의 거리 grabDistance보다 fullDistance 픽셀 더 멀어지면 1이다.
        /// 어느 쪽으로 끌든 뿌리에서 멀어진 만큼 세고, 뿌리 쪽으로 끌면 0이다.</summary>
        public static float Pulled(Vector2 root, float grabDistance, Vector2 pointer, float fullDistance)
        {
            if (fullDistance <= 0f) return 0f;
            return Mathf.Clamp01(((pointer - root).magnitude - Mathf.Max(grabDistance, 0f)) / fullDistance);
        }

        /// <summary>꼬리 끝점(월드). 마우스 광선(rayOrigin, rayDirection)이 뿌리 root를 지나고 법선이 planeNormal(카메라가 보는 방향)인 평면과 만나는 점이다.
        /// 광선이 그 점보다 먼저 공(ballCenter, ballRadius)에 닿으면 끝점을 같은 광선 위에서 공 겉보다 clearance만큼 앞으로 당긴다(화면에서는 그대로 포인터 자리다).
        /// 광선이 평면과 나란하거나 평면이 광선 뒤에 있으면 false.</summary>
        public static bool TipOnPlane(Vector3 rayOrigin, Vector3 rayDirection, Vector3 root, Vector3 planeNormal, Vector3 ballCenter, float ballRadius, float clearance, out Vector3 tip)
        {
            tip = root;
            if (rayDirection.sqrMagnitude < 1e-12f || planeNormal.sqrMagnitude < 1e-12f) return false;
            Vector3 d = rayDirection.normalized;
            float along = Vector3.Dot(d, planeNormal);
            if (Mathf.Abs(along) < 1e-6f) return false;
            float t = Vector3.Dot(root - rayOrigin, planeNormal) / along;
            if (t <= 0f) return false;
            if (ballRadius > 0f)
            {
                // 광선과 공이 처음 만나는 거리.
                Vector3 oc = rayOrigin - ballCenter;
                float b = Vector3.Dot(oc, d);
                float c = oc.sqrMagnitude - ballRadius * ballRadius;
                float disc = b * b - c;
                if (disc > 0f)
                {
                    float hit = -b - Mathf.Sqrt(disc);
                    if (hit > 0f && hit - Mathf.Max(clearance, 0f) < t) t = Mathf.Max(hit - Mathf.Max(clearance, 0f), 0f);
                }
            }
            tip = rayOrigin + d * t;
            return true;
        }

        /// <summary>마우스 광선(rayOrigin, rayDirection)이 점 planePoint를 지나고 법선이 planeNormal인 평면과 만나는 점. 공은 보지 않는다(뽑힘을 재는 자리다).
        /// 광선이 평면과 나란하거나 평면이 광선 뒤에 있으면 false이고 point는 planePoint다.</summary>
        public static bool RayOnPlane(Vector3 rayOrigin, Vector3 rayDirection, Vector3 planePoint, Vector3 planeNormal, out Vector3 point)
        {
            return TipOnPlane(rayOrigin, rayDirection, planePoint, planeNormal, Vector3.zero, 0f, 0f, out point);
        }

        /// <summary>당긴 양 0~1. 드래그 평면 위에서 꼬리 끝 tip이 뿌리 root에서, 잡은 순간 포인터의 평면 위 점과 뿌리의 거리 grabDistance보다 fullDistance(월드)만큼 더 멀어지면 1이다.
        /// 어느 쪽으로든 잡은 자리보다 뿌리에서 멀어진 만큼 세고, 뿌리 쪽으로 끌면 0이다. 뽑힘과 당긴 양 숫자가 이 값 하나에서 나온다.</summary>
        public static float PulledFromRoot(Vector3 root, Vector3 tip, float grabDistance, float fullDistance)
        {
            if (fullDistance <= 0f) return 0f;
            return Mathf.Clamp01(Mathf.Max((tip - root).magnitude - Mathf.Max(grabDistance, 0f), 0f) / fullDistance);
        }

        /// <summary>포인터 pointer(화면 픽셀, 왼쪽 아래가 0)가 화면 가장자리 띠 안인지. 띠의 폭은 화면 screenSize의 짧은 변에 edgeShare를 곱한 픽셀이고, 네 변 모두에 있다.
        /// 화면 밖으로 나간 포인터도 띠 안으로 친다. edgeShare가 0 이하거나 화면 크기가 0이면 false.</summary>
        public static bool InEdgeBand(Vector2 pointer, Vector2 screenSize, float edgeShare)
        {
            if (edgeShare <= 0f || screenSize.x <= 0f || screenSize.y <= 0f) return false;
            float band = Mathf.Min(screenSize.x, screenSize.y) * edgeShare;
            return pointer.x <= band || pointer.y <= band || pointer.x >= screenSize.x - band || pointer.y >= screenSize.y - band;
        }

        /// <summary>바깥으로 끌어 화면 가장자리에 닿았는지. 포인터가 가장자리 띠 안이고(InEdgeBand), 지금 포인터와 뿌리의 화면 거리 nowDistance가 잡은 순간의 거리 grabDistance보다 크면(뿌리에서 멀어졌으면) 참이다.
        /// 뿌리 쪽으로 끌어 가장자리에 닿은 것(거리가 줄었거나 같음)은 치지 않는다. 쉬는 꼬리의 끝이 화면 가장자리 가까이 있어 문턱만큼 더 끌 자리가 없어도, 어디를 잡든 바깥으로 끌면 뽑히게 한다.</summary>
        public static bool AtEdgePullingAway(Vector2 pointer, Vector2 screenSize, float edgeShare, float grabDistance, float nowDistance)
        {
            return InEdgeBand(pointer, screenSize, edgeShare) && nowDistance > grabDistance;
        }

        /// <summary>가장자리까지 넣은 당긴 양. 바깥으로 끌어 가장자리에 닿았으면(atEdgePullingAway) 1, 아니면 pulled 그대로다. 뽑힘과 당긴 양 숫자가 이 값 하나에서 나온다.</summary>
        public static float PulledWithEdge(float pulled, bool atEdgePullingAway) => atEdgePullingAway ? 1f : pulled;

        /// <summary>놓은 뒤 따라가는 몫이 0으로 부드럽게 되돌아가는 한 걸음(SmoothDamp, ReturnSmoothSeconds). 거의 0이면 0으로 맞춘다.</summary>
        public static float ReturnSmooth(float follow, ref float velocity, float deltaSeconds)
        {
            if (deltaSeconds <= 0f) return follow;
            float next = Mathf.SmoothDamp(follow, 0f, ref velocity, ReturnSmoothSeconds, Mathf.Infinity, deltaSeconds);
            if (next < 0.002f)
            {
                next = 0f;
                velocity = 0f;
            }
            return next;
        }

        /// <summary>당겨진 꼬리의 가운데 선. 뿌리 root에서 법선 normal 쪽으로 나와 끝점 tip으로 휘는 2차 곡선을 points에 고르게(매개변수로) 놓는다.
        /// 첫 점은 root, 마지막 점은 tip이다. 꺾는 점은 root + normal * (CurveBend * 뿌리와 끝점 사이 거리)다.</summary>
        public static void Curve(Vector3 root, Vector3 normal, Vector3 tip, Vector3[] points)
        {
            if (points == null || points.Length == 0) return;
            Vector3 n = normal.sqrMagnitude > 1e-12f ? normal.normalized : Vector3.zero;
            Vector3 control = root + n * (CurveBend * (tip - root).magnitude);
            int last = points.Length - 1;
            for (int i = 0; i <= last; i++)
            {
                float t = last > 0 ? i / (float)last : 1f;
                float u = 1f - t;
                points[i] = u * u * root + 2f * u * t * control + t * t * tip;
            }
        }

        /// <summary>놓은 뒤 당긴 양이 0으로 되돌아가는 한 걸음. returnSeconds에 1에서 0까지 간다. 0 이하면 바로 0이다.</summary>
        public static float Return(float pulled, float deltaSeconds, float returnSeconds)
        {
            if (returnSeconds <= 0f) return 0f;
            return Mathf.Max(0f, pulled - Mathf.Max(deltaSeconds, 0f) / returnSeconds);
        }

        /// <summary>왼쪽 끌기가 털을 빗지 못하게 막을지. 정리가 끝나 당기기가 켜진 뒤(pullEnabled)에는 꼬리를 잡았든 아니든 막고, 그 전에는 막지 않는다.
        /// 꼬리를 잡고 있는 동안(grabbing)은 언제나 막는다.</summary>
        public static bool BlocksComb(bool pullEnabled, bool grabbing) => pullEnabled || grabbing;

        /// <summary>당긴 양 pulled(0~1)에서의 꼬리 길이 배율. 0이면 1, 1이면 stretch(1보다 작으면 1로 본다). 꼬리가 포인터를 따라가게 된 뒤로 당기기는 쓰지 않는다.</summary>
        public static float Stretch(float pulled, float stretch) => 1f + (Mathf.Max(stretch, 1f) - 1f) * Mathf.Clamp01(pulled);
    }

    /// <summary>꼬리 당기기의 상태. Enabled는 정리가 끝난 뒤에만 켠다(끄면 잡히지 않는다). Begin으로 잡고 Drag로 끌고 End로 놓는다.</summary>
    public class TailPullState
    {
        Vector2 root;
        float grabDistance;
        float followVelocity;
        float snapClock;

        /// <summary>꼬리가 퉁 하고 제자리로 돌아가는 중인지(충분히 당겨 클리어된 직후나, 덜 당기고 놓은 직후).</summary>
        public bool Snapping { get; private set; }
        /// <summary>참이면 돌아가는 탄성을 밖(TailPullLayer의 DOTween 트윈)이 SetFollow로 넣고, Tick은 따라가는 몫을 건드리지 않는다.</summary>
        public bool ExternalSnap { get; set; }

        /// <summary>당기기가 켜져 있는지. 정리가 끝나기 전에는 꺼 둔다.</summary>
        public bool Enabled { get; set; }
        /// <summary>지금 꼬리를 잡고 있는지.</summary>
        public bool Grabbing { get; private set; }
        /// <summary>당긴 양 0~1.</summary>
        public float Pulled { get; private set; }
        /// <summary>꼬리가 포인터 쪽 끝점을 따라가는 몫 0~1. 잡고 있는 동안과 뽑힌 뒤에는 1, 놓으면 0으로 되돌아간다.</summary>
        public float Follow { get; private set; }
        /// <summary>꼬리가 뽑혔는지. 한 번 뽑히면 그대로다.</summary>
        public bool IsOut { get; private set; }

        /// <summary>포인터를 누른 때. 잡을 수 있는 자리(TailPullLogic.CanGrab)면 잡고 true를 돌려준다. 꺼져 있거나 이미 뽑혔으면 잡히지 않는다.
        /// 당긴 양은 잡은 때의 뿌리와 포인터 사이 거리에서부터 센다(잡자마자 뽑히지 않는다).</summary>
        public bool Begin(Vector2 pointer, Vector2 root, Vector2 tip, float reach, bool rootFacing, Vector2 ballCenter, float ballRadius)
        {
            if (!Enabled || IsOut) return false;
            if (!TailPullLogic.CanGrab(pointer, root, tip, reach, rootFacing, ballCenter, ballRadius)) return false;
            Grabbing = true;
            this.root = root;
            grabDistance = (pointer - root).magnitude;
            Pulled = 0f;
            Follow = 1f;
            followVelocity = 0f;
            Snapping = false;
            return true;
        }

        /// <summary>잡은 채 끄는 때(뿌리의 화면 자리는 잡은 때 그대로). 당긴 양을 다시 세고, 이번에 처음 1에 닿아 뽑혔으면 true를 한 번 돌려준다.</summary>
        public bool Drag(Vector2 pointer, float fullDistance) => Drag(pointer, root, fullDistance);

        /// <summary>잡은 채 끄는 때. root는 지금 뿌리의 화면 자리다(공이 돌면 바뀐다).</summary>
        public bool Drag(Vector2 pointer, Vector2 root, float fullDistance)
        {
            if (!Grabbing || IsOut) return false;
            this.root = root;
            return DragPulled(TailPullLogic.Pulled(root, grabDistance, pointer, fullDistance));
        }

        /// <summary>잡은 채 끄는 때, 당긴 양을 밖에서 세어 넣는다(TailPullLogic.PulledFromRoot). 이번에 처음 1에 닿아 뽑혔으면 true를 한 번 돌려준다.</summary>
        public bool DragPulled(float pulled)
        {
            if (!Grabbing || IsOut) return false;
            Pulled = Mathf.Clamp01(pulled);
            if (Pulled < 1f) return false;
            // 충분히 당긴 순간이 클리어다. 꼬리는 뽑혀 나가지 않고, 놓은 고무줄처럼 제자리로 퉁 돌아간다.
            IsOut = true;
            StartSnap();
            Grabbing = false;
            return true;
        }

        /// <summary>포인터를 놓은 때.</summary>
        public void End()
        {
            if (!Grabbing) return;
            Grabbing = false;
            StartSnap();
        }

        void StartSnap()
        {
            snapClock = 0f;
            Snapping = Follow != 0f;
        }

        /// <summary>돌아가는 탄성의 값을 밖에서 넣는다(트윈이 부른다). 0 아래면 제자리를 지나친 것이다.</summary>
        public void SetFollow(float follow)
        {
            if (Snapping) Follow = follow;
        }

        /// <summary>돌아가는 탄성을 끝낸다: 꼬리는 제자리다.</summary>
        public void FinishSnap()
        {
            if (!Snapping) return;
            Snapping = false;
            Follow = 0f;
        }

        /// <summary>시간이 흐른 만큼: 잡고 있지 않고 아직 안 뽑혔으면 당긴 양과 따라가는 몫이 0으로 되돌아간다.</summary>
        public void Tick(float deltaSeconds, float returnSeconds)
        {
            if (Grabbing) return;
            if (!IsOut) Pulled = TailPullLogic.Return(Pulled, deltaSeconds, returnSeconds);
            if (!Snapping || ExternalSnap) return;
            snapClock += Mathf.Max(deltaSeconds, 0f);
            if (snapClock >= TailPullLogic.SnapSeconds) FinishSnap();
            else Follow = TailPullLogic.SnapFollow(snapClock / TailPullLogic.SnapSeconds);
        }

        /// <summary>처음으로 되돌린다.</summary>
        public void Reset()
        {
            Grabbing = false;
            IsOut = false;
            Pulled = 0f;
            Follow = 0f;
            Snapping = false;
            grabDistance = 0f;
        }
    }
}
