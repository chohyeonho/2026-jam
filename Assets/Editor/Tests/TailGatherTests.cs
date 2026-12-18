// 꼬리 달성도 셈(HairyBallGoal.GatheredShare, AchievementFor)을 확인한다: 털이 꼬리 자리로 모인 정도를 따라 오르는지, 그 값으로 정리가 끝나는지.
using System.Collections.Generic;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailGatherTests
{
    const int PointCount = 600;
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

    static float Achievement(float share) =>
        HairyBallGoal.AchievementFor(share, HairyBallGoal.DefaultZeroShare, HairyBallGoal.DefaultFullShare);

    [Test]
    public void AllTowardTail_Is100()
    {
        List<Vector3> points = Points();
        var vectors = new List<Vector3>();
        // 길이는 제각각이어도 방향만 본다.
        for (int i = 0; i < points.Count; i++) vectors.Add(TowardTail(points[i], Tail) * (0.2f + (i % 7) * 0.3f));
        float share = HairyBallGoal.GatheredShare(points, vectors, Tail);
        Assert.AreEqual(1f, share, 0.001f);
        Assert.AreEqual(1f, Achievement(share));
    }

    [Test]
    public void AllAwayFromTail_IsZero()
    {
        List<Vector3> points = Points();
        var vectors = new List<Vector3>();
        for (int i = 0; i < points.Count; i++) vectors.Add(-TowardTail(points[i], Tail));
        float share = HairyBallGoal.GatheredShare(points, vectors, Tail);
        Assert.AreEqual(0f, share, 0.0001f);
        Assert.AreEqual(0f, Achievement(share));
    }

    [Test]
    public void Scattered_IsLow()
    {
        List<Vector3> points = Points();
        var vectors = new List<Vector3>();
        var random = new System.Random(12345);
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 toward = TowardTail(points[i], Tail);
            float angle = (float)(random.NextDouble() * 360.0);
            vectors.Add(Quaternion.AngleAxis(angle, points[i]) * toward);
        }
        float share = HairyBallGoal.GatheredShare(points, vectors, Tail);
        // 아무렇게나 흩어진 털은 1/π(약 0.32)쯤이다.
        Assert.AreEqual(1f / Mathf.PI, share, 0.06f, "share " + share);
        Assert.LessOrEqual(Achievement(share), 0.05f);
    }

    [Test]
    public void MoreHairTowardTail_RisesMonotonically()
    {
        List<Vector3> points = Points();
        float lastShare = -1f, lastAchievement = -1f;
        for (int step = 0; step <= 10; step++)
        {
            var vectors = new List<Vector3>();
            // 점을 고르게 섞어(i * 7 % 10) step/10만큼은 꼬리 쪽, 나머지는 반대쪽을 본다.
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 toward = TowardTail(points[i], Tail);
                vectors.Add(i * 7 % 10 < step ? toward : -toward);
            }
            float share = HairyBallGoal.GatheredShare(points, vectors, Tail);
            float achievement = Achievement(share);
            Assert.Greater(share, lastShare, "step " + step);
            Assert.GreaterOrEqual(achievement, lastAchievement, "step " + step);
            Assert.AreEqual(step / 10f, share, 0.01f, "step " + step);
            lastShare = share;
            lastAchievement = achievement;
        }
        Assert.AreEqual(0f, Achievement(0f));
        Assert.AreEqual(1f, lastAchievement);
    }

    [Test]
    public void AchievementFor_IsStraightBetweenThresholds()
    {
        Assert.AreEqual(0f, HairyBallGoal.AchievementFor(0.1f, 0.4f, 0.8f));
        Assert.AreEqual(0f, HairyBallGoal.AchievementFor(0.4f, 0.4f, 0.8f), 0.0001f);
        Assert.AreEqual(0.25f, HairyBallGoal.AchievementFor(0.5f, 0.4f, 0.8f), 0.0001f);
        Assert.AreEqual(0.5f, HairyBallGoal.AchievementFor(0.6f, 0.4f, 0.8f), 0.0001f);
        Assert.AreEqual(1f, HairyBallGoal.AchievementFor(0.8f, 0.4f, 0.8f), 0.0001f);
        Assert.AreEqual(1f, HairyBallGoal.AchievementFor(1f, 0.4f, 0.8f));
        // 처음 장이 설정 문턱보다 낮으면 처음 장의 몫이 0%다.
        Assert.AreEqual(0.3f, HairyBallGoal.ZeroShareFor(0.4f, 0.3f), 0.0001f);
        Assert.AreEqual(0.4f, HairyBallGoal.ZeroShareFor(0.4f, 0.6f), 0.0001f);
    }

    [Test]
    public void ZeroLengthHair_CountsAsZero_AndBadInputIsZero()
    {
        List<Vector3> points = Points();
        var vectors = new List<Vector3>();
        for (int i = 0; i < points.Count; i++) vectors.Add(i % 2 == 0 ? TowardTail(points[i], Tail) : Vector3.zero);
        Assert.AreEqual(0.5f, HairyBallGoal.GatheredShare(points, vectors, Tail), 0.01f);
        Assert.AreEqual(0f, HairyBallGoal.GatheredShare(null, vectors, Tail));
        Assert.AreEqual(0f, HairyBallGoal.GatheredShare(points, null, Tail));
        Assert.AreEqual(0f, HairyBallGoal.GatheredShare(points, vectors, Vector3.zero));
    }

    [Test]
    public void Goal_StartsAtZero_RisesWithCombing_AndClearsAt100()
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

            // 처음 장(축 둘레로 도는 털)은 0%에서 시작하고, 다 된 것과는 멀다.
            Assert.AreEqual(0f, goal.Achievement, 0.0001f, "start share " + goal.Gathered);
            Assert.IsFalse(goal.IsCleared);
            Assert.Less(goal.Gathered, settings.gatherFullShare - 0.2f, "start share " + goal.Gathered);

            // 꼬리 자리에 가까운 쪽부터 털을 꼬리 쪽으로 빗어 간다: 달성도가 내려가지 않고 오른다.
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
            Assert.Less(last, 1f, "share " + goal.Gathered);
            Assert.IsFalse(goal.IsCleared);

            // 모두 빗으면 100%이고 그때 정리가 끝난다. 꼬리도 끝까지 자란다.
            int cleared = 0, popped = 0;
            goal.Cleared += () => cleared++;
            goal.TailPopped += (position, direction) => popped++;
            for (int i = 0; i < vertices.Count; i++) field.SetVector(i, TowardTail(vertices[i], tail));
            goal.Recount();
            Assert.AreEqual(1f, goal.Achievement);
            Assert.IsTrue(goal.IsCleared);
            Assert.AreEqual(1, cleared);
            Assert.AreEqual("꼬리 100%\n정리 끝", ZeroHud.FormatGoal(goal.Achievement, goal.IsCleared));
            for (int i = 0; i < 600; i++) goal.Tick(1f / 60f);
            Assert.AreEqual(1f, goal.TailShown);
            Assert.AreEqual(1, popped);

            // 끝난 뒤에는 다시 흩어도 그대로다.
            for (int i = 0; i < vertices.Count; i++) field.SetVector(i, -TowardTail(vertices[i], tail));
            goal.Recount();
            Assert.AreEqual(1f, goal.Achievement);
            Assert.AreEqual(1, cleared);
        }
        finally
        {
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(settings);
        }
    }
}
