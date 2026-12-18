// 공 돌리기 셈(BallTurnLogic)을 확인한다: 좌우와 위아래 끌기를 아무리 섞어도 공이 옆으로 눕지 않는지(공의 가로축이 수평에 머무는지),
// 끄덕임이 한도에서 멈추는지, 좌우로 반 바퀴 돌리면 꼬리 자리가 바로 선 채 카메라 쪽으로 오는지. 예전 방식(끌 때마다 화면 두 축의 작은 돌림을 곱해 쌓기)이 왜 눕는지도 같은 끌기로 보인다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class BallTurnLogicTests
{
    const float Speed = 0.25f;
    const float Max = BallTurnLogic.DefaultMaxPitch;

    // 끌기 묶음: 오른쪽, 위, 왼쪽, 아래, 비스듬히를 섞는다(픽셀).
    static readonly Vector2[] Drags =
    {
        new Vector2(360f, 0f), new Vector2(0f, 200f), new Vector2(-360f, 0f), new Vector2(0f, -120f),
        new Vector2(150f, 90f), new Vector2(-40f, 260f), new Vector2(500f, -300f), new Vector2(-75f, 35f),
    };

    [Test]
    public void NoDrag_IsTheStartLook()
    {
        Assert.That(Quaternion.Angle(BallTurnLogic.Rotation(0f, 0f), Quaternion.identity), Is.LessThan(1e-3f));
    }

    [Test]
    public void MixedDrags_KeepTheRightAxisLevel()
    {
        float yaw = 0f, pitch = 0f;
        for (int round = 0; round < 5; round++)
            for (int i = 0; i < Drags.Length; i++)
            {
                BallTurnLogic.Drag(ref yaw, ref pitch, Drags[i], Speed, Max);
                Vector3 right = BallTurnLogic.Rotation(yaw, pitch) * Vector3.right;
                Assert.That(Mathf.Abs(right.y), Is.LessThan(1e-4f), "끌기 " + round + "-" + i + " 뒤 공의 가로축이 수평에서 벗어났다");
                Vector3 up = BallTurnLogic.Rotation(yaw, pitch) * Vector3.up;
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
        Assert.That(Mathf.Abs((old * Vector3.right).y), Is.GreaterThan(0.9f), "예전 방식은 이 끌기로 옆으로 눕는다");
        Assert.That(Mathf.Abs((BallTurnLogic.Rotation(yaw, pitch) * Vector3.right).y), Is.LessThan(1e-4f));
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

        // 옆으로 누운 돌림을 넣어도 다시 만든 돌림은 눕지 않는다.
        Quaternion tilted = Quaternion.Euler(20f, 40f, 60f);
        BallTurnLogic.FromRotation(tilted, Max, out yaw, out pitch);
        Assert.That(Mathf.Abs((BallTurnLogic.Rotation(yaw, pitch) * Vector3.right).y), Is.LessThan(1e-4f));
        Assert.That(Vector3.Angle(BallTurnLogic.Rotation(yaw, pitch) * Vector3.forward, tilted * Vector3.forward), Is.LessThan(1e-2f));
    }
}
