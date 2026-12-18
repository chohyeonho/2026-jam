// SpikeExclaimLogic: 앞에서 보이는 지점 목록 둘을 견줘 새로 보인 지점을 가린다. 느낌표가 놓이는 화면 자리와 크기도 본다.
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

    [Test]
    public void 같은_자리의_지점은_새것이_아니다()
    {
        var before = new List<Vector3> { Vector3.back };
        var now = new List<Vector3> { Tilt(Vector3.back, 5f) };
        var fresh = new List<Vector3>();
        SpikeExclaimLogic.NewlySeen(before, now, fresh);
        Assert.AreEqual(0, fresh.Count);
    }

    [Test]
    public void 멀리_새로_생긴_지점은_새것이다()
    {
        var before = new List<Vector3> { Vector3.back };
        Vector3 far = Tilt(Vector3.back, 60f);
        var now = new List<Vector3> { Vector3.back, far };
        var fresh = new List<Vector3>();
        SpikeExclaimLogic.NewlySeen(before, now, fresh);
        Assert.AreEqual(1, fresh.Count);
        Assert.Less(Vector3.Angle(far, fresh[0]), 0.01f);
    }

    [Test]
    public void 뒤에서_앞으로_온_지점은_새것이다()
    {
        // 목록은 공 로컬 자리다. 뒤쪽에 있던 지점은 전 프레임의 '앞에서 보이는 목록'에 없다가, 공이 돌아 앞에 오면 이번 목록에 든다.
        Vector3 front = Vector3.back, wasBehind = Vector3.forward;
        var before = new List<Vector3> { front };
        var now = new List<Vector3> { front, wasBehind };
        var fresh = new List<Vector3>();
        SpikeExclaimLogic.NewlySeen(before, now, fresh);
        Assert.AreEqual(1, fresh.Count);
        Assert.Less(Vector3.Angle(wasBehind, fresh[0]), 0.01f);
    }

    [Test]
    public void 전_목록이_비면_보이는_지점이_모두_새것이다()
    {
        var now = new List<Vector3> { Vector3.up, Vector3.right };
        var fresh = new List<Vector3>();
        SpikeExclaimLogic.NewlySeen(new List<Vector3>(), now, fresh);
        Assert.AreEqual(2, fresh.Count);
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
