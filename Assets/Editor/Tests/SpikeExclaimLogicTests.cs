// SpikeExclaimLogic: 앞에서 보이는 지점 목록 둘을 견줘 새로 보인 지점을 가린다.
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
}
