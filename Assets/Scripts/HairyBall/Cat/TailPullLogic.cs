// 꼬리 당기기의 셈. 순수 함수와 상태 하나만 둔다(편집기 없이 확인한다). 자리는 모두 화면 좌표(픽셀)다.
// 정리가 끝난 뒤(달성도 100%) 왼쪽 끌기는 빗기가 아니라 꼬리 당기기다: 화면에 보이는 꼬리 둘레를 잡고 꼬리가 뻗은 쪽으로 끌면 당긴 양(0~1)이 늘고,
// 1에 닿으면 꼬리가 뽑힌다(한 번만). 그 전에 놓으면 당긴 양이 0으로 되돌아간다. 입력과 그림은 TailPullLayer가 맡는다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class TailPullLogic
    {
        /// <summary>꼬리 뿌리와 끝이 화면에서 이 픽셀보다 가까우면(꼬리가 카메라를 똑바로 보거나 등지면) 당길 방향이 없어 잡히지 않는다.</summary>
        public const float MinLinePixels = 2f;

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

        /// <summary>당긴 양 0~1. 잡은 점 grab에서 지금 포인터 pointer까지 끈 것 가운데 꼬리 방향 direction(단위 벡터) 성분만 세고, fullDistance 픽셀을 끌면 1이다.
        /// 직각으로 끈 것은 세지 않고, 반대로 끌면 0이다.</summary>
        public static float Pulled(Vector2 grab, Vector2 pointer, Vector2 direction, float fullDistance)
        {
            if (fullDistance <= 0f || direction.sqrMagnitude < 1e-8f) return 0f;
            return Mathf.Clamp01(Vector2.Dot(pointer - grab, direction.normalized) / fullDistance);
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

        /// <summary>당긴 양 pulled(0~1)에서의 꼬리 길이 배율. 0이면 1, 1이면 stretch(1보다 작으면 1로 본다).</summary>
        public static float Stretch(float pulled, float stretch) => 1f + (Mathf.Max(stretch, 1f) - 1f) * Mathf.Clamp01(pulled);
    }

    /// <summary>꼬리 당기기의 상태. Enabled는 정리가 끝난 뒤에만 켠다(끄면 잡히지 않는다). Begin으로 잡고 Drag로 끌고 End로 놓는다.</summary>
    public class TailPullState
    {
        Vector2 grab;
        Vector2 direction;

        /// <summary>당기기가 켜져 있는지. 정리가 끝나기 전에는 꺼 둔다.</summary>
        public bool Enabled { get; set; }
        /// <summary>지금 꼬리를 잡고 있는지.</summary>
        public bool Grabbing { get; private set; }
        /// <summary>당긴 양 0~1.</summary>
        public float Pulled { get; private set; }
        /// <summary>꼬리가 뽑혔는지. 한 번 뽑히면 그대로다.</summary>
        public bool IsOut { get; private set; }

        /// <summary>포인터를 누른 때. 잡을 수 있는 자리(TailPullLogic.CanGrab)면 잡고 true를 돌려준다. 꺼져 있거나 이미 뽑혔으면 잡히지 않는다.</summary>
        public bool Begin(Vector2 pointer, Vector2 root, Vector2 tip, float reach, bool rootFacing, Vector2 ballCenter, float ballRadius)
        {
            if (!Enabled || IsOut) return false;
            if (!TailPullLogic.CanGrab(pointer, root, tip, reach, rootFacing, ballCenter, ballRadius)) return false;
            Grabbing = true;
            // 이미 조금 당겨진 채(되돌아가는 중) 다시 잡으면 그 양에서 이어지게 잡은 점을 뒤로 물린다. 방향은 잡은 때의 꼬리 방향으로 굳힌다.
            direction = (tip - root).normalized;
            grab = pointer;
            grabOffset = Pulled;
            return true;
        }

        float grabOffset;

        /// <summary>잡은 채 끄는 때. 당긴 양을 다시 세고, 이번에 처음 1에 닿아 뽑혔으면 true를 한 번 돌려준다.</summary>
        public bool Drag(Vector2 pointer, float fullDistance)
        {
            if (!Grabbing || IsOut) return false;
            Pulled = Mathf.Clamp01(grabOffset + TailPullLogic.Pulled(grab, pointer, direction, fullDistance));
            if (Pulled < 1f) return false;
            IsOut = true;
            Grabbing = false;
            return true;
        }

        /// <summary>포인터를 놓은 때.</summary>
        public void End() => Grabbing = false;

        /// <summary>시간이 흐른 만큼: 잡고 있지 않고 아직 안 뽑혔으면 당긴 양이 0으로 되돌아간다.</summary>
        public void Tick(float deltaSeconds, float returnSeconds)
        {
            if (Grabbing || IsOut) return;
            Pulled = TailPullLogic.Return(Pulled, deltaSeconds, returnSeconds);
        }

        /// <summary>처음으로 되돌린다.</summary>
        public void Reset()
        {
            Grabbing = false;
            IsOut = false;
            Pulled = 0f;
            grabOffset = 0f;
        }
    }
}
