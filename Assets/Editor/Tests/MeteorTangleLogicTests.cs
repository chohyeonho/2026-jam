// 별똥별의 셈(MeteorTangleLogic)을 본다: 떨어지면 꼬리 쪽을 향한 털의 몫(진행률의 바탕)이 내려간다, 처음 빗기 전과 정리가 끝난 뒤에는 안 떨어진다, 씨앗이 같으면 같은 자리다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class MeteorTangleLogicTests
{
    static Vector3[] Points(int count)
    {
        var points = new Vector3[count];
        float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
        for (int i = 0; i < count; i++)
        {
            float y = 1f - 2f * (i + 0.5f) / count;
            float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            points[i] = new Vector3(Mathf.Cos(i * golden) * ring, y, Mathf.Sin(i * golden) * ring).normalized;
        }
        return points;
    }

    static Vector3 TowardTail(Vector3 point, Vector3 tail)
    {
        Vector3 d = Vector3.ProjectOnPlane(tail - point, point);
        return d.sqrMagnitude > 1e-10f ? d.normalized : Vector3.zero;
    }

    // 꼬리 쪽(45도 안)을 향하고 누운(평균 길이의 0.1 이상) 털의 몫.
    static float Share(Vector3[] points, Vector3[] vectors, Vector3 tail)
    {
        int ok = 0;
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 want = TowardTail(points[i], tail);
            if (want == Vector3.zero || vectors[i].magnitude < 0.1f) continue;
            if (Vector3.Angle(vectors[i], want) <= 45f) ok++;
        }
        return ok / (float)points.Length;
    }

    [Test]
    public void 떨어지면_꼬리쪽_털의_몫이_내려간다()
    {
        Vector3 tail = new Vector3(0f, 0f, -1f);
        Vector3[] points = Points(600);
        var vectors = new Vector3[points.Length];
        for (int i = 0; i < points.Length; i++) vectors[i] = TowardTail(points[i], tail);
        float before = Share(points, vectors, tail);

        Vector3 center = new Vector3(1f, 0f, 0f);
        int changedCount = 0;
        for (int i = 0; i < points.Length; i++)
        {
            vectors[i] = MeteorTangleLogic.Scrambled(points[i], vectors[i], center, 0.5f, 0.9f, 1f, out bool changed);
            if (changed) changedCount++;
        }
        float after = Share(points, vectors, tail);

        Assert.Greater(changedCount, 0);
        Assert.Less(after, before, "before " + before + " after " + after);
    }

    [Test]
    public void 빗긴_장에_떨어지면_진행률_셈이_내려간다()
    {
        // 다 빗긴 장(모든 털이 꼬리 쪽)에 반지름 0.8, 세기 0.9로 떨어지면 꼬리 목표의 구역 셈(HairyBallGoal.RegionAchievement)이 내려간다.
        Vector3 tail = new Vector3(0f, 0f, -1f);
        Vector3[] points = Points(2000);
        var vectors = new Vector3[points.Length];
        for (int i = 0; i < points.Length; i++) vectors[i] = TowardTail(points[i], tail);
        Vector3[] centers = HairyBallGoal.BuildRegionCenters(HairyBallGoal.DefaultRegionCount);
        int[] regionOf = HairyBallGoal.AssignRegions(points, centers, tail, HairyBallGoal.DefaultPoleDegrees);
        var shares = new float[centers.Length];
        var counts = new int[centers.Length];
        HairyBallGoal.CountRegionShares(points, vectors, regionOf, tail, HairyBallGoal.DefaultAngleDegrees, HairyBallGoal.DefaultMinLength, shares, counts);
        float before = HairyBallGoal.RegionAchievement(shares, HairyBallGoal.DefaultRegionShare);

        Vector3 center = new Vector3(1f, 0f, 0f);
        for (int i = 0; i < points.Length; i++) vectors[i] = MeteorTangleLogic.Scrambled(points[i], vectors[i], center, 0.8f, 0.9f, 1f, out bool _);
        HairyBallGoal.CountRegionShares(points, vectors, regionOf, tail, HairyBallGoal.DefaultAngleDegrees, HairyBallGoal.DefaultMinLength, shares, counts);
        float after = HairyBallGoal.RegionAchievement(shares, HairyBallGoal.DefaultRegionShare);

        Assert.AreEqual(1f, before, 1e-4f);
        Assert.Less(after, before - 0.015f, "before " + before + " after " + after);
    }

    [Test]
    public void 반지름_밖의_털은_그대로다()
    {
        Vector3 v = new Vector3(0f, 1f, 0f);
        Vector3 got = MeteorTangleLogic.Scrambled(new Vector3(-1f, 0f, 0f), v, new Vector3(1f, 0f, 0f), 0.5f, 0.9f, 1f, out bool changed);
        Assert.IsFalse(changed);
        Assert.AreEqual(v, got);
    }

    [Test]
    public void 처음_빗기_전에는_안_떨어진다()
    {
        float since = 0f;
        bool any = false;
        for (int i = 0; i < 1000; i++) any |= MeteorTangleLogic.Step(ref since, 0.1f, 8f, true, false, false);
        Assert.IsFalse(any);
        Assert.AreEqual(0f, since);
    }

    [Test]
    public void 정리가_끝난_뒤에는_안_떨어진다()
    {
        float since = 0f;
        bool any = false;
        for (int i = 0; i < 1000; i++) any |= MeteorTangleLogic.Step(ref since, 0.1f, 8f, true, true, true);
        Assert.IsFalse(any);
    }

    [Test]
    public void 꺼져_있으면_안_떨어진다()
    {
        float since = 0f;
        bool any = false;
        for (int i = 0; i < 1000; i++) any |= MeteorTangleLogic.Step(ref since, 0.1f, 8f, false, true, false);
        Assert.IsFalse(any);
    }

    [Test]
    public void 빗은_뒤_주기마다_한_번_떨어진다()
    {
        float since = 0f;
        int fired = 0;
        float firstAt = -1f;
        for (int i = 1; i <= 170; i++)
        {
            if (!MeteorTangleLogic.Step(ref since, 0.1f, 8f, true, true, false)) continue;
            fired++;
            if (firstAt < 0f) firstAt = i * 0.1f;
        }
        Assert.AreEqual(2, fired);
        Assert.AreEqual(8f, firstAt, 0.15f);
    }

    [Test]
    public void 씨앗이_같으면_같은_자리다()
    {
        var a = new System.Random(7);
        var b = new System.Random(7);
        for (int i = 0; i < 5; i++)
        {
            Vector3 x = MeteorTangleLogic.RandomDirection(a);
            Vector3 y = MeteorTangleLogic.RandomDirection(b);
            Assert.AreEqual(x, y);
            Assert.AreEqual(1f, x.magnitude, 1e-4f);
        }
    }

    [Test]
    public void 뽈록은_부풀었다_가라앉는다()
    {
        Assert.AreEqual(0f, MeteorTangleLogic.BumpCurve(0f), 1e-4f);
        Assert.AreEqual(1f, MeteorTangleLogic.BumpCurve(0.5f), 1e-4f);
        Assert.AreEqual(0f, MeteorTangleLogic.BumpCurve(1f), 1e-4f);
    }

    [Test]
    public void 털_뭉치는_톡_솟았다가_한_번_더_작게_튀고_앉는다()
    {
        Assert.AreEqual(0f, MeteorTangleLogic.HopCurve(0f), 1e-4f);
        Assert.AreEqual(1f, MeteorTangleLogic.HopCurve(0.31f), 1e-4f);
        Assert.AreEqual(0f, MeteorTangleLogic.HopCurve(0.62f), 1e-4f);
        Assert.AreEqual(0.3f, MeteorTangleLogic.HopCurve(0.81f), 1e-4f);
        Assert.AreEqual(0f, MeteorTangleLogic.HopCurve(1f), 1e-4f);
    }

    [Test]
    public void 흰_고리는_작게_떠서_끝_크기까지_커지며_옅어진다()
    {
        Assert.AreEqual(0.12f, MeteorTangleLogic.RingAngle(0f, 0.6f), 1e-4f);
        Assert.AreEqual(0.6f, MeteorTangleLogic.RingAngle(1f, 0.6f), 1e-4f);
        Assert.Less(MeteorTangleLogic.RingAngle(0.3f, 0.6f), MeteorTangleLogic.RingAngle(0.6f, 0.6f));
        Assert.AreEqual(1f, MeteorTangleLogic.RingFade(0f), 1e-4f);
        Assert.AreEqual(0f, MeteorTangleLogic.RingFade(1f), 1e-4f);
    }
}
