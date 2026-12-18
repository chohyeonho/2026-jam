// SpikeExclaimLogic: 털을 더 빗어야 하는 곳(꼬리 자리 둘레 밖에 남은 솟는 지점)을 고르고 느낌표 칸이 그곳을 따라가는지 본다. 느낌표가 놓이는 화면 자리와 크기도 본다.
using System.Collections.Generic;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class SpikeExclaimLogicTests
{
    static Vector3 Tilt(Vector3 from, float degrees)
    {
        Vector3 axis = Vector3.Cross(from, Mathf.Abs(from.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
        return Quaternion.AngleAxis(degrees, axis) * from;
    }

    // 꼬리 자리는 로컬 -z, 목표 반경은 15도다.
    static readonly Vector3 Tail = Vector3.back;
    static float Inside => SpikeExclaimLogic.InsideDegrees(15f);

    static Zero Spike(float degreesFromTail, int index = 1)
    {
        return new Zero(Tilt(Tail, degreesFromTail), index);
    }

    static Zero SpikeAt(Vector3 at)
    {
        return new Zero(at.normalized, 1);
    }

    [Test]
    public void 꼬리_자리_밖의_솟는_지점마다_느낌표가_있다()
    {
        Vector3 a = Vector3.up, b = Vector3.right;
        var zeros = new List<Zero> { SpikeAt(a), SpikeAt(b) };
        var spots = new List<Vector3>();
        SpikeExclaimLogic.NeedsComb(zeros, Tail, Inside, false, spots);
        Assert.AreEqual(2, spots.Count);
        Assert.IsTrue(SpikeExclaimLogic.IsNear(spots, a));
        Assert.IsTrue(SpikeExclaimLogic.IsNear(spots, b));
    }

    [Test]
    public void 꼬리_자리_동그라미_안의_지점에는_없다()
    {
        // 동그라미 속의 각반지름은 asin(0.208), 약 12도다. 그 안(5도)과 목표 반경 안(14도)의 지점에는 뜨지 않고, 밖(40도)의 지점에만 뜬다.
        Assert.AreEqual(12.0f, SpikeExclaimLogic.HoleDegrees, 0.1f);
        Assert.GreaterOrEqual(Inside, SpikeExclaimLogic.HoleDegrees);
        var zeros = new List<Zero> { Spike(5f), Spike(14f), Spike(40f) };
        var spots = new List<Vector3>();
        SpikeExclaimLogic.NeedsComb(zeros, Tail, Inside, false, spots);
        Assert.AreEqual(1, spots.Count);
        Assert.AreEqual(40f, Vector3.Angle(spots[0], Tail), 0.01f);
        // 목표 반경이 동그라미보다 작게 잡혀 있어도 동그라미 안에는 뜨지 않는다.
        var inHole = new List<Zero> { Spike(10f) };
        SpikeExclaimLogic.NeedsComb(inHole, Tail, SpikeExclaimLogic.InsideDegrees(3f), false, spots);
        Assert.AreEqual(0, spots.Count);
    }

    [Test]
    public void 지수가_0인_자리에는_없다()
    {
        var zeros = new List<Zero> { Spike(90f, 0) };
        var spots = new List<Vector3>();
        SpikeExclaimLogic.NeedsComb(zeros, Tail, Inside, false, spots);
        Assert.AreEqual(0, spots.Count);
    }

    [Test]
    public void 다_빗으면_하나도_없다()
    {
        var spots = new List<Vector3>();
        // 모든 지점이 꼬리 자리 안이다.
        var gathered = new List<Zero> { Spike(2f), Spike(9f, -1), Spike(13f) };
        SpikeExclaimLogic.NeedsComb(gathered, Tail, Inside, false, spots);
        Assert.AreEqual(0, spots.Count);
        // 정리가 끝났으면 밖에 지점이 남아 있어도 없다.
        var left = new List<Zero> { Spike(90f) };
        SpikeExclaimLogic.NeedsComb(left, Tail, Inside, true, spots);
        Assert.AreEqual(0, spots.Count);
        // 떠 있던 칸도 모두 꺼진다.
        var marks = new SpikeExclaimMark[SpikeExclaimLogic.MaxMarks];
        SpikeExclaimLogic.Track(marks, new List<Vector3> { Vector3.up }, 1f);
        Assert.AreEqual(1, SpikeExclaimLogic.ActiveCount(marks));
        SpikeExclaimLogic.ClearAll(marks);
        Assert.AreEqual(0, SpikeExclaimLogic.ActiveCount(marks));
    }

    [Test]
    public void MaxMarks를_넘지_않고_먼_것부터_고른다()
    {
        Assert.AreEqual(3, SpikeExclaimLogic.MaxMarks);
        // 꼬리에서 30, 150, 60, 120, 90도. 서로 15도 넘게 떨어져 있다.
        var zeros = new List<Zero> { Spike(30f), Spike(150f), Spike(60f), Spike(120f), Spike(90f) };
        var spots = new List<Vector3>();
        SpikeExclaimLogic.NeedsComb(zeros, Tail, Inside, false, spots);
        Assert.AreEqual(SpikeExclaimLogic.MaxMarks, spots.Count);
        Assert.AreEqual(150f, Vector3.Angle(spots[0], Tail), 0.01f);
        Assert.AreEqual(120f, Vector3.Angle(spots[1], Tail), 0.01f);
        Assert.AreEqual(90f, Vector3.Angle(spots[2], Tail), 0.01f);
    }

    [Test]
    public void 뒤쪽_지점은_숨고_앞으로_오면_다시_보인다()
    {
        // 카메라는 -z 쪽에서 공(원점, 반지름 1)을 본다. 로컬 -z는 앞, +z는 뒤다.
        Vector3 cam = new Vector3(0f, 0f, -4f);
        Assert.IsTrue(SpikeExclaimLogic.InFront(Vector3.back, Vector3.zero, Quaternion.identity, 1f, cam, Vector3.forward, false));
        Assert.IsFalse(SpikeExclaimLogic.InFront(Vector3.forward, Vector3.zero, Quaternion.identity, 1f, cam, Vector3.forward, false));
        // 공을 반 바퀴 돌리면 뒤쪽 지점이 앞으로 온다.
        Quaternion half = Quaternion.AngleAxis(180f, Vector3.up);
        Assert.IsTrue(SpikeExclaimLogic.InFront(Vector3.forward, Vector3.zero, half, 1f, cam, Vector3.forward, false));
        Assert.IsFalse(SpikeExclaimLogic.InFront(Vector3.back, Vector3.zero, half, 1f, cam, Vector3.forward, false));
    }

    [Test]
    public void 느낌표는_움직이는_지점을_따라가고_다시_튀지_않는다()
    {
        var marks = new SpikeExclaimMark[SpikeExclaimLogic.MaxMarks];
        Vector3 first = Vector3.up, moved = Tilt(Vector3.up, 8f);
        SpikeExclaimLogic.Track(marks, new List<Vector3> { first }, 1f);
        Assert.AreEqual(1, SpikeExclaimLogic.ActiveCount(marks));
        SpikeExclaimLogic.Track(marks, new List<Vector3> { moved }, 2f);
        Assert.AreEqual(1, SpikeExclaimLogic.ActiveCount(marks));
        int at = System.Array.FindIndex(marks, m => m.active);
        Assert.Less(Vector3.Angle(marks[at].local, moved), 0.01f);
        Assert.AreEqual(1f, marks[at].bornAt, 1e-4f);
    }

    [Test]
    public void 지점이_잠깐_사라졌다_다시_잡혀도_깜빡이지_않는다()
    {
        var marks = new SpikeExclaimMark[SpikeExclaimLogic.MaxMarks];
        var one = new List<Vector3> { Vector3.up };
        var none = new List<Vector3>();
        SpikeExclaimLogic.Track(marks, one, 1f);
        // 0.3초 안에는 남는다.
        SpikeExclaimLogic.Track(marks, none, 1.2f);
        Assert.AreEqual(1, SpikeExclaimLogic.ActiveCount(marks));
        SpikeExclaimLogic.Track(marks, one, 1.25f);
        int at = System.Array.FindIndex(marks, m => m.active);
        Assert.AreEqual(1f, marks[at].bornAt, 1e-4f);
        // 0.3초 넘게 잡히지 않으면(다 빗어졌으면) 꺼진다.
        SpikeExclaimLogic.Track(marks, none, 1.6f);
        Assert.AreEqual(0, SpikeExclaimLogic.ActiveCount(marks));
    }

    [Test]
    public void 칸은_MaxMarks개를_넘지_않는다()
    {
        var marks = new SpikeExclaimMark[SpikeExclaimLogic.MaxMarks];
        SpikeExclaimLogic.Track(marks, new List<Vector3> { Vector3.up, Vector3.right, Vector3.left }, 1f);
        Assert.AreEqual(3, SpikeExclaimLogic.ActiveCount(marks));
        // 다음 프레임에 다른 세 곳이 오면 칸을 넘겨받는다.
        SpikeExclaimLogic.Track(marks, new List<Vector3> { Vector3.down, Vector3.forward, Vector3.right }, 1.1f);
        Assert.AreEqual(3, SpikeExclaimLogic.ActiveCount(marks));
        var locals = new List<Vector3>();
        foreach (SpikeExclaimMark m in marks) locals.Add(m.local);
        Assert.IsTrue(SpikeExclaimLogic.IsNear(locals, Vector3.down));
        Assert.IsTrue(SpikeExclaimLogic.IsNear(locals, Vector3.forward));
        Assert.IsTrue(SpikeExclaimLogic.IsNear(locals, Vector3.right));
    }

    // 아래는 느낌표가 놓이는 화면 자리와 크기다. 공 가운데 (500, 400), 공 화면 지름 400, 느낌표 높이 64.
    static readonly Vector2 BallAt = new Vector2(500f, 400f);

    [Test]
    public void 지점이_공_가운데의_오른쪽이면_느낌표는_지점보다_오른쪽이다()
    {
        var spot = new Vector2(650f, 400f);
        Vector2 at = SpikeExclaimLogic.MarkCenter(spot, BallAt, 400f, 64f);
        Assert.Greater(at.x, spot.x);
        Assert.AreEqual(spot.y, at.y, 0.01f);
        // 공 지름의 0.06(24) + 느낌표 높이의 절반(32)
        Assert.AreEqual(56f, Vector2.Distance(at, spot), 0.01f);
    }

    [Test]
    public void 지점이_공_가운데의_왼쪽_위면_느낌표는_지점보다_왼쪽_위다()
    {
        var spot = new Vector2(400f, 500f);
        Vector2 at = SpikeExclaimLogic.MarkCenter(spot, BallAt, 400f, 64f);
        Assert.Less(at.x, spot.x);
        Assert.Greater(at.y, spot.y);
    }

    [Test]
    public void 지점이_공_한복판이면_느낌표는_위쪽이다()
    {
        Vector2 at = SpikeExclaimLogic.MarkCenter(BallAt, BallAt, 400f, 64f);
        Assert.AreEqual(BallAt.x, at.x, 0.01f);
        Assert.Greater(at.y, BallAt.y);
        // 한복판에서 조금 비켜난(지름의 0.05 안) 아래쪽 지점도 위쪽으로 나간다.
        var nearly = BallAt + new Vector2(0f, -10f);
        Assert.Greater(SpikeExclaimLogic.MarkCenter(nearly, BallAt, 400f, 64f).y, nearly.y);
    }

    [Test]
    public void 그림의_칸_수는_3x8_안쪽이다()
    {
        Assert.LessOrEqual(SpikeExclaim.ArtWidth, 3);
        Assert.LessOrEqual(SpikeExclaim.ArtHeight, 8);
    }

    [Test]
    public void 배율은_픽셀_격자_한_칸이고_격자를_모르면_빗_배율의_절반이다()
    {
        Assert.AreEqual(8, SpikeExclaimLogic.MarkScale(10, 1920f, 240f));
        Assert.AreEqual(5, SpikeExclaimLogic.MarkScale(10, 1920f, 0f));
        Assert.AreEqual(3, SpikeExclaimLogic.MarkScale(5, 1920f, 0f));
        Assert.AreEqual(1, SpikeExclaimLogic.MarkScale(1, 1920f, 0f));
        Assert.AreEqual(1, SpikeExclaimLogic.MarkScale(2, 100f, 240f));
    }
}
