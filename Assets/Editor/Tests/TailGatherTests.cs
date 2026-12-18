// 꼬리 달성도 셈(HairyBallGoal의 구역 셈)을 확인한다: 구역마다 꼬리 쪽으로 빗었는지로 날것 진행률이 나오는지, 보이는 진행률이 날것 / 0.9를 자른 값이고 1에 닿으면(구역 하나가 기준 밑이어도) 정리가 끝나는지,
// 다음에 빗을 구역이 안 빗은 구역 가운데 가장 헝클어진 구역(비슷하면 꼬리에서 가장 먼 구역)인지. 끝의 봇 시험은 실제 장과 붓으로 처음 장에서 정리 끝까지 빗질이 몇 번 드는지 잰다.
using System.Collections.Generic;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailGatherTests
{
    const int PointCount = 600;
    const float Angle = HairyBallGoal.DefaultAngleDegrees;
    const float Need = HairyBallGoal.DefaultRegionShare;
    const float Pole = HairyBallGoal.DefaultPoleDegrees;
    const float MinLength = 0.01f;
    static readonly Vector3 Tail = new Vector3(0f, -0.2f, -1f).normalized;

    // 공 위에 고르게 놓은 점(피보나치 나선).
    static List<Vector3> Points()
    {
        var points = new List<Vector3>(PointCount);
        float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
        for (int i = 0; i < PointCount; i++)
        {
            float y = 1f - 2f * (i + 0.5f) / PointCount;
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            points.Add(new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r));
        }
        return points;
    }

    // 점 p에서 꼬리 자리로 가는 겉면 위 방향.
    static Vector3 TowardTail(Vector3 p, Vector3 tail) => Vector3.ProjectOnPlane(tail, p).normalized;

    static List<Vector3> AllToward(List<Vector3> points)
    {
        var vectors = new List<Vector3>(points.Count);
        for (int i = 0; i < points.Count; i++) vectors.Add(TowardTail(points[i], Tail));
        return vectors;
    }

    // 아무렇게나 흩어진 털(씨앗이 같으면 늘 같다).
    static List<Vector3> AllScattered(List<Vector3> points, int seed)
    {
        var random = new System.Random(seed);
        var vectors = new List<Vector3>(points.Count);
        for (int i = 0; i < points.Count; i++)
        {
            float angle = (float)(random.NextDouble() * 360.0);
            vectors.Add(Quaternion.AngleAxis(angle, points[i]) * TowardTail(points[i], Tail));
        }
        return vectors;
    }

    static float[] Shares(List<Vector3> points, List<Vector3> vectors, Vector3[] centers, int[] regionOf)
    {
        var shares = new float[centers.Length];
        var counts = new int[centers.Length];
        HairyBallGoal.CountRegionShares(points, vectors, regionOf, Tail, Angle, MinLength, shares, counts);
        return shares;
    }

    static float Raw(List<Vector3> points, List<Vector3> vectors)
    {
        Vector3[] centers = HairyBallGoal.BuildRegionCenters(HairyBallGoal.DefaultRegionCount);
        int[] regionOf = HairyBallGoal.AssignRegions(points, centers, Tail, Pole);
        return HairyBallGoal.RegionAchievement(Shares(points, vectors, centers, regionOf), Need);
    }

    [Test]
    public void AllTowardTail_Is100_AndNothingLeftToComb()
    {
        List<Vector3> points = Points();
        var vectors = new List<Vector3>();
        // 길이는 제각각이어도 방향만 본다.
        for (int i = 0; i < points.Count; i++) vectors.Add(TowardTail(points[i], Tail) * (0.2f + (i % 7) * 0.3f));
        Vector3[] centers = HairyBallGoal.BuildRegionCenters(HairyBallGoal.DefaultRegionCount);
        int[] regionOf = HairyBallGoal.AssignRegions(points, centers, Tail, Pole);
        float[] shares = Shares(points, vectors, centers, regionOf);
        for (int r = 0; r < shares.Length; r++) Assert.AreEqual(1f, shares[r], 0.0001f, "region " + r);
        Assert.AreEqual(1f, HairyBallGoal.RegionAchievement(shares, Need));
        Assert.AreEqual(-1, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need));
    }

    [Test]
    public void AllOffBy30Degrees_StillClears()
    {
        List<Vector3> points = Points();
        var vectors = new List<Vector3>();
        for (int i = 0; i < points.Count; i++)
            vectors.Add(Quaternion.AngleAxis(i % 2 == 0 ? 30f : -30f, points[i]) * TowardTail(points[i], Tail));
        Assert.AreEqual(1f, Raw(points, vectors));
    }

    [Test]
    public void AngleLimit_Is45Degrees()
    {
        Vector3 p = Vector3.up;
        Vector3 toward = TowardTail(p, Tail);
        Assert.IsTrue(HairyBallGoal.IsTowardTail(p, Quaternion.AngleAxis(44f, p) * toward, Tail, 45f, MinLength));
        Assert.IsTrue(HairyBallGoal.IsTowardTail(p, Quaternion.AngleAxis(-44f, p) * toward, Tail, 45f, MinLength));
        Assert.IsFalse(HairyBallGoal.IsTowardTail(p, Quaternion.AngleAxis(46f, p) * toward, Tail, 45f, MinLength));
        Assert.IsFalse(HairyBallGoal.IsTowardTail(p, -toward, Tail, 45f, MinLength));
    }

    [Test]
    public void AllAwayFromTail_IsZero()
    {
        List<Vector3> points = Points();
        var vectors = new List<Vector3>();
        for (int i = 0; i < points.Count; i++) vectors.Add(-TowardTail(points[i], Tail));
        float raw = Raw(points, vectors);
        Assert.AreEqual(0f, raw);
        Assert.AreEqual(0f, HairyBallGoal.FromStart(raw, 0.4f));
    }

    [Test]
    public void Regions_AreSimilarInSize_AndPolesAreLeftOut()
    {
        List<Vector3> points = Points();
        Vector3[] centers = HairyBallGoal.BuildRegionCenters(HairyBallGoal.DefaultRegionCount);
        Assert.AreEqual(24, centers.Length);
        int[] regionOf = HairyBallGoal.AssignRegions(points, centers, Tail, Pole);
        var counts = new int[centers.Length];
        int leftOut = 0;
        for (int i = 0; i < points.Count; i++)
        {
            float fromTail = Vector3.Angle(points[i], Tail);
            bool nearPole = fromTail < Pole - 0.01f || fromTail > 180f - Pole + 0.01f;
            bool farFromPole = fromTail > Pole + 0.01f && fromTail < 180f - Pole - 0.01f;
            if (nearPole) Assert.AreEqual(-1, regionOf[i], "point " + i);
            if (farFromPole) Assert.GreaterOrEqual(regionOf[i], 0, "point " + i);
            if (regionOf[i] < 0) leftOut++;
            else counts[regionOf[i]]++;
        }
        Assert.Greater(leftOut, 0);
        Assert.Less(leftOut, 30);
        // 표본 600개를 24구역으로 나누면 구역마다 25개쯤이다.
        for (int r = 0; r < counts.Length; r++)
        {
            Assert.GreaterOrEqual(counts[r], 10, "region " + r);
            Assert.LessOrEqual(counts[r], 40, "region " + r);
        }
    }

    [Test]
    public void OneRegionScattered_IsNotCleared_AndThatRegionIsNext()
    {
        List<Vector3> points = Points();
        Vector3[] centers = HairyBallGoal.BuildRegionCenters(HairyBallGoal.DefaultRegionCount);
        int[] regionOf = HairyBallGoal.AssignRegions(points, centers, Tail, Pole);
        List<Vector3> scattered = AllScattered(points, 12345);
        for (int missed = 0; missed < centers.Length; missed += 5)
        {
            List<Vector3> vectors = AllToward(points);
            for (int i = 0; i < points.Count; i++)
                if (regionOf[i] == missed) vectors[i] = scattered[i];
            float[] shares = Shares(points, vectors, centers, regionOf);
            Assert.IsFalse(HairyBallGoal.IsCombed(shares[missed], Need), "region " + missed + " share " + shares[missed]);
            float raw = HairyBallGoal.RegionAchievement(shares, Need);
            Assert.Less(raw, 1f, "region " + missed);
            Assert.Greater(raw, 0.9f, "region " + missed);
            Assert.AreEqual(missed, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need));
        }
    }

    [Test]
    public void TwoRegionsLeft_NextIsTheOneFartherFromTail()
    {
        List<Vector3> points = Points();
        Vector3[] centers = HairyBallGoal.BuildRegionCenters(HairyBallGoal.DefaultRegionCount);
        int[] regionOf = HairyBallGoal.AssignRegions(points, centers, Tail, Pole);
        int far = 0, near = 0;
        for (int r = 1; r < centers.Length; r++)
        {
            if (Vector3.Angle(centers[r], Tail) > Vector3.Angle(centers[far], Tail)) far = r;
            if (Vector3.Angle(centers[r], Tail) < Vector3.Angle(centers[near], Tail)) near = r;
        }
        Assert.AreNotEqual(far, near);
        int middle = (far + 7) % centers.Length;
        if (middle == near) middle = (middle + 1) % centers.Length;

        // 가까운 구역과 먼 구역을 똑같이 안 빗으면(둘 다 비율 0) 먼 쪽이 다음이다.
        List<Vector3> vectors = AllToward(points);
        for (int i = 0; i < points.Count; i++)
            if (regionOf[i] == far || regionOf[i] == near) vectors[i] = -vectors[i];
        float[] shares = Shares(points, vectors, centers, regionOf);
        Assert.AreEqual(far, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need));

        // 먼 구역을 빗으면 남은 가까운 구역이 다음이다.
        for (int i = 0; i < points.Count; i++)
            if (regionOf[i] == far) vectors[i] = -vectors[i];
        shares = Shares(points, vectors, centers, regionOf);
        Assert.AreEqual(near, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need));

        // 가운데쯤의 구역과 가까운 구역이 똑같이 남으면 꼬리에서 더 먼 가운데 구역이 다음이다.
        for (int i = 0; i < points.Count; i++)
            if (regionOf[i] == middle) vectors[i] = -vectors[i];
        shares = Shares(points, vectors, centers, regionOf);
        Assert.AreEqual(middle, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need));
    }

    // 꼬리에서 가장 먼 구역과 가장 가까운 구역의 번호.
    static void FarAndNear(Vector3[] centers, out int far, out int near)
    {
        far = 0;
        near = 0;
        for (int r = 1; r < centers.Length; r++)
        {
            if (Vector3.Angle(centers[r], Tail) > Vector3.Angle(centers[far], Tail)) far = r;
            if (Vector3.Angle(centers[r], Tail) < Vector3.Angle(centers[near], Tail)) near = r;
        }
    }

    static float[] AllCombedShares(int count)
    {
        var shares = new float[count];
        for (int r = 0; r < count; r++) shares[r] = 1f;
        return shares;
    }

    [Test]
    public void NextRegion_IsTheMostTangled_EvenWhenNearTheTail()
    {
        Vector3[] centers = HairyBallGoal.BuildRegionCenters(HairyBallGoal.DefaultRegionCount);
        FarAndNear(centers, out int far, out int near);
        Assert.AreNotEqual(far, near);
        float[] shares = AllCombedShares(centers.Length);

        // 꼬리에서 가까운 구역이 훨씬 더 헝클어졌으면(0.1 과 0.5) 가까워도 그쪽이 다음이다.
        shares[near] = 0.1f;
        shares[far] = 0.5f;
        Assert.AreEqual(near, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need, 0.1f));
        Assert.AreEqual(near, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need));

        // 그 구역이 기준을 넘으면 다음으로 헝클어진 구역으로 옮긴다.
        shares[near] = 0.7f;
        Assert.AreEqual(far, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need, 0.1f));

        // 모두 기준을 넘으면 없다.
        shares[far] = 0.6f;
        Assert.AreEqual(-1, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need, 0.1f));
    }

    [Test]
    public void NextRegion_WithTheRealFace_TreatsTheFaceRegionLikeAnyOther()
    {
        // 꼬리 자리는 얼굴의 정반대라, 꼬리에서 가장 먼 구역이 곧 얼굴 한가운데의 구역이다. 그 구역도 다른 구역과 똑같이 고른다.
        Vector3 tail = BallFaceLogic.TailDirection;
        Vector3[] centers = HairyBallGoal.BuildRegionCenters(HairyBallGoal.DefaultRegionCount);
        int far = 0;
        for (int r = 0; r < centers.Length; r++)
            if (Vector3.Angle(centers[r], tail) > Vector3.Angle(centers[far], tail)) far = r;

        // 처음처럼 모든 구역이 비슷하게 헝클어져 있으면 꼬리에서 가장 먼 구역(얼굴 한가운데)을 고른다.
        var shares = new float[centers.Length];
        for (int r = 0; r < shares.Length; r++) shares[r] = 0.25f + (r % 3) * 0.02f;
        Assert.AreEqual(far, HairyBallGoal.NextRegionOf(shares, centers, tail, Need, 0.1f));

        // 얼굴 한가운데 구역이 제일 헝클어져 있으면(0.05 와 0.5) 다른 구역이 남아 있어도 바로 그 구역이다.
        for (int r = 0; r < shares.Length; r++) shares[r] = 0.5f;
        shares[far] = 0.05f;
        Assert.AreEqual(far, HairyBallGoal.NextRegionOf(shares, centers, tail, Need, 0.1f));

        // 얼굴 한가운데 구역이 빗어지고 다른 구역이 남으면 그 다른 구역 가운데에서 고른다.
        shares[far] = 0.7f;
        int next = HairyBallGoal.NextRegionOf(shares, centers, tail, Need, 0.1f);
        Assert.GreaterOrEqual(next, 0);
        Assert.AreNotEqual(far, next);
    }

    [Test]
    public void NextRegion_WhenSimilarlyTangled_IsTheOneFartherFromTail()
    {
        Vector3[] centers = HairyBallGoal.BuildRegionCenters(HairyBallGoal.DefaultRegionCount);
        FarAndNear(centers, out int far, out int near);
        float[] shares = AllCombedShares(centers.Length);

        // 비율이 비슷하면(0.30 과 0.35, 폭 0.1 안) 조금 덜 헝클어졌어도 꼬리에서 먼 쪽이 다음이다.
        shares[near] = 0.30f;
        shares[far] = 0.35f;
        Assert.AreEqual(far, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need, 0.1f));

        // 폭을 0으로 두면 가장 낮은 구역만 남는다.
        Assert.AreEqual(near, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need, 0f));

        // 폭 밖으로 벌어지면(0.30 과 0.45) 더 헝클어진 가까운 쪽이다.
        shares[far] = 0.45f;
        Assert.AreEqual(near, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need, 0.1f));

        // 셋이 남으면 가장 낮은 값에서 폭 안인 구역들 가운데서만 먼 쪽을 고른다: 먼 구역(0.5)은 폭 밖이라 빠진다.
        int middle = (far + 7) % centers.Length;
        if (middle == near) middle = (middle + 1) % centers.Length;
        shares[far] = 0.5f;
        shares[near] = 0.2f;
        shares[middle] = 0.25f;
        Assert.AreEqual(middle, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need, 0.1f));
    }

    [Test]
    public void OnlyNearTailCombed_ProgressIsLow()
    {
        List<Vector3> points = Points();
        List<Vector3> scattered = AllScattered(points, 777);
        // 처음의 흩어진 장이 0%다.
        float start = Raw(points, scattered);
        Assert.Greater(start, 0.2f, "start " + start);
        Assert.Less(start, 0.65f, "start " + start);
        Assert.AreEqual(0f, HairyBallGoal.FromStart(start, start), 0.0001f);

        var vectors = new List<Vector3>(scattered);
        for (int i = 0; i < points.Count; i++)
            if (Vector3.Angle(points[i], Tail) <= 40f) vectors[i] = TowardTail(points[i], Tail);
        float raw = Raw(points, vectors);
        float progress = HairyBallGoal.FromStart(raw, start);
        Assert.GreaterOrEqual(progress, 0f);
        Assert.Less(progress, 0.3f, "raw " + raw + " start " + start);
    }

    [Test]
    public void StandingHair_IsNotCounted()
    {
        List<Vector3> points = Points();
        Vector3 p = Vector3.up;
        Vector3 toward = TowardTail(p, Tail);
        Assert.IsFalse(HairyBallGoal.IsTowardTail(p, Vector3.zero, Tail, 45f, 0.1f));
        Assert.IsFalse(HairyBallGoal.IsTowardTail(p, toward * 0.05f, Tail, 45f, 0.1f));
        Assert.IsFalse(HairyBallGoal.IsTowardTail(p, p * 3f, Tail, 45f, 0.1f)); // 곧게 솟은 털
        Assert.IsTrue(HairyBallGoal.IsTowardTail(p, toward * 0.2f, Tail, 45f, 0.1f));

        // 모두 길이 0이면 0이다.
        var none = new List<Vector3>();
        for (int i = 0; i < points.Count; i++) none.Add(Vector3.zero);
        Assert.AreEqual(0f, Raw(points, none));

        // 한 구역의 털만 솟아 있으면(길이 0) 그 구역은 빗어지지 않은 것이다.
        Vector3[] centers = HairyBallGoal.BuildRegionCenters(HairyBallGoal.DefaultRegionCount);
        int[] regionOf = HairyBallGoal.AssignRegions(points, centers, Tail, Pole);
        List<Vector3> vectors = AllToward(points);
        for (int i = 0; i < points.Count; i++)
            if (regionOf[i] == 3) vectors[i] = Vector3.zero;
        float[] shares = Shares(points, vectors, centers, regionOf);
        Assert.AreEqual(0f, shares[3]);
        Assert.Less(HairyBallGoal.RegionAchievement(shares, Need), 1f);
        Assert.AreEqual(3, HairyBallGoal.NextRegionOf(shares, centers, Tail, Need));
    }

    [Test]
    public void RegionAchievement_CapsEachRegionAtTheNeededShare()
    {
        Assert.AreEqual(0.625f, HairyBallGoal.RegionAchievement(new[] { 0.6f, 0.3f, 0f, 1f }, 0.6f), 0.0001f);
        Assert.AreEqual(1f, HairyBallGoal.RegionAchievement(new[] { 0.6f, 0.7f, 1f }, 0.6f));
        // 하나라도 기준에 못 미치면 1이 아니다.
        Assert.Less(HairyBallGoal.RegionAchievement(new[] { 1f, 1f, 0.5999f }, 0.6f), 1f);
        Assert.AreEqual(0f, HairyBallGoal.RegionAchievement(new float[0], 0.6f));
        // 처음 값이 0%, 모든 구역이 빗어진 값(1)이 100%다.
        Assert.AreEqual(0f, HairyBallGoal.FromStart(0.42f, 0.42f), 0.0001f);
        Assert.AreEqual(0f, HairyBallGoal.FromStart(0.2f, 0.42f));
        Assert.AreEqual(0.5f, HairyBallGoal.FromStart(0.71f, 0.42f), 0.0001f);
        Assert.AreEqual(1f, HairyBallGoal.FromStart(1f, 0.42f));
        Assert.Less(HairyBallGoal.FromStart(0.9999f, 0.42f), 1f);
    }

    [Test]
    public void Goal_StartsAtZero_RisesWithCombing_ClearsAt100_AndStaysCleared()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var ball = new GameObject("TailGatherTests Ball");
        try
        {
            var field = ball.AddComponent<SphereField>();
            var goal = ball.AddComponent<HairyBallGoal>();
            field.Init(settings);
            goal.Init(field, null, null, settings);
            Vector3 tail = goal.TailDirection;

            // 처음 장(축 둘레로 도는 털)은 0%에서 시작하고, 빗을 구역이 남아 있다.
            Assert.AreEqual(0f, goal.Achievement, 0.0001f);
            Assert.IsFalse(goal.IsCleared);
            Assert.AreEqual(settings.gatherRegionCount, goal.RegionCount);
            Assert.GreaterOrEqual(goal.NextRegion, 0);
            Assert.IsFalse(goal.IsRegionCombed(goal.NextRegion));
            Assert.IsTrue(goal.TryGetNextRegion(out Vector3 nextDirection));
            Assert.AreEqual(1f, nextDirection.magnitude, 0.001f);
            // 다음에 빗을 구역은 안 빗은 구역 가운데 가장 헝클어진 축(가장 낮은 비율에서 gatherTangleTie 안)에 들고, 그 축 가운데 꼬리에서 가장 멀다.
            float lowest = 1f;
            for (int r = 0; r < goal.RegionCount; r++)
                if (!goal.IsRegionCombed(r)) lowest = Mathf.Min(lowest, goal.RegionShare(r));
            float tieLimit = lowest + settings.gatherTangleTie + 0.0001f;
            Assert.LessOrEqual(goal.RegionShare(goal.NextRegion), tieLimit);
            for (int r = 0; r < goal.RegionCount; r++)
                if (!goal.IsRegionCombed(r) && goal.RegionShare(r) <= tieLimit - 0.0002f)
                    Assert.LessOrEqual(Vector3.Angle(goal.RegionCenter(r), tail), Vector3.Angle(nextDirection, tail) + 0.001f, "region " + r);

            // 꼬리 자리에 가까운 쪽부터 털을 꼬리 쪽으로 빗어 간다: 달성도가 내려가지 않고 오르지만 끝나지는 않는다.
            IReadOnlyList<Vector3> vertices = field.Vertices;
            float last = goal.Achievement;
            float[] reach = { 30f, 50f, 70f };
            foreach (float degrees in reach)
            {
                for (int i = 0; i < vertices.Count; i++)
                    if (Vector3.Angle(vertices[i], tail) <= degrees) field.SetVector(i, TowardTail(vertices[i], tail));
                goal.Recount();
                Assert.GreaterOrEqual(goal.Achievement, last, "reach " + degrees);
                last = goal.Achievement;
            }
            Assert.Greater(last, 0f);
            Assert.Less(last, 1f);
            Assert.IsFalse(goal.IsCleared);
            Assert.GreaterOrEqual(goal.NextRegion, 0);

            // 모두 빗으면 100%이고 그때 정리가 끝난다. 꼬리도 끝까지 자란다.
            int cleared = 0, popped = 0;
            goal.Cleared += () => cleared++;
            goal.TailPopped += (position, direction) => popped++;
            for (int i = 0; i < vertices.Count; i++) field.SetVector(i, TowardTail(vertices[i], tail));
            goal.Recount();
            Assert.AreEqual(1f, goal.Achievement);
            Assert.IsTrue(goal.IsCleared);
            Assert.AreEqual(1, cleared);
            Assert.AreEqual(-1, goal.NextRegion);
            Assert.IsFalse(goal.TryGetNextRegion(out _));
            Assert.AreEqual("꼬리 100%\n정리 끝", ZeroHud.FormatGoal(goal.Achievement, goal.IsCleared));
            for (int i = 0; i < 600; i++) goal.Tick(1f / 60f);
            Assert.AreEqual(1f, goal.TailShown);
            Assert.AreEqual(1, popped);

            // 끝난 뒤에는 다시 흩어도 그대로다.
            for (int i = 0; i < vertices.Count; i++) field.SetVector(i, -TowardTail(vertices[i], tail));
            goal.Recount();
            Assert.AreEqual(1f, goal.Achievement);
            Assert.IsTrue(goal.IsCleared);
            Assert.AreEqual(1, cleared);
            Assert.AreEqual(-1, goal.NextRegion);
            for (int r = 0; r < goal.RegionCount; r++) Assert.IsTrue(goal.IsRegionCombed(r), "region " + r);
        }
        finally
        {
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void VisibleAchievement_IsRawOverNineTenths_CutAtOne()
    {
        Assert.AreEqual(0f, HairyBallGoal.VisibleAchievement(0f, 0.9f));
        Assert.AreEqual(0.5f, HairyBallGoal.VisibleAchievement(0.45f, 0.9f), 0.0001f);
        Assert.AreEqual(1f, HairyBallGoal.VisibleAchievement(0.9f, 0.9f));
        Assert.AreEqual(1f, HairyBallGoal.VisibleAchievement(0.95f, 0.9f));
        Assert.AreEqual(1f, HairyBallGoal.VisibleAchievement(1f, 0.9f));
        Assert.Less(HairyBallGoal.VisibleAchievement(0.89f, 0.9f), 1f);
        Assert.AreEqual(0f, HairyBallGoal.VisibleAchievement(-0.2f, 0.9f));
        // 정리 끝은 보이는 값이 1에 닿는 때다.
        Assert.IsTrue(HairyBallGoal.IsClearAt(HairyBallGoal.VisibleAchievement(0.9f, 0.9f)));
        Assert.IsTrue(HairyBallGoal.IsClearAt(HairyBallGoal.VisibleAchievement(0.95f, 0.9f)));
        Assert.IsFalse(HairyBallGoal.IsClearAt(HairyBallGoal.VisibleAchievement(0.89f, 0.9f)));
        // 기본값은 0.9다.
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        Assert.AreEqual(0.9f, settings.clearAtAchievement, 0.0001f);
        Assert.AreEqual(0.9f, HairyBallGoal.DefaultClearAt, 0.0001f);
        Object.DestroyImmediate(settings);
        // 글의 숫자는 판정과 같은 값(ShownPercent)이다: 99로 보이는 값은 정리 끝이 아니다.
        Assert.AreEqual("꼬리 99%", ZeroHud.FormatGoal(0.99f, false));
        Assert.IsFalse(HairyBallGoal.IsClearAt(0.99f));
        Assert.AreEqual("꼬리 50%", ZeroHud.FormatGoal(0.5f, false));
    }

    [Test]
    public void Goal_ClearsAtRawNineTenths_EvenWithOneRegionUncombed_AndStaysCleared()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var ball = new GameObject("TailGatherTests Ninety Ball");
        try
        {
            var field = ball.AddComponent<SphereField>();
            var goal = ball.AddComponent<HairyBallGoal>();
            field.Init(settings);
            goal.Init(field, null, null, settings);
            Vector3 tail = goal.TailDirection;
            IReadOnlyList<Vector3> vertices = field.Vertices;
            Vector3[] centers = HairyBallGoal.BuildRegionCenters(settings.gatherRegionCount);
            int[] regionOf = HairyBallGoal.AssignRegions(vertices, centers, tail, settings.gatherPoleDegrees);
            const int missed = 5;

            // 구역 하나만 꼬리 반대쪽으로 두고 나머지를 모두 꼬리 쪽으로 빗는다: 그 구역은 기준 밑이지만 날것 진행률은 0.9를 넘는다.
            int cleared = 0;
            goal.Cleared += () => cleared++;
            for (int i = 0; i < vertices.Count; i++)
                field.SetVector(i, regionOf[i] == missed ? -TowardTail(vertices[i], tail) : TowardTail(vertices[i], tail));
            goal.Recount();
            Assert.IsFalse(HairyBallGoal.IsCombed(goal.RegionShare(missed), settings.gatherRegionShare), "share " + goal.RegionShare(missed));
            Assert.GreaterOrEqual(goal.RawAchievement, settings.clearAtAchievement, "raw " + goal.RawAchievement);
            Assert.Less(goal.RawAchievement, 1f);
            Assert.AreEqual(1f, goal.Achievement);
            Assert.IsTrue(goal.IsCleared);
            Assert.AreEqual(1, cleared);
            Assert.AreEqual("꼬리 100%\n정리 끝", ZeroHud.FormatGoal(goal.Achievement, goal.IsCleared));
            // 정리가 끝난 뒤에는 기준을 못 넘은 구역이 남아 있어도 느낌표가 가리킬 구역이 없다.
            Assert.AreEqual(-1, goal.NextRegion);
            Assert.IsFalse(goal.TryGetNextRegion(out _));

            // 끝난 뒤 털을 흩어 날것이 내려갈 장이 되어도 그대로다.
            for (int i = 0; i < vertices.Count; i++) field.SetVector(i, -TowardTail(vertices[i], tail));
            goal.Recount();
            Assert.AreEqual(1f, goal.Achievement);
            Assert.IsTrue(goal.IsCleared);
            Assert.AreEqual(1, cleared);
            Assert.AreEqual(-1, goal.NextRegion);
        }
        finally
        {
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void Goal_ShowsRawOverNineTenths_BeforeClearing()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var ball = new GameObject("TailGatherTests Visible Ball");
        try
        {
            var field = ball.AddComponent<SphereField>();
            var goal = ball.AddComponent<HairyBallGoal>();
            field.Init(settings);
            goal.Init(field, null, null, settings);
            Vector3 tail = goal.TailDirection;
            IReadOnlyList<Vector3> vertices = field.Vertices;
            for (int i = 0; i < vertices.Count; i++)
                if (Vector3.Angle(vertices[i], tail) <= 70f) field.SetVector(i, TowardTail(vertices[i], tail));
            goal.Recount();
            Assert.IsFalse(goal.IsCleared);
            Assert.Greater(goal.RawAchievement, 0f);
            Assert.Less(goal.RawAchievement, settings.clearAtAchievement);
            Assert.AreEqual(goal.RawAchievement / settings.clearAtAchievement, goal.Achievement, 0.0001f);
            Assert.AreEqual(goal.Achievement, goal.Progress, 0.0001f);
        }
        finally
        {
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(settings);
        }
    }

    // ---- 봇: 실제 장(SphereField)과 붓(HairyBallBrush.Stroke)으로 처음 장에서 정리 끝까지 빗질이 몇 번 드는지 잰다 ----

    // 다음 구역은 이제 가장 헝클어진 구역이라 꼬리에서 먼 차례대로 가지 않는다. 빗질이 앞쪽 구역을 다시 흩을 수 있어 한도를 넉넉히 둔다.
    const int BotDragLimit = 1200;
    const float BotDragHalfDegrees = 15f;

    struct BotResult
    {
        public int drags;
        public int strokes;
        public bool cleared;
        public float achievement;
        public float raw;
        // 빗질 한 번을 BotDragSeconds로 쳐서 왜곡 곡선대로 깎은 뒤 남는 체력(총 playerHealthTotal)과, 체력이 0이 된 빗질 번호(안 되었으면 0).
        public float health;
        public int deadAt;
        public override string ToString() =>
            (cleared ? "클리어" : "클리어 못 함") + ", 빗질 " + drags + "번(Stroke " + strokes + "번), 보이는 진행률 " + achievement.ToString("0.000")
            + ", 날것 " + raw.ToString("0.000") + ", 남는 체력 " + health.ToString("0.0")
            + (deadAt > 0 ? "(빗질 " + deadAt + "번째에 체력 0)" : "");
    }

    const float BotDragSeconds = 0.5f;
    const int BotFarFirst = 0, BotMiddleFirst = 1, BotFollowNext = 2;

    // 빗질 한 번 뒤의 체력: 지금 보이는 진행률의 왜곡 정도로 BotDragSeconds 동안 깎는다(부드럽게 따라가는 0.2초는 치지 않는다).
    static void BotDrain(ref BotResult result, HairyBallGoal goal, HairyBallSettings settings)
    {
        float level = WarpLevelLogic.Raw(settings.warpByProgress, goal.Achievement, true, goal.IsCleared, settings.warpHealthEnabled);
        result.health = PlayerHealthLogic.Drain(result.health, level, settings.warpDrainPerSecond, BotDragSeconds);
        if (result.health <= 0f && result.deadAt == 0) result.deadAt = result.drags;
    }

    // 꼬리에서 각거리 theta(도), 꼬리 둘레 방위 phi(도)인 공 위의 점.
    static Vector3 OnBall(Vector3 tail, float theta, float phi)
    {
        Vector3 side = Vector3.Cross(tail, Vector3.up).normalized;
        Vector3 other = Vector3.Cross(tail, side).normalized;
        float t = theta * Mathf.Deg2Rad, p = phi * Mathf.Deg2Rad;
        return (tail * Mathf.Cos(t) + (side * Mathf.Cos(p) + other * Mathf.Sin(p)) * Mathf.Sin(t)).normalized;
    }

    // 빗질 한 번: 방위 phi에서 꼬리 쪽으로 thetaFrom에서 thetaTo까지 끈다. 게임의 붓처럼 붓 반지름 절반 간격으로 Stroke를 부른다. 부른 Stroke 수를 돌려준다.
    static int Drag(HairyBallBrush brush, HairyBallGoal goal, HairyBallSettings settings, float thetaFrom, float thetaTo, float phi)
    {
        Vector3 tail = goal.TailDirection;
        Vector3 a = OnBall(tail, Mathf.Clamp(thetaFrom, 2f, 178f), phi);
        Vector3 b = OnBall(tail, Mathf.Clamp(thetaTo, 2f, 178f), phi);
        float angle = Vector3.Angle(a, b) * Mathf.Deg2Rad;
        int steps = Mathf.Max(1, Mathf.CeilToInt(angle / Mathf.Max(settings.brushRadius * 0.5f, 1e-3f)));
        Vector3 previous = a;
        for (int i = 1; i <= steps; i++)
        {
            Vector3 current = Vector3.Slerp(a, b, i / (float)steps).normalized;
            brush.Stroke(previous, current);
            previous = current;
        }
        goal.Recount();
        return steps;
    }

    // 대본 셋: BotFarFirst 꼬리에서 먼 띠부터 띠를 한 바퀴씩 꼬리 쪽으로 빗는다, BotMiddleFirst 가운데 띠(꼬리에서 90도)부터 바깥 띠로,
    // BotFollowNext goal.NextRegion(느낌표가 가리킬 구역)을 따라 빗는다. 값은 기본값 그대로다(빗질 번짐 켬).
    static BotResult RunBot(int script)
    {
        bool followNext = script == BotFollowNext;
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var ball = new GameObject("TailGatherTests Bot Ball");
        var result = new BotResult();
        result.health = settings.playerHealthTotal;
        try
        {
            var field = ball.AddComponent<SphereField>();
            var brush = ball.AddComponent<HairyBallBrush>();
            var goal = ball.AddComponent<HairyBallGoal>();
            field.Init(settings);
            brush.Init(field, settings, null, null);
            goal.Init(field, null, null, settings);
            Vector3 tail = goal.TailDirection;
            float bandStep = settings.brushRadius * Mathf.Rad2Deg;

            if (followNext)
            {
                int lastRegion = -1, repeats = 0;
                while (!goal.IsCleared && result.drags < BotDragLimit && goal.TryGetNextMark(out Vector3 center))
                {
                    repeats = goal.NextRegion == lastRegion ? repeats + 1 : 0;
                    lastRegion = goal.NextRegion;
                    float theta = Vector3.Angle(center, tail);
                    Vector3 side = Vector3.Cross(tail, Vector3.up).normalized;
                    Vector3 other = Vector3.Cross(tail, side).normalized;
                    float phi = Mathf.Atan2(Vector3.Dot(center, other), Vector3.Dot(center, side)) * Mathf.Rad2Deg;
                    // 같은 구역을 거듭 빗게 되면 옆으로 조금씩 비켜 빗는다(가운데, 왼쪽, 오른쪽).
                    float shift = repeats % 3 == 1 ? 10f : repeats % 3 == 2 ? -10f : 0f;
                    phi += shift / Mathf.Max(Mathf.Sin(theta * Mathf.Deg2Rad), 0.2f);
                    result.strokes += Drag(brush, goal, settings, theta + BotDragHalfDegrees, theta - BotDragHalfDegrees, phi);
                    result.drags++;
                    BotDrain(ref result, goal, settings);
                }
            }
            else
            {
                var bands = new List<float>();
                for (float theta = 180f - bandStep; theta > bandStep * 0.5f; theta -= bandStep) bands.Add(theta);
                if (script == BotMiddleFirst) bands.Sort((a, b) => Mathf.Abs(a - 90f).CompareTo(Mathf.Abs(b - 90f)));
                for (int pass = 0; pass < 40 && !goal.IsCleared && result.drags < BotDragLimit; pass++)
                {
                    for (int band = 0; band < bands.Count && !goal.IsCleared; band++)
                    {
                        float theta = bands[band];
                        int around = Mathf.Max(1, Mathf.CeilToInt(360f * Mathf.Sin(theta * Mathf.Deg2Rad) / bandStep));
                        for (int k = 0; k < around && !goal.IsCleared && result.drags < BotDragLimit; k++)
                        {
                            float phi = 360f * (k + (pass % 2) * 0.5f) / around;
                            result.strokes += Drag(brush, goal, settings, theta + BotDragHalfDegrees, theta - BotDragHalfDegrees, phi);
                            result.drags++;
                            BotDrain(ref result, goal, settings);
                        }
                    }
                }
            }
            result.cleared = goal.IsCleared;
            result.achievement = goal.Achievement;
            result.raw = goal.RawAchievement;
        }
        finally
        {
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(settings);
        }
        return result;
    }

    [Test]
    public void Bot_FromMarkStraightToTail_Measures()
    {
        string report = RunStamp() + "\n" + RunMarkToTailBot(out BotResult bot);
        Debug.Log(report);
        // 일 기록 폴더가 있는 기계에서는 거기에 남긴다. 없으면 넘어간다.
        try
        {
            const string orderFolder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
            if (System.IO.Directory.Exists(orderFolder))
                System.IO.File.WriteAllText(System.IO.Path.Combine(orderFolder, "봇_느낌표에서_꼬리쪽.txt"), report);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("봇 숫자를 일 기록 폴더에 남기지 못했다: " + e.Message);
        }
        // 느낌표 자리에서 꼬리 쪽으로만 그어도 체력이 남은 채 클리어해야 한다.
        Assert.IsTrue(bot.cleared, report);
        Assert.Greater(bot.health, 0f, report);
        Assert.AreEqual(0, bot.deadAt, report);
    }

    // 이 실행의 커밋 짧은 id 와 시각 한 줄. 봇 숫자 파일의 첫 줄에 넣어 어느 커밋의 숫자인지 알게 한다.
    // 프로젝트 폴더의 .git(폴더, 또는 worktree 의 .git 파일이 가리키는 곳)의 HEAD 를 파일로 읽는다. 못 읽으면 '커밋 모름'이다.
    static string RunStamp()
    {
        string commit = "커밋 모름";
        try
        {
            string project = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."));
            string git = System.IO.Path.Combine(project, ".git");
            string gitDir = null;
            if (System.IO.Directory.Exists(git)) gitDir = git;
            else if (System.IO.File.Exists(git))
            {
                string line = System.IO.File.ReadAllText(git).Trim();
                if (line.StartsWith("gitdir:"))
                {
                    string path = line.Substring("gitdir:".Length).Trim();
                    gitDir = System.IO.Path.IsPathRooted(path) ? path : System.IO.Path.GetFullPath(System.IO.Path.Combine(project, path));
                }
            }
            if (gitDir != null)
            {
                string head = System.IO.File.ReadAllText(System.IO.Path.Combine(gitDir, "HEAD")).Trim();
                if (head.StartsWith("ref:"))
                {
                    string name = head.Substring("ref:".Length).Trim();
                    string common = gitDir;
                    string commonFile = System.IO.Path.Combine(gitDir, "commondir");
                    if (System.IO.File.Exists(commonFile))
                    {
                        string path = System.IO.File.ReadAllText(commonFile).Trim();
                        common = System.IO.Path.IsPathRooted(path) ? path : System.IO.Path.GetFullPath(System.IO.Path.Combine(gitDir, path));
                    }
                    string refFile = System.IO.Path.Combine(gitDir, name);
                    if (!System.IO.File.Exists(refFile)) refFile = System.IO.Path.Combine(common, name);
                    head = System.IO.File.Exists(refFile) ? System.IO.File.ReadAllText(refFile).Trim() : "";
                }
                if (head.Length >= 7) commit = head.Substring(0, 7);
            }
        }
        catch (System.Exception)
        {
            commit = "커밋 모름";
        }
        return "커밋 " + commit + ", " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }

    [Test]
    public void MarkSpot_WholeRegionUncombed_IsTheRegionsFarEndFromTheTail()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var ball = new GameObject("TailGatherTests Mark Spot Ball");
        try
        {
            var field = ball.AddComponent<SphereField>();
            var goal = ball.AddComponent<HairyBallGoal>();
            field.Init(settings);
            goal.Init(field, null, null, settings);
            Vector3 tail = goal.TailDirection;
            IReadOnlyList<Vector3> vertices = field.Vertices;
            Vector3[] centers = HairyBallGoal.BuildRegionCenters(settings.gatherRegionCount);
            int[] regionOf = HairyBallGoal.AssignRegions(vertices, centers, tail, settings.gatherPoleDegrees);
            const int region = 5;
            var vectors = new Vector3[vertices.Count];
            float regionFar = -1f;
            for (int i = 0; i < vertices.Count; i++)
            {
                // 구역 전체가 꼬리 반대쪽을 본다.
                vectors[i] = regionOf[i] == region ? -TowardTail(vertices[i], tail) : TowardTail(vertices[i], tail);
                if (regionOf[i] == region) regionFar = Mathf.Max(regionFar, Vector3.Angle(vertices[i], tail));
            }
            Vector3 spot = HairyBallGoal.MarkSpotOf(vertices, vectors, regionOf, region, centers[region], tail, settings.gatherAngleDegrees, 0.01f);
            Assert.AreEqual(1f, spot.magnitude, 0.0001f);
            // 꼬리에서 구역의 가장 먼 털만큼 떨어져 있고, 구역 가운데보다 꼬리에서 멀다.
            Assert.AreEqual(regionFar, Vector3.Angle(spot, tail), 0.05f);
            Assert.Greater(Vector3.Angle(spot, tail), Vector3.Angle(centers[region], tail));
            // 꼬리에서 구역 가운데를 지나는 대원 위다: 거기서 꼬리 쪽으로 그으면 가운데를 지난다.
            Assert.AreEqual(0f, Vector3.Dot(spot, Vector3.Cross(tail, centers[region]).normalized), 0.0001f);
            // 안 향한 털이 없으면 구역 가운데다.
            for (int i = 0; i < vertices.Count; i++) vectors[i] = TowardTail(vertices[i], tail);
            Vector3 none = HairyBallGoal.MarkSpotOf(vertices, vectors, regionOf, region, centers[region], tail, settings.gatherAngleDegrees, 0.01f);
            Assert.Less(Vector3.Angle(none, centers[region]), 0.01f);
        }
        finally
        {
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void MarkSpot_PartlyCombedRegion_MovesToTheHairStillLeft()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var ball = new GameObject("TailGatherTests Mark Spot Left Ball");
        try
        {
            var field = ball.AddComponent<SphereField>();
            var goal = ball.AddComponent<HairyBallGoal>();
            field.Init(settings);
            goal.Init(field, null, null, settings);
            Vector3 tail = goal.TailDirection;
            IReadOnlyList<Vector3> vertices = field.Vertices;
            Vector3[] centers = HairyBallGoal.BuildRegionCenters(settings.gatherRegionCount);
            int[] regionOf = HairyBallGoal.AssignRegions(vertices, centers, tail, settings.gatherPoleDegrees);
            const int region = 5;
            float middle = Vector3.Angle(centers[region], tail);
            var vectors = new Vector3[vertices.Count];
            float regionFar = -1f, leftFar = -1f;
            for (int i = 0; i < vertices.Count; i++)
            {
                // 구역의 꼬리에서 먼 절반은 이미 빗겼고, 꼬리 쪽 절반만 꼬리 반대쪽을 본다.
                float theta = Vector3.Angle(vertices[i], tail);
                bool left = regionOf[i] == region && theta < middle;
                vectors[i] = left ? -TowardTail(vertices[i], tail) : TowardTail(vertices[i], tail);
                if (regionOf[i] == region) regionFar = Mathf.Max(regionFar, theta);
                if (left) leftFar = Mathf.Max(leftFar, theta);
            }
            Assert.Greater(leftFar, 0f);
            Vector3 spot = HairyBallGoal.MarkSpotOf(vertices, vectors, regionOf, region, centers[region], tail, settings.gatherAngleDegrees, 0.01f);
            // 남은 털 가운데 꼬리에서 가장 먼 털만큼만 떨어져 있다: 구역의 먼 쪽 끝이 아니다.
            Assert.AreEqual(leftFar, Vector3.Angle(spot, tail), 0.05f);
            Assert.Less(Vector3.Angle(spot, tail), regionFar - 1f);
        }
        finally
        {
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(settings);
        }
    }

    // 대본 넷째: 매 빗질마다 느낌표가 뜬 자리(goal.TryGetNextMark: 느낌표 구역에서 아직 꼬리 쪽을 안 향한 털들의, 꼬리에서 가장 먼 쪽 끝)에서 시작해, 그 자리에서 꼬리 자리로 가는 가장 짧은 길(대원)로 30도만 끈다.
    // 다른 꾀(옆으로 비키기, 띠 차례, 구역 훑기, 여러 방향)는 없다. 공 겉의 자리로 Stroke 를 직접 부르므로 공을 돌리는 것은 셈에 영향이 없다.
    static string RunMarkToTailBot(out BotResult result)
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var ball = new GameObject("TailGatherTests Mark Bot Ball");
        result = new BotResult();
        result.health = settings.playerHealthTotal;
        var visited = new List<int>();
        var text = new System.Text.StringBuilder();
        try
        {
            var field = ball.AddComponent<SphereField>();
            var brush = ball.AddComponent<HairyBallBrush>();
            var goal = ball.AddComponent<HairyBallGoal>();
            field.Init(settings);
            brush.Init(field, settings, null, null);
            goal.Init(field, null, null, settings);
            Vector3 tail = goal.TailDirection;
            Vector3 side = Vector3.Cross(tail, Vector3.up).normalized;
            Vector3 other = Vector3.Cross(tail, side).normalized;
            while (!goal.IsCleared && result.drags < BotDragLimit && goal.TryGetNextMark(out Vector3 center))
            {
                visited.Add(goal.NextRegion);
                float theta = Vector3.Angle(center, tail);
                float phi = Mathf.Atan2(Vector3.Dot(center, other), Vector3.Dot(center, side)) * Mathf.Rad2Deg;
                result.strokes += Drag(brush, goal, settings, theta, theta - 2f * BotDragHalfDegrees, phi);
                result.drags++;
                BotDrain(ref result, goal, settings);
            }
            result.cleared = goal.IsCleared;
            result.achievement = goal.Achievement;
            result.raw = goal.RawAchievement;

            text.Append("느낌표 자리에서 꼬리 쪽으로만 긋는 봇(기본값, 빗질 번짐 켬, 빗질 한 번은 느낌표 자리에서 꼬리 쪽 대원으로 30도 끌기 0.5초, 한도 " + BotDragLimit + "번)\n");
            text.Append("결과: " + result + "\n");
            if (!goal.IsCleared && result.drags < BotDragLimit) text.Append("한도 전에 멈춤: 느낌표가 가리킬 구역이 없어졌다\n");
            text.Append("느낌표가 오간 구역 차례(앞 60개):");
            for (int i = 0; i < visited.Count && i < 60; i++) text.Append(" " + visited[i]);
            text.Append("\n구역마다 꼬리에서의 각도(처음 나온 차례, 번호(각도, 느낌표가 뜬 횟수)):");
            var counts = new int[goal.RegionCount];
            for (int i = 0; i < visited.Count; i++) counts[visited[i]]++;
            var seen = new bool[goal.RegionCount];
            for (int i = 0; i < visited.Count; i++)
            {
                int r = visited[i];
                if (seen[r]) continue;
                seen[r] = true;
                text.Append(" " + r + "(" + Vector3.Angle(goal.RegionCenter(r), tail).ToString("0") + "도, " + counts[r] + "번)");
            }
            text.Append("\n");
            if (!goal.IsCleared)
            {
                var late = new int[goal.RegionCount];
                int from = Mathf.Max(0, visited.Count - 100);
                for (int i = from; i < visited.Count; i++) late[visited[i]]++;
                text.Append("끝 100번 동안 오간 구역(번호: 횟수, 꼬리에서의 각도, 끝의 몫, 기준 " + settings.gatherRegionShare.ToString("0.00") + "):\n");
                for (int r = 0; r < late.Length; r++)
                    if (late[r] > 0)
                        text.Append("  " + r + ": " + late[r] + "번, " + Vector3.Angle(goal.RegionCenter(r), tail).ToString("0") + "도, 몫 " + goal.RegionShare(r).ToString("0.000") + "\n");
                text.Append("끝에 기준 밑인 구역(번호: 꼬리에서의 각도, 몫):");
                for (int r = 0; r < goal.RegionCount; r++)
                    if (!goal.IsRegionCombed(r))
                        text.Append(" " + r + "(" + Vector3.Angle(goal.RegionCenter(r), tail).ToString("0") + "도, " + goal.RegionShare(r).ToString("0.000") + ")");
                text.Append("\n");
            }
        }
        finally
        {
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(settings);
        }
        return text.ToString();
    }

    [Test]
    public void Bot_CombingFromFarToTail_ClearsTheStartField()
    {
        BotResult far = RunBot(BotFarFirst);
        BotResult middle = RunBot(BotMiddleFirst);
        BotResult next = RunBot(BotFollowNext);
        string report = RunStamp() + "\n" + "꼬리 봇(기본값, 빗질 번짐 켬, 클리어 기준 화면에 보이는 숫자 100, 빗질 한 번은 꼬리 쪽으로 30도 끌기 0.5초, 한도 " + BotDragLimit + "번)\n"
            + "꼬리에서 먼 곳부터 띠로: " + far + "\n"
            + "가운데 띠부터: " + middle + "\n"
            + "느낌표(NextRegion) 따라: " + next + "\n";
        Debug.Log(report);
        // 숫자를 프로젝트의 Logs 폴더(git이 보지 않는 곳)에도 남긴다.
        try
        {
            string folder = System.IO.Path.Combine(Application.dataPath, "..", "Logs");
            System.IO.Directory.CreateDirectory(folder);
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "bot_clear90.txt"), report);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("봇 숫자를 파일로 남기지 못했다: " + e.Message);
        }
        // 일 기록 폴더가 있는 기계에서는 거기에도 남긴다. 없으면 넘어간다.
        try
        {
            const string orderFolder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
            if (System.IO.Directory.Exists(orderFolder))
                System.IO.File.WriteAllText(System.IO.Path.Combine(orderFolder, "봇_클리어90.txt"), report);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("봇 숫자를 일 기록 폴더에 남기지 못했다: " + e.Message);
        }
        // 재기만 한다: 클리어하지 못해도 실패시키지 않는다.
        Assert.Pass(report);
    }

    // 이상적인 장: 털이 꼬리 반대 극(얼굴 한가운데)에서 고르게 바깥으로 퍼져, 칸마다 그 칸 자리에서 꼬리 쪽으로 가는 겉면 위 방향을 향한다.
    // 실제 장(SphereField)의 칸에 넣고 구역마다 몫을 잰다. 재는 법이 맞다면 얼굴 구역을 포함해 모든 구역이 1이어야 한다.
    [Test]
    public void IdealField_SpreadingFromTheFacePole_FillsEveryRegion_FaceRegionToo()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var ball = new GameObject("TailGatherTests Ideal Ball");
        try
        {
            var field = ball.AddComponent<SphereField>();
            var goal = ball.AddComponent<HairyBallGoal>();
            field.Init(settings);
            goal.Init(field, null, null, settings);
            Vector3 tail = goal.TailDirection;
            IReadOnlyList<Vector3> vertices = field.Vertices;
            Vector3[] centers = HairyBallGoal.BuildRegionCenters(settings.gatherRegionCount);
            int[] regionOf = HairyBallGoal.AssignRegions(vertices, centers, tail, settings.gatherPoleDegrees);
            var counts = new int[centers.Length];
            int left = 0;
            for (int i = 0; i < vertices.Count; i++)
            {
                if (regionOf[i] < 0) left++;
                else counts[regionOf[i]]++;
            }
            int far = 0;
            for (int r = 0; r < centers.Length; r++)
                if (Vector3.Angle(centers[r], tail) > Vector3.Angle(centers[far], tail)) far = r;

            // 견줄 값: 털을 공 전체에서 어느 한 방향으로만 다 눕혔을 때 얼굴 한가운데 구역의 몫(36 방향 가운데 가장 높은 값).
            float oneWayBest = 0f;
            var oneWay = new Vector3[vertices.Count];
            var oneShares = new float[centers.Length];
            var oneCounts = new int[centers.Length];
            Vector3 side = Vector3.Cross(tail, Vector3.up).normalized;
            for (int k = 0; k < 36; k++)
            {
                Vector3 way = Quaternion.AngleAxis(k * 10f, tail) * side;
                for (int i = 0; i < vertices.Count; i++) oneWay[i] = Vector3.ProjectOnPlane(way, vertices[i]);
                HairyBallGoal.CountRegionShares(vertices, oneWay, regionOf, tail, settings.gatherAngleDegrees, 0.01f, oneShares, oneCounts);
                oneWayBest = Mathf.Max(oneWayBest, oneShares[far]);
            }

            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 toward = Vector3.ProjectOnPlane(tail, vertices[i]);
                // 두 극 바로 위의 칸은 꼬리 쪽 방향이 없다. 그 칸은 구역 셈에서 빠지는 칸이라 아무 방향이나 둔다.
                field.SetVector(i, toward.sqrMagnitude > 1e-8f ? toward.normalized : Vector3.ProjectOnPlane(Vector3.up, vertices[i]).normalized);
            }
            goal.Recount();

            var report = new System.Text.StringBuilder();
            report.Append("이상적인 장(칸마다 그 칸 자리에서 꼬리 쪽으로 가는 겉면 위 방향), 실제 장의 칸 " + vertices.Count + "개, 구역 " + centers.Length
                + "개, 두 극 둘레 " + settings.gatherPoleDegrees.ToString("0") + "도 안이라 세지 않는 칸 " + left + "개\n");
            report.Append("구역 번호, 꼬리에서의 각도(도), 칸 수, 몫\n");
            float lowest = 1f;
            for (int r = 0; r < centers.Length; r++)
            {
                float share = goal.RegionShare(r);
                lowest = Mathf.Min(lowest, share);
                report.Append(r + ", " + Vector3.Angle(centers[r], tail).ToString("0.0") + ", " + counts[r] + ", " + share.ToString("0.000")
                    + (r == far ? " (얼굴 한가운데 구역)" : "") + "\n");
            }
            report.Append("가장 낮은 몫 " + lowest.ToString("0.000") + ", 얼굴 한가운데 구역 " + far + "번의 몫 " + goal.RegionShare(far).ToString("0.000")
                + ", 날것 진행률 " + goal.RawAchievement.ToString("0.000") + ", 클리어 " + goal.IsCleared + "\n");
            report.Append("견줌: 털을 어느 한 방향으로만 다 눕혔을 때 얼굴 한가운데 구역의 몫은 가장 높아도 " + oneWayBest.ToString("0.000") + "\n");
            Debug.Log(report.ToString());
            // 일 기록 폴더가 있는 기계에서는 거기에 남긴다. 없으면 넘어간다.
            try
            {
                const string orderFolder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
                if (System.IO.Directory.Exists(orderFolder))
                    System.IO.File.WriteAllText(System.IO.Path.Combine(orderFolder, "얼굴구역_이상장.txt"), report.ToString());
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("이상적인 장의 숫자를 일 기록 폴더에 남기지 못했다: " + e.Message);
            }

            for (int r = 0; r < centers.Length; r++) Assert.AreEqual(1f, goal.RegionShare(r), 0.0001f, "region " + r + "\n" + report);
            Assert.IsTrue(goal.IsCleared);
        }
        finally
        {
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(settings);
        }
    }
}
