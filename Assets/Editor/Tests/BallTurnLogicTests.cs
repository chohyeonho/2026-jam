// 공 돌리기 셈(BallTurnLogic)을 확인한다: 공이 어느 쪽으로 돌아가 있든 끄는 쪽으로 보이는 앞면이 따라오는지, 좌우와 위아래 끌기를 아무리 섞어도 공이 옆으로 눕지 않는지(공의 세로축이 화면에서 곧게 서 있는지),
// 끄덕임이 한도에서 멈추는지, 좌우로 반 바퀴 돌리면 꼬리 자리가 바로 선 채 카메라 쪽으로 오는지. 예전 방식(끌 때마다 화면 두 축의 작은 돌림을 곱해 쌓기)이 왜 눕는지도 같은 끌기로 보인다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class BallTurnLogicTests
{
    const float Speed = 0.25f;
    const float Max = BallTurnLogic.DefaultMaxPitch;

    // 씬 BallCatSandbox의 OrbitCamera는 yaw 0, pitch 8이다: 카메라는 -z 쪽에서 +z를 조금 내려다본다. 화면 오른쪽은 +x이고, 카메라에 가장 가까운 공 겉의 점은 세계 -z 쪽이다.
    static readonly Quaternion View = Quaternion.Euler(8f, 0f, 0f);
    static readonly Vector3 ScreenRight = View * Vector3.right;
    static readonly Vector3 ScreenUp = View * Vector3.up;

    // 끌기 묶음: 오른쪽, 위, 왼쪽, 아래, 비스듬히를 섞는다(픽셀).
    static readonly Vector2[] Drags =
    {
        new Vector2(360f, 0f), new Vector2(0f, 200f), new Vector2(-360f, 0f), new Vector2(0f, -120f),
        new Vector2(150f, 90f), new Vector2(-40f, 260f), new Vector2(500f, -300f), new Vector2(-75f, 35f),
    };

    // 끌기 전에 카메라 쪽(세계 -z)에 있던 공 겉의 점이 끌기 뒤에 가 있는 곳(세계 방향).
    static Vector3 FrontAfterDrag(float yaw, float pitch, Vector2 pixels)
    {
        Quaternion before = BallTurnLogic.Rotation(yaw, pitch);
        BallTurnLogic.Drag(ref yaw, ref pitch, pixels, Speed, Max);
        Quaternion after = BallTurnLogic.Rotation(yaw, pitch);
        return after * Quaternion.Inverse(before) * Vector3.back;
    }

    [Test]
    public void NoDrag_IsTheStartLook()
    {
        Assert.That(Quaternion.Angle(BallTurnLogic.Rotation(0f, 0f), Quaternion.identity), Is.LessThan(1e-3f));
    }

    [Test]
    public void MixedDrags_KeepTheBallUprightOnScreen()
    {
        float yaw = 0f, pitch = 0f;
        for (int round = 0; round < 5; round++)
            for (int i = 0; i < Drags.Length; i++)
            {
                BallTurnLogic.Drag(ref yaw, ref pitch, Drags[i], Speed, Max);
                Vector3 up = BallTurnLogic.Rotation(yaw, pitch) * Vector3.up;
                Assert.That(Mathf.Abs(up.x), Is.LessThan(1e-4f), "끌기 " + round + "-" + i + " 뒤 공의 세로축이 화면에서 옆으로 기울었다");
                Assert.That(up.y, Is.GreaterThan(0.49f), "끌기 " + round + "-" + i + " 뒤 공의 위가 아래로 넘어갔다");
            }
    }

    [Test]
    public void OldWay_SameDrags_TiltsTheBall()
    {
        // 예전 방식: 끌 때마다 화면의 세로축과 가로축 둘레의 작은 돌림을 앞의 돌림에 곱해 쌓는다. 오른쪽 90도, 위 90도, 왼쪽 90도를 끌면 공이 옆으로 90도 눕는다.
        Quaternion old = Quaternion.identity;
        Vector2[] drags = { new Vector2(360f, 0f), new Vector2(0f, 360f), new Vector2(-360f, 0f) };
        float yaw = 0f, pitch = 0f;
        for (int i = 0; i < drags.Length; i++)
        {
            Quaternion spin = Quaternion.AngleAxis(-drags[i].x * Speed, Vector3.up) * Quaternion.AngleAxis(drags[i].y * Speed, Vector3.right);
            old = spin * old;
            BallTurnLogic.Drag(ref yaw, ref pitch, drags[i], Speed, Max);
        }
        Assert.That(Mathf.Abs((old * Vector3.up).x), Is.GreaterThan(0.9f), "예전 방식은 이 끌기로 옆으로 눕는다");
        Assert.That(Mathf.Abs((BallTurnLogic.Rotation(yaw, pitch) * Vector3.up).x), Is.LessThan(1e-4f));
    }

    [Test]
    public void Pitch_StopsAtTheLimit()
    {
        float yaw = 0f, pitch = 0f;
        for (int i = 0; i < 20; i++) BallTurnLogic.Drag(ref yaw, ref pitch, new Vector2(0f, 100f), Speed, Max);
        Assert.That(pitch, Is.EqualTo(Max).Within(1e-4f));
        for (int i = 0; i < 40; i++) BallTurnLogic.Drag(ref yaw, ref pitch, new Vector2(0f, -100f), Speed, Max);
        Assert.That(pitch, Is.EqualTo(-Max).Within(1e-4f));
        Assert.That(yaw, Is.EqualTo(0f).Within(1e-4f));
    }

    [Test]
    public void DragUp_MovesTheFrontUp_DragRight_MovesItRight()
    {
        // 카메라는 -z 쪽에서 +z를 본다. 앞면은 공의 로컬 -z다. 화면 오른쪽은 +x다.
        float yaw = 0f, pitch = 0f;
        BallTurnLogic.Drag(ref yaw, ref pitch, new Vector2(0f, 80f), Speed, Max);
        Assert.That((BallTurnLogic.Rotation(yaw, pitch) * Vector3.back).y, Is.GreaterThan(0.1f));
        yaw = 0f;
        pitch = 0f;
        BallTurnLogic.Drag(ref yaw, ref pitch, new Vector2(80f, 0f), Speed, Max);
        Assert.That((BallTurnLogic.Rotation(yaw, pitch) * Vector3.back).x, Is.GreaterThan(0.1f));
    }

    [Test]
    public void DragRight_MovesTheVisibleFrontRight_WhereverTheBallIsTurned()
    {
        // 처음 모습(얼굴이 앞), 옆으로 돌린 때, 반 바퀴 돌려 꼬리 쪽이 앞인 때, 끄덕여 둔 때 모두에서 오른쪽으로 끌면 카메라 쪽에 있던 점이 화면 오른쪽으로 간다.
        float[] yaws = { 0f, 60f, 90f, 180f, -135f };
        float[] pitches = { 0f, 40f, -40f };
        foreach (float yaw in yaws)
            foreach (float pitch in pitches)
            {
                Vector3 front = FrontAfterDrag(yaw, pitch, new Vector2(80f, 0f));
                Assert.That(Vector3.Dot(front, ScreenRight), Is.GreaterThan(0.1f), "yaw " + yaw + ", pitch " + pitch + "에서 오른쪽으로 끌었는데 앞면이 오른쪽으로 가지 않았다");
                Vector3 back = FrontAfterDrag(yaw, pitch, new Vector2(-80f, 0f));
                Assert.That(Vector3.Dot(back, ScreenRight), Is.LessThan(-0.1f), "yaw " + yaw + ", pitch " + pitch + "에서 왼쪽으로 끌었는데 앞면이 왼쪽으로 가지 않았다");
            }
    }

    [Test]
    public void DragUp_MovesTheVisibleFrontUp_WhereverTheBallIsTurned()
    {
        // 공의 가로축 둘레로 끄덕이던 때에는 yaw가 90도를 넘으면(뒤쪽이 앞) 위로 끌어도 보이는 면이 아래로 갔다. 이제는 어느 쪽으로 돌아가 있든 위로 따라온다.
        float[] yaws = { 0f, 60f, 90f, 180f, -135f };
        float[] pitches = { 0f, 30f, -30f };
        foreach (float yaw in yaws)
            foreach (float pitch in pitches)
            {
                Vector3 front = FrontAfterDrag(yaw, pitch, new Vector2(0f, 80f));
                Assert.That(Vector3.Dot(front, ScreenUp), Is.GreaterThan(0.1f), "yaw " + yaw + ", pitch " + pitch + "에서 위로 끌었는데 앞면이 위로 가지 않았다");
                Vector3 down = FrontAfterDrag(yaw, pitch, new Vector2(0f, -80f));
                Assert.That(Vector3.Dot(down, ScreenUp), Is.LessThan(-0.1f), "yaw " + yaw + ", pitch " + pitch + "에서 아래로 끌었는데 앞면이 아래로 가지 않았다");
            }
    }

    [Test]
    public void HalfTurn_BringsTheTailToTheCamera_Upright()
    {
        float yaw = 0f, pitch = 0f;
        BallTurnLogic.Drag(ref yaw, ref pitch, new Vector2(180f / Speed, 0f), Speed, Max);
        Quaternion rotation = BallTurnLogic.Rotation(yaw, pitch);
        Vector3 tail = rotation * BallFaceLogic.TailDirection;
        Assert.That(Vector3.Dot(tail, Vector3.back), Is.GreaterThan(0.95f), "꼬리 자리가 카메라 쪽이 아니다");
        Assert.That(Vector3.Angle(rotation * Vector3.up, Vector3.up), Is.LessThan(1e-2f), "꼬리 쪽이 바로 서 있지 않다");
    }

    [Test]
    public void FromRotation_ReadsBackYawAndPitch_AndDropsTilt()
    {
        BallTurnLogic.FromRotation(BallTurnLogic.Rotation(130f, -35f), Max, out float yaw, out float pitch);
        Assert.That(yaw, Is.EqualTo(130f).Within(1e-2f));
        Assert.That(pitch, Is.EqualTo(-35f).Within(1e-2f));

        // 옆으로 누운 돌림을 넣어도 다시 만든 돌림은 눕지 않는다: 공의 세로축이 화면에서 곧게 선다.
        Quaternion tilted = Quaternion.Euler(20f, 40f, 60f);
        BallTurnLogic.FromRotation(tilted, Max, out yaw, out pitch);
        Assert.That(Mathf.Abs((BallTurnLogic.Rotation(yaw, pitch) * Vector3.up).x), Is.LessThan(1e-4f));
        Assert.That(Mathf.Abs(pitch), Is.LessThanOrEqualTo(Max));
    }
}
