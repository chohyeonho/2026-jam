// 꼬리 당기기 셈(TailPullLogic, TailPullState)의 확인. 편집기 화면 없이 돈다.
// 부르는 줄: unity-test <worktree> EditMode TailPullLogicTests TestName
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailPullLogicTests
{
    // 꼬리는 화면에서 뿌리 (100, 100)에서 끝 (200, 100)으로 오른쪽으로 뻗어 있다. 잡히는 범위는 20픽셀, 끝까지 뽑는 거리는 100픽셀이다.
    static readonly Vector2 Root = new Vector2(100f, 100f);
    static readonly Vector2 Tip = new Vector2(200f, 100f);
    static readonly Vector2 BallCenter = new Vector2(40f, 100f);
    const float BallRadius = 60f;
    const float Reach = 20f;
    const float Full = 100f;

    static TailPullState Cleared()
    {
        return new TailPullState { Enabled = true };
    }

    static bool Begin(TailPullState state, Vector2 pointer, bool rootFacing = true)
    {
        return state.Begin(pointer, Root, Tip, Reach, rootFacing, BallCenter, BallRadius);
    }

    // 카메라는 (0, 0, -10)에서 +z를 본다. 꼬리 뿌리는 공(원점, 반지름 1)의 카메라 쪽 겉 (0, 0, -1)이다. 포인터가 화면에서 x, y만큼 치우친 광선을 쏜다.
    static bool TipFor(float x, float y, out Vector3 tip)
    {
        var eye = new Vector3(0f, 0f, -10f);
        var root = new Vector3(0f, 0f, -1f);
        return TailPullLogic.TipOnPlane(eye, new Vector3(x, y, 9f) - Vector3.zero, root, Vector3.forward, Vector3.zero, 1f, 0.05f, out tip);
    }

    [Test]
    public void PointerLeft_TipIsLeft()
    {
        var root = new Vector3(0f, 0f, -1f);
        Assert.IsTrue(TipFor(-3f, 0f, out Vector3 left));
        Assert.Less(left.x, root.x - 1f);
        Assert.AreEqual(root.y, left.y, 1e-4f);
        Assert.IsTrue(TipFor(3f, 0f, out Vector3 right));
        Assert.Greater(right.x, root.x + 1f);
        Assert.IsTrue(TipFor(0f, 3f, out Vector3 up));
        Assert.Greater(up.y, root.y + 1f);
        Assert.AreEqual(root.x, up.x, 1e-4f);
        // 끝점은 뿌리를 지나고 카메라를 바라보는 평면 위에 있고, 광선 위에 있다(화면에서 포인터 자리다).
        Assert.AreEqual(root.z, left.z, 1e-4f);
        Assert.AreEqual(-3f, left.x, 1e-4f);
    }

    [Test]
    public void PointerOnRoot_TipIsRoot_AndParallelRayFails()
    {
        Assert.IsTrue(TipFor(0f, 0f, out Vector3 tip));
        // 공 겉에 닿는 광선이라 겉보다 조금 앞으로 당겨지지만 같은 광선 위다.
        Assert.AreEqual(0f, tip.x, 1e-4f);
        Assert.AreEqual(0f, tip.y, 1e-4f);
        Assert.LessOrEqual(tip.z, -1f);
        Assert.IsFalse(TailPullLogic.TipOnPlane(new Vector3(0f, 0f, -10f), Vector3.right, new Vector3(0f, 0f, -1f), Vector3.forward, Vector3.zero, 1f, 0.05f, out Vector3 _));
    }

    [Test]
    public void TipBehindBall_ComesInFrontOfBall()
    {
        // 뿌리가 공의 옆(실루엣)에 있으면 평면이 공 가운데를 지난다. 포인터가 공 위면 끝점은 공 속이 아니라 공 겉 앞이다.
        var eye = new Vector3(0f, 0f, -10f);
        var root = new Vector3(1f, 0f, 0f);
        Assert.IsTrue(TailPullLogic.TipOnPlane(eye, Vector3.forward, root, Vector3.forward, Vector3.zero, 1f, 0.05f, out Vector3 tip));
        Assert.AreEqual(-1.05f, tip.z, 1e-4f);
        Assert.AreEqual(0f, tip.x, 1e-4f);
    }

    [Test]
    public void Curve_StartsAtRootAlongNormal_EndsAtTip()
    {
        var root = new Vector3(0f, 0f, -1f);
        var tip = new Vector3(-3f, 0f, -1f);
        var points = new Vector3[9];
        TailPullLogic.Curve(root, Vector3.back, tip, points);
        Assert.AreEqual(0f, (points[0] - root).magnitude, 1e-5f);
        Assert.AreEqual(0f, (points[8] - tip).magnitude, 1e-5f);
        // 뿌리 가까이는 법선(-z) 쪽으로 나온다.
        Assert.Less(points[1].z, root.z);
        // 끝으로 갈수록 왼쪽으로 간다.
        for (int i = 1; i < points.Length; i++) Assert.Less(points[i].x, points[i - 1].x);
    }

    [Test]
    public void DragAwayFromRoot_PullGrows_AnyDirection()
    {
        TailPullState state = Cleared();
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        state.Drag(new Vector2(170f, 100f), Full);
        float a = state.Pulled;
        state.Drag(new Vector2(200f, 100f), Full);
        float b = state.Pulled;
        Assert.AreEqual(0.2f, a, 1e-4f);
        Assert.AreEqual(0.5f, b, 1e-4f);
        // 꼬리가 뻗은 쪽이 아니어도(위로, 왼쪽으로) 뿌리에서 멀어진 만큼 센다.
        state.Drag(new Vector2(100f, 200f), Full);
        Assert.AreEqual(0.5f, state.Pulled, 1e-4f);
        state.Drag(new Vector2(0f, 100f), Full);
        Assert.AreEqual(0.5f, state.Pulled, 1e-4f);
    }

    [Test]
    public void DragTowardRoot_PullIsZero()
    {
        TailPullState state = Cleared();
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        state.Drag(new Vector2(110f, 100f), Full);
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        Assert.AreEqual(0f, TailPullLogic.Pulled(Root, 50f, new Vector2(110f, 100f), Full), 1e-4f);
    }

    [Test]
    public void PastThreshold_PulledOutOnce()
    {
        TailPullState state = Cleared();
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        Assert.IsFalse(state.Drag(new Vector2(240f, 100f), Full));
        Assert.IsFalse(state.IsOut);
        Assert.IsTrue(state.Drag(new Vector2(260f, 100f), Full));
        Assert.IsTrue(state.IsOut);
        // 더 끌어도, 다시 잡으려 해도 두 번 뽑히지 않는다.
        Assert.IsFalse(state.Drag(new Vector2(300f, 100f), Full));
        Assert.IsFalse(Begin(state, new Vector2(150f, 100f)));
        Assert.IsFalse(state.Drag(new Vector2(400f, 100f), Full));
        // 뽑힌 뒤에는 시간이 흘러도 되돌아가지 않는다.
        state.Tick(1f, 0.25f);
        Assert.AreEqual(1f, state.Pulled, 1e-4f);
        Assert.AreEqual(1f, state.Follow, 1e-4f);
        Assert.IsTrue(state.IsOut);
    }

    [Test]
    public void Release_ReturnsToZero()
    {
        TailPullState state = Cleared();
        Assert.AreEqual(0f, state.Follow, 1e-4f);
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        Assert.AreEqual(1f, state.Follow, 1e-4f);
        state.Drag(new Vector2(200f, 100f), Full);
        Assert.AreEqual(0.5f, state.Pulled, 1e-4f);
        // 잡고 있는 동안에는 시간이 흘러도 그대로다.
        state.Tick(1f, 0.25f);
        Assert.AreEqual(0.5f, state.Pulled, 1e-4f);
        Assert.AreEqual(1f, state.Follow, 1e-4f);
        state.End();
        state.Tick(0.05f, 0.25f);
        Assert.AreEqual(0.3f, state.Pulled, 1e-4f);
        // 따라가는 몫은 부드럽게(SmoothDamp, 0.12초쯤) 줄어든다: 곧바로 0이 되지 않고, 조금 뒤에는 0이다.
        Assert.Less(state.Follow, 1f);
        Assert.Greater(state.Follow, 0.5f);
        float before = state.Follow;
        state.Tick(0.05f, 0.25f);
        Assert.Less(state.Follow, before);
        for (int i = 0; i < 20; i++) state.Tick(0.05f, 0.25f);
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        Assert.AreEqual(0f, state.Follow, 1e-6f);
        Assert.IsFalse(state.IsOut);
    }

    [Test]
    public void PullOnPlane_CountsFromGrabPoint_AnyDirection()
    {
        // 누른 순간 만든 평면(뿌리 (0, 0, -1)을 지나고 카메라 화면과 평행) 위에서, 누른 순간의 교점에서 지금 교점까지의 길이로 센다.
        var eye = new Vector3(0f, 0f, -10f);
        var root = new Vector3(0f, 0f, -1f);
        Assert.IsTrue(TailPullLogic.RayOnPlane(eye, new Vector3(0f, 1f, 9f), root, Vector3.forward, out Vector3 grab));
        Assert.AreEqual(0f, (grab - new Vector3(0f, 1f, -1f)).magnitude, 1e-4f);
        // 포인터가 공 위에 있어도 재는 점은 평면 위다(공 겉으로 당기지 않는다).
        Assert.IsTrue(TailPullLogic.RayOnPlane(eye, new Vector3(-2f, 1f, 9f), root, Vector3.forward, out Vector3 left));
        Assert.AreEqual(-1f, left.z, 1e-4f);
        Assert.AreEqual(0.5f, TailPullLogic.PulledOnPlane(grab, left, 4f), 1e-4f);
        Assert.IsTrue(TailPullLogic.RayOnPlane(eye, new Vector3(0f, -1f, 9f), root, Vector3.forward, out Vector3 down));
        Assert.AreEqual(0.5f, TailPullLogic.PulledOnPlane(grab, down, 4f), 1e-4f);
        Assert.AreEqual(0f, TailPullLogic.PulledOnPlane(grab, grab, 4f), 1e-6f);
        Assert.AreEqual(1f, TailPullLogic.PulledOnPlane(grab, grab + Vector3.right * 9f, 4f), 1e-6f);
        // 평면과 나란한 광선은 만나지 않는다(부르는 쪽이 마지막 값을 쥔다).
        Assert.IsFalse(TailPullLogic.RayOnPlane(eye, Vector3.up, root, Vector3.forward, out Vector3 _));
    }

    [Test]
    public void PullFromRoot_TowardRootIsZero_AwayGrows_AnyDirection()
    {
        // 드래그 평면(뿌리 (0, 0, -1)을 지나고 카메라 화면과 평행) 위에서, 꼬리 끝이 뿌리에서 쉬는 길이(1)보다 멀어진 거리로 센다. 4만큼 더 멀어지면 다 뽑힌다.
        var root = new Vector3(0f, 0f, -1f);
        const float rest = 1f;
        const float full = 4f;
        // 뿌리 쪽으로(쉬는 길이 안쪽으로) 끌면 0이다. 뿌리 위여도 0이다.
        Assert.AreEqual(0f, TailPullLogic.PulledFromRoot(root, new Vector3(0f, 0.5f, -1f), rest, full), 1e-6f);
        Assert.AreEqual(0f, TailPullLogic.PulledFromRoot(root, root, rest, full), 1e-6f);
        Assert.AreEqual(0f, TailPullLogic.PulledFromRoot(root, new Vector3(-1f, 0f, -1f), rest, full), 1e-6f);
        // 옆으로든 아래로든 뿌리에서 멀어지면 는다.
        Assert.AreEqual(0.25f, TailPullLogic.PulledFromRoot(root, new Vector3(2f, 0f, -1f), rest, full), 1e-5f);
        Assert.AreEqual(0.5f, TailPullLogic.PulledFromRoot(root, new Vector3(3f, 0f, -1f), rest, full), 1e-5f);
        Assert.AreEqual(0.5f, TailPullLogic.PulledFromRoot(root, new Vector3(0f, -3f, -1f), rest, full), 1e-5f);
        Assert.AreEqual(0.5f, TailPullLogic.PulledFromRoot(root, new Vector3(-3f, 0f, -1f), rest, full), 1e-5f);
        // 문턱을 넘으면 1이고, 그 값으로 한 번 뽑힌다.
        Assert.AreEqual(1f, TailPullLogic.PulledFromRoot(root, new Vector3(6f, 0f, -1f), rest, full), 1e-6f);
        TailPullState state = Cleared();
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        Assert.IsFalse(state.DragPulled(TailPullLogic.PulledFromRoot(root, new Vector3(0f, 0.5f, -1f), rest, full)));
        Assert.AreEqual(0f, state.Pulled, 1e-6f);
        Assert.IsFalse(state.DragPulled(TailPullLogic.PulledFromRoot(root, new Vector3(3f, 0f, -1f), rest, full)));
        Assert.AreEqual(0.5f, state.Pulled, 1e-5f);
        Assert.IsTrue(state.DragPulled(TailPullLogic.PulledFromRoot(root, new Vector3(0f, 5f, -1f), rest, full)));
        Assert.IsTrue(state.IsOut);
        Assert.AreEqual(0f, TailPullLogic.PulledFromRoot(root, new Vector3(6f, 0f, -1f), rest, 0f), 1e-6f);
    }

    [Test]
    public void DragPulled_PopsOnceAtOne()
    {
        TailPullState state = Cleared();
        Assert.IsFalse(state.DragPulled(1f));
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        Assert.IsFalse(state.DragPulled(0.6f));
        Assert.AreEqual(0.6f, state.Pulled, 1e-6f);
        Assert.IsTrue(state.DragPulled(1.2f));
        Assert.IsTrue(state.IsOut);
        Assert.IsFalse(state.DragPulled(1f));
    }

    [Test]
    public void StartOutsideReach_NotGrabbed()
    {
        TailPullState state = Cleared();
        Assert.IsFalse(Begin(state, new Vector2(150f, 140f)));
        Assert.IsFalse(state.Grabbing);
        Assert.IsFalse(state.Drag(new Vector2(400f, 140f), Full));
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        Assert.AreEqual(0f, state.Follow, 1e-4f);
        // 꼬리 뿌리가 공 뒤쪽이면 공의 화면 원 안은 가려진 곳이라 잡히지 않는다. 원 밖으로 삐져나온 데는 잡힌다.
        Assert.IsFalse(Begin(state, new Vector2(98f, 100f), false));
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f), false));
    }

    [Test]
    public void BeforeClear_Disabled()
    {
        var state = new TailPullState();
        Assert.IsFalse(state.Enabled);
        Assert.IsFalse(Begin(state, new Vector2(150f, 100f)));
        Assert.IsFalse(state.Grabbing);
        Assert.AreEqual(0f, state.Follow, 1e-4f);
    }
}
