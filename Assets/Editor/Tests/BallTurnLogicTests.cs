// 공 돌리기 셈(BallTurnLogic)을 확인한다: 끄는 쪽으로 카메라 쪽 면이 따라오는지(오른쪽, 왼쪽, 위, 아래), 공이 어떻게 돌아가 있든 그런지,
// 위로만 또는 옆으로만 계속 끌어 한 바퀴를 넘겨도 막히지 않고 계속 도는지.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class BallTurnLogicTests
{
    const float Speed = 0.25f;

    // 씬 BallCatSandbox의 OrbitCamera는 yaw 0, pitch 8이다: 카메라는 -z 쪽에서 +z를 조금 내려다본다.
    static readonly Quaternion View = Quaternion.Euler(8f, 0f, 0f);
    static readonly Vector3 ScreenRight = View * Vector3.right;
    static readonly Vector3 ScreenUp = View * Vector3.up;
    // 카메라에 가장 가까운 공 겉의 점(공 중심에서 본 세계 방향).
    static readonly Vector3 Front = -(View * Vector3.forward);

    // 끌기 전에 카메라 쪽에 있던 공 겉의 점이 끌기 뒤에 가 있는 곳(세계 방향).
    static Vector3 FrontAfterDrag(Quaternion before, Vector2 pixels)
    {
        Quaternion after = BallTurnLogic.Drag(before, pixels, Speed, View);
        return after * Quaternion.Inverse(before) * Front;
    }

    // 처음 모습에서 끌기를 차례로 한 뒤의 돌림.
    static Quaternion Turned(params Vector2[] drags)
    {
        Quaternion rotation = Quaternion.identity;
        foreach (Vector2 drag in drags) rotation = BallTurnLogic.Drag(rotation, drag, Speed, View);
        return rotation;
    }

    // 돌려 둔 모습들: 처음, 좌우 90도, 좌우 180도, 위로 120도, 아래로 100도, 좌우와 위아래를 섞은 것 둘.
    static Quaternion[] Poses() => new[]
    {
        Quaternion.identity,
        Turned(new Vector2(360f, 0f)),
        Turned(new Vector2(720f, 0f)),
        Turned(new Vector2(0f, 480f)),
        Turned(new Vector2(0f, -400f)),
        Turned(new Vector2(360f, 0f), new Vector2(0f, 480f), new Vector2(-200f, 0f)),
        Turned(new Vector2(-500f, 300f), new Vector2(150f, 620f), new Vector2(75f, -35f)),
    };

    [Test]
    public void NoDrag_KeepsTheStartLook()
    {
        Assert.That(Quaternion.Angle(BallTurnLogic.Drag(Quaternion.identity, Vector2.zero, Speed, View), Quaternion.identity), Is.LessThan(1e-3f));
        Assert.That(Quaternion.Angle(BallTurnLogic.Rotation(0f, 0f), Quaternion.identity), Is.LessThan(1e-3f));
    }

    [Test]
    public void DragRight_MovesTheVisibleFrontRight_DragLeft_MovesItLeft()
    {
        Assert.That(Vector3.Dot(FrontAfterDrag(Quaternion.identity, new Vector2(80f, 0f)), ScreenRight), Is.GreaterThan(0.3f), "오른쪽으로 끌었는데 카메라 쪽 면이 화면 오른쪽으로 가지 않았다");
        Assert.That(Vector3.Dot(FrontAfterDrag(Quaternion.identity, new Vector2(-80f, 0f)), ScreenRight), Is.LessThan(-0.3f), "왼쪽으로 끌었는데 카메라 쪽 면이 화면 왼쪽으로 가지 않았다");
        Assert.That(Mathf.Abs(Vector3.Dot(FrontAfterDrag(Quaternion.identity, new Vector2(80f, 0f)), ScreenUp)), Is.LessThan(1e-3f), "옆으로만 끌었는데 위아래로도 움직였다");
    }

    [Test]
    public void DragUp_MovesTheVisibleFrontUp_DragDown_MovesItDown()
    {
        Assert.That(Vector3.Dot(FrontAfterDrag(Quaternion.identity, new Vector2(0f, 80f)), ScreenUp), Is.GreaterThan(0.3f), "위로 끌었는데 카메라 쪽 면이 화면 위로 가지 않았다");
        Assert.That(Vector3.Dot(FrontAfterDrag(Quaternion.identity, new Vector2(0f, -80f)), ScreenUp), Is.LessThan(-0.3f), "아래로 끌었는데 카메라 쪽 면이 화면 아래로 가지 않았다");
        Assert.That(Mathf.Abs(Vector3.Dot(FrontAfterDrag(Quaternion.identity, new Vector2(0f, 80f)), ScreenRight)), Is.LessThan(1e-3f), "위로만 끌었는데 옆으로도 움직였다");
    }

    [Test]
    public void DragRight_MovesTheVisibleFrontRight_WhereverTheBallIsTurned()
    {
        Quaternion[] poses = Poses();
        for (int i = 0; i < poses.Length; i++)
        {
            Assert.That(Vector3.Dot(FrontAfterDrag(poses[i], new Vector2(80f, 0f)), ScreenRight), Is.GreaterThan(0.3f), "모습 " + i + "에서 오른쪽으로 끌었는데 카메라 쪽 면이 오른쪽으로 가지 않았다");
            Assert.That(Vector3.Dot(FrontAfterDrag(poses[i], new Vector2(-80f, 0f)), ScreenRight), Is.LessThan(-0.3f), "모습 " + i + "에서 왼쪽으로 끌었는데 카메라 쪽 면이 왼쪽으로 가지 않았다");
        }
    }

    [Test]
    public void DragUp_MovesTheVisibleFrontUp_WhereverTheBallIsTurned()
    {
        Quaternion[] poses = Poses();
        for (int i = 0; i < poses.Length; i++)
        {
            Assert.That(Vector3.Dot(FrontAfterDrag(poses[i], new Vector2(0f, 80f)), ScreenUp), Is.GreaterThan(0.3f), "모습 " + i + "에서 위로 끌었는데 카메라 쪽 면이 위로 가지 않았다");
            Assert.That(Vector3.Dot(FrontAfterDrag(poses[i], new Vector2(0f, -80f)), ScreenUp), Is.LessThan(-0.3f), "모습 " + i + "에서 아래로 끌었는데 카메라 쪽 면이 아래로 가지 않았다");
        }
    }

    [Test]
    public void DragUp_PastAFullTurn_NeverStops()
    {
        // 위로 72픽셀(18도)씩 42번, 모두 756도. 끌 때마다 돌림이 18도씩 바뀌고, 450도(25번째, 한 바퀴와 4분의 1)에서 처음 카메라 쪽에 있던 점이 화면 꼭대기에,
        // 540도(30번째, 한 바퀴 반)에서 뒤쪽에 있다.
        Quaternion rotation = Quaternion.identity;
        for (int i = 1; i <= 42; i++)
        {
            Quaternion next = BallTurnLogic.Drag(rotation, new Vector2(0f, 72f), Speed, View);
            Assert.That(Quaternion.Angle(rotation, next), Is.EqualTo(18f).Within(0.05f), "위로 끌기 " + i + "번째(" + (i * 18) + "도)에서 돌림이 바뀌지 않았다");
            rotation = next;
            if (i == 25) Assert.That(Vector3.Dot(rotation * Front, ScreenUp), Is.GreaterThan(0.99f), "450도 돌린 뒤 처음 앞에 있던 점이 화면 꼭대기에 없다");
            if (i == 30) Assert.That(Vector3.Dot(rotation * Front, -Front), Is.GreaterThan(0.99f), "540도 돌린 뒤 처음 앞에 있던 점이 뒤쪽에 없다");
        }
    }

    [Test]
    public void DragSideways_PastAFullTurn_NeverStops()
    {
        Quaternion rotation = Quaternion.identity;
        for (int i = 1; i <= 30; i++)
        {
            Quaternion next = BallTurnLogic.Drag(rotation, new Vector2(100f, 0f), Speed, View);
            Assert.That(Quaternion.Angle(rotation, next), Is.EqualTo(25f).Within(0.05f), "오른쪽 끌기 " + i + "번째(" + (i * 25) + "도)에서 돌림이 바뀌지 않았다");
            rotation = next;
            if (i == 18) Assert.That(Vector3.Dot(rotation * Front, ScreenRight), Is.GreaterThan(0.99f), "450도 돌린 뒤 처음 앞에 있던 점이 화면 오른쪽 끝에 없다");
        }
    }

    [Test]
    public void HalfTurnSideways_BringsTheTailSideToTheCamera()
    {
        Quaternion rotation = Turned(new Vector2(180f / Speed, 0f));
        Assert.That(Vector3.Dot(rotation * BallFaceLogic.TailDirection, Vector3.back), Is.GreaterThan(0.9f), "좌우로 반 바퀴 돌렸는데 꼬리 자리가 카메라 쪽이 아니다");
    }
}
