// 빗이 끄는 방향에 맞춰 도는 각도 셈(CombAngle)을 확인한다. 규칙: 빗살(그림의 '아래')이 끄는 방향을 향한다.
using BeforeJam.HairyBall.Comb;
using NUnit.Framework;
using UnityEngine;

public class CombAngleTests
{
    const float Tolerance = 0.01f;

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
        Assert.AreEqual(37f, CombAngle.Next(37f, new Vector2(small, 0f), 1f));
        Assert.AreEqual(37f, CombAngle.Next(37f, Vector2.zero, 1f));
    }

    [Test]
    public void OneStep_NeverTurnsMoreThanSpeedLimit()
    {
        const float seconds = 0.1f;
        float limit = CombAngle.MaxDegreesPerSecond * seconds;
        // 0도에서 위(180도)로: 한도(54도)만큼만 돈다.
        float next = CombAngle.Next(0f, new Vector2(0f, 10f), seconds);
        Assert.AreEqual(limit, Mathf.Abs(Mathf.DeltaAngle(0f, next)), Tolerance);
        // 목표가 한도 안이면 목표에 멈춘다.
        Assert.AreEqual(90f, CombAngle.Next(80f, new Vector2(10f, 0f), seconds), Tolerance);
    }

    [Test]
    public void From350To10_TurnsTheShortWay()
    {
        // 10도를 향하는 움직임: 아래에서 오른쪽으로 10도 기운 방향.
        float rad = (10f - 90f) * Mathf.Deg2Rad;
        var move = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * 10f;
        Assert.AreEqual(10f, CombAngle.Target(move), Tolerance);
        // 한도가 넉넉하면 20도만 돌아 10도에 닿는다.
        Assert.AreEqual(10f, CombAngle.Next(350f, move, 1f), Tolerance);
        // 한도가 5도면 350에서 355로 간다(345가 아니다).
        float next = CombAngle.Next(350f, move, 5f / CombAngle.MaxDegreesPerSecond);
        Assert.AreEqual(355f, next, Tolerance);
    }

    const float Frame = 0.01f;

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
        float rad = (1f - 90f) * Mathf.Deg2Rad;
        var move = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * 20f;
        // 한도가 넉넉하면 1도에 닿고, 돈 양은 2도다.
        CombTurn turn = CombAngle.Step(CombTurn.At(359f), move, 1f);
        Assert.AreEqual(1f, turn.angle, Tolerance);
        Assert.AreEqual(2f, Mathf.DeltaAngle(359f, turn.angle), Tolerance);
        // 한도가 1도면 359에서 0으로 간다(358이 아니다).
        turn = CombAngle.Step(CombTurn.At(359f), move, 1f / CombAngle.MaxDegreesPerSecond);
        Assert.AreEqual(1f, Mathf.DeltaAngle(359f, turn.angle), Tolerance);
    }

    [Test]
    public void AfterPointerStops_TargetBecomesCurrentAngle_AndAngleStaysStill()
    {
        // 0도에서 위(180도)로 세 프레임 끈다: 아직 목표에 닿지 못했다.
        CombTurn turn = CombTurn.At(0f);
        for (int i = 0; i < 3; i++) turn = CombAngle.Step(turn, new Vector2(0f, 20f), Frame);
        Assert.AreEqual(180f, turn.target, Tolerance);
        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0f, turn.angle)), 90f);
        // 멈춤 판정(StillSeconds)까지 멈춘다.
        int frames = Mathf.CeilToInt(CombAngle.StillSeconds / Frame) + 1;
        for (int i = 0; i < frames; i++) turn = CombAngle.Step(turn, Vector2.zero, Frame);
        Assert.AreEqual(turn.angle, turn.target);
        Assert.AreNotEqual(180f, turn.angle);
        float stopped = turn.angle;
        for (int i = 0; i < 200; i++)
        {
            turn = CombAngle.Step(turn, Vector2.zero, Frame);
            Assert.AreEqual(stopped, turn.angle);
        }
    }

    [Test]
    public void WhileMoving_OneLongFrame_NeverPassesTarget()
    {
        CombTurn turn = CombAngle.Step(CombTurn.At(80f), new Vector2(20f, 0f), 5f);
        Assert.AreEqual(90f, turn.angle, Tolerance);
    }
}
