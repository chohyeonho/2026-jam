// 빗이 끄는 방향에 맞춰 도는 각도 셈(CombAngle)을 확인한다. 규칙: 빗살(그림의 '아래')이 끄는 방향을 향한다.
// 도는 양은 그 프레임에 움직인 거리에 달려 있다: 멈춘 프레임에는 돌지 않고, 늘 가까운 쪽으로 돈다.
using BeforeJam.HairyBall.Comb;
using NUnit.Framework;
using UnityEngine;

public class CombAngleTests
{
    const float Tolerance = 0.01f;
    const float Frame = 0.01f;

    // angle도를 향하는 길이 pixels의 움직임.
    static Vector2 MoveToward(float angle, float pixels)
    {
        float rad = (angle - 90f) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * pixels;
    }

    [Test]
    public void MovingRight_TargetsTeethRight()
    {
        // 빗살이 오른쪽: 반시계 90도, 곧 z 회전 90도.
        Assert.AreEqual(90f, CombAngle.Target(new Vector2(10f, 0f)), Tolerance);
        Vector3 down = Quaternion.Euler(0f, 0f, CombAngle.Target(new Vector2(10f, 0f))) * Vector3.down;
        Assert.AreEqual(1f, down.x, Tolerance);
        Assert.AreEqual(0f, down.y, Tolerance);
    }

    [Test]
    public void MovingDown_TargetsZero()
    {
        // 아래로 끌면 그림 그대로(빗살이 아래).
        Assert.AreEqual(0f, CombAngle.Target(new Vector2(0f, -10f)), Tolerance);
    }

    [Test]
    public void MovingUp_Targets180_AndLeft_Targets270()
    {
        Assert.AreEqual(180f, CombAngle.Target(new Vector2(0f, 10f)), Tolerance);
        Assert.AreEqual(270f, CombAngle.Target(new Vector2(-10f, 0f)), Tolerance);
    }

    [Test]
    public void BelowThreshold_KeepsAngle()
    {
        float small = CombAngle.MoveThresholdPixels * 0.5f;
        Assert.AreEqual(37f, CombAngle.Step(CombTurn.At(37f), new Vector2(small, 0f), Frame).angle);
        Assert.AreEqual(37f, CombAngle.Step(CombTurn.At(37f), Vector2.zero, Frame).angle);
    }

    [Test]
    public void OneFrame_TurnsDegreesPerPixelTimesPixelsMoved()
    {
        // 0도에서 위(180도)로 10픽셀: 10 × DegreesPerPixel(40도)만 돈다. 프레임 시간이 길어도 같다.
        float want = CombAngle.DegreesPerPixel * 10f;
        CombTurn quick = CombAngle.Step(CombTurn.At(0f), new Vector2(0f, 10f), 0.001f);
        CombTurn slow = CombAngle.Step(CombTurn.At(0f), new Vector2(0f, 10f), 5f);
        Assert.AreEqual(want, Mathf.Abs(Mathf.DeltaAngle(0f, quick.angle)), Tolerance);
        Assert.AreEqual(quick.angle, slow.angle);
    }

    [Test]
    public void DegreesPerPixel_ScalesWithScreenHeight()
    {
        Assert.AreEqual(CombAngle.DegreesPerPixel, CombAngle.DegreesPerPixelFor(1080f), Tolerance);
        Assert.AreEqual(CombAngle.DegreesPerPixel * 0.5f, CombAngle.DegreesPerPixelFor(2160f), Tolerance);
    }

    [Test]
    public void ZeroMove_NeverChangesAngle()
    {
        CombTurn turn = CombTurn.At(37f);
        for (int i = 0; i < 200; i++)
        {
            turn = CombAngle.Step(turn, Vector2.zero, Frame);
            Assert.AreEqual(37f, turn.angle);
        }
    }

    [Test]
    public void ZeroMoveFrame_KeepsAngle_EvenWhenTargetIsFar()
    {
        // 0도에서 위(180도)로 한 프레임 끈다: 목표는 180도인데 40도까지만 돌았다.
        CombTurn turn = CombAngle.Step(CombTurn.At(0f), new Vector2(0f, 10f), Frame);
        Assert.AreEqual(180f, turn.target, Tolerance);
        float stopped = turn.angle;
        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0f, stopped)), 90f);
        // 멈춘 바로 그 프레임부터, 목표가 아직 멀리 남아 있어도 각도는 그대로다.
        turn = CombAngle.Step(turn, Vector2.zero, Frame);
        Assert.AreEqual(180f, turn.target, Tolerance);
        Assert.AreEqual(stopped, turn.angle);
        // 멈춘 것으로 세는 아주 작은 이동도 같다.
        turn = CombAngle.Step(turn, new Vector2(0f, CombAngle.StillPixelsPerFrame * 0.5f), Frame);
        Assert.AreEqual(stopped, turn.angle);
        for (int i = 0; i < 200; i++)
        {
            turn = CombAngle.Step(turn, Vector2.zero, Frame);
            Assert.AreEqual(stopped, turn.angle);
        }
        // StillSeconds가 지난 뒤에는 남은 목표도 버렸다.
        Assert.AreEqual(turn.angle, turn.target);
    }

    [Test]
    public void SameDistance_InOneFrameOrTen_TurnsTheSame()
    {
        // 문턱을 넘겨 목표(180도)를 잡은 뒤, 20픽셀을 한 번에 움직이나 2픽셀씩 열 번에 움직이나 돈 각이 같다.
        CombTurn start = CombAngle.Step(CombTurn.At(0f), new Vector2(0f, 10f), Frame);
        CombTurn once = CombAngle.Step(start, new Vector2(0f, 20f), Frame);
        CombTurn tenTimes = start;
        for (int i = 0; i < 10; i++) tenTimes = CombAngle.Step(tenTimes, new Vector2(0f, 2f), Frame);
        Assert.AreEqual(once.angle, tenTimes.angle, Tolerance);
        Assert.AreEqual(CombAngle.DegreesPerPixel * 30f, once.angle, Tolerance);
    }

    [Test]
    public void MoveBelowThreshold_NeverChangesAngle_EvenWhenRepeated()
    {
        // 문턱 아래의 떨림이 멈춤을 사이에 두고 거듭 와도 모이지 않는다.
        var jitter = new Vector2(CombAngle.MoveThresholdPixels * 0.4f, 0f);
        CombTurn turn = CombTurn.At(37f);
        for (int round = 0; round < 10; round++)
        {
            turn = CombAngle.Step(turn, jitter, Frame);
            Assert.AreEqual(37f, turn.angle);
            for (int i = 0; i < 20; i++) turn = CombAngle.Step(turn, Vector2.zero, Frame);
            Assert.AreEqual(37f, turn.angle);
            Assert.AreEqual(Vector2.zero, turn.pending);
        }
    }

    [Test]
    public void From359To1_TurnsTwoDegrees_NotTheLongWay()
    {
        // 넉넉히 움직이면 1도에 닿고, 돈 양은 +2도다(-358도가 아니다).
        CombTurn turn = CombAngle.Step(CombTurn.At(359f), MoveToward(1f, 20f), Frame);
        Assert.AreEqual(1f, turn.angle, Tolerance);
        Assert.AreEqual(2f, Mathf.DeltaAngle(359f, turn.angle), Tolerance);
        // 1도만 돌 수 있으면 359에서 0으로 간다(358이 아니다).
        Assert.AreEqual(1f, Mathf.DeltaAngle(359f, CombAngle.Toward(359f, 1f, 1f)), Tolerance);
    }

    [Test]
    public void From10To350_TurnsTwentyDegreesTheOtherWay_Not340()
    {
        // 넉넉히 움직이면 350도에 닿고, 돈 양은 -20도다(+340도가 아니다).
        CombTurn turn = CombAngle.Step(CombTurn.At(10f), MoveToward(350f, 20f), Frame);
        Assert.AreEqual(350f, turn.angle, Tolerance);
        Assert.AreEqual(-20f, Mathf.DeltaAngle(10f, turn.angle), Tolerance);
        // 5도만 돌 수 있으면 10에서 5로 간다(15가 아니다).
        Assert.AreEqual(5f, CombAngle.Toward(10f, 350f, 5f), Tolerance);
        // 반대로 350에서 10으로도 가까운 쪽이다: 355로 간다(345가 아니다).
        Assert.AreEqual(355f, CombAngle.Toward(350f, 10f, 5f), Tolerance);
    }

    [Test]
    public void OneFrame_NeverPassesTarget()
    {
        // 80도에서 오른쪽(90도)으로 200픽셀: 800도어치를 움직였어도 목표 90도에 선다.
        CombTurn turn = CombAngle.Step(CombTurn.At(80f), new Vector2(200f, 0f), Frame);
        Assert.AreEqual(90f, turn.angle, Tolerance);
        Assert.AreEqual(90f, CombAngle.Toward(80f, 90f, 800f), Tolerance);
    }
}
