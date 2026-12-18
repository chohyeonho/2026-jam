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
}
