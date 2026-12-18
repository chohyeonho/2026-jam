// 방향 획의 셈(DirectionStrokeLogic)을 확인한다. 빗지 않은 획(m = 1)은 더 짧고 제각각이고, 빗은 획(m = 0)은 장 쪽으로 가지런히 눕고 더 길다. 획은 띄엄띄엄 굵어 올 하나하나가 읽힌다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class DirectionStrokeLogicTests
{
    // 가짜 장: y축 둘레를 도는 맴돌이.
    static Vector3 Swirl(Vector3 p) => Vector3.Cross(Vector3.up, p);

    static float TrunkLength(Vector3[] nodes)
    {
        float sum = 0f;
        for (int k = 1; k < DirectionStrokeLogic.TrunkNodes; k++) sum += Vector3.Distance(nodes[k - 1], nodes[k]);
        return sum;
    }

    [Test]
    public void MessyStroke_IsShorterThanCombedStroke()
    {
        var messy = new Vector3[DirectionStrokeLogic.NodesPerStroke];
        var combed = new Vector3[DirectionStrokeLogic.NodesPerStroke];
        for (int stroke = 0; stroke < 20; stroke++)
        {
            DirectionStrokeLogic.Build(stroke, Vector3.right, 1f, Swirl, null, messy, 0);
            DirectionStrokeLogic.Build(stroke, Vector3.right, 0f, Swirl, null, combed, 0);
            Assert.Less(TrunkLength(messy), TrunkLength(combed), "stroke " + stroke);
            Assert.Less(DirectionStrokeLogic.Length(1f, stroke), DirectionStrokeLogic.Length(0f, stroke));
        }
    }

    [Test]
    public void CombedStroke_FollowsField()
    {
        var nodes = new Vector3[DirectionStrokeLogic.NodesPerStroke];
        int count = DirectionStrokeLogic.Build(3, Vector3.right, 0f, Swirl, null, nodes, 0);
        Assert.AreEqual(DirectionStrokeLogic.TrunkNodes, count);
        for (int k = 1; k < count; k++)
        {
            Vector3 step = (nodes[k] - nodes[k - 1]).normalized;
            Vector3 flow = Swirl(nodes[k - 1].normalized).normalized;
            Assert.Greater(Vector3.Dot(step, flow), 0.98f, "node " + k);
            // 맴돌이를 따라가니 적도(y = 0)를 벗어나지 않는다.
            Assert.AreEqual(0f, nodes[k].y, 1e-3f);
        }
        // 가지런한 획에는 가지가 없다.
        Assert.AreEqual(0f, Vector3.Distance(nodes[DirectionStrokeLogic.TrunkNodes], nodes[DirectionStrokeLogic.TrunkNodes + 1]), 1e-6f);
    }

    [Test]
    public void CombedStroke_BendsWithFieldAtItsMiddle()
    {
        // 뿌리에서 10도 떨어진 축 둘레를 도는 장: 획 길이 안에서 방향이 눈에 띄게 돈다.
        Vector3 axis = Quaternion.AngleAxis(10f, Vector3.forward) * Vector3.right;
        int reads = 0;
        System.Func<Vector3, Vector3> tight = p => { reads++; return Vector3.Cross(axis, p); };
        var nodes = new Vector3[DirectionStrokeLogic.NodesPerStroke];
        int count = DirectionStrokeLogic.Build(3, Vector3.right, 0f, tight, null, nodes, 0);
        Assert.AreEqual(DirectionStrokeLogic.TrunkNodes, count);
        // 장은 획당 두 번만 읽는다(뿌리와 가운데).
        Assert.AreEqual(2, reads);
        int mid = DirectionStrokeLogic.MidNode;
        Vector3 first = (nodes[1] - nodes[0]).normalized;
        Vector3 after = (nodes[mid + 1] - nodes[mid]).normalized;
        Vector3 flow = Vector3.Cross(axis, nodes[mid].normalized).normalized;
        // 뒤 절반은 가운데 자리의 장을 따르고, 앞 절반과는 방향이 다르다(곧은 획이 아니다).
        Assert.Greater(Vector3.Dot(after, flow), 0.98f);
        Assert.Greater(Vector3.Angle(first, after), 3f);
        Assert.Greater(Vector3.Dot(after, flow), Vector3.Dot(first, flow));

        // 뒤섞인 획(m = 1)은 장을 뿌리에서 한 번만 읽는다.
        reads = 0;
        DirectionStrokeLogic.Build(3, Vector3.right, 1f, tight, null, nodes, 0);
        Assert.AreEqual(1, reads);
    }

    [Test]
    public void MessyNeighbours_PointDifferentWays()
    {
        var nodes = new Vector3[DirectionStrokeLogic.NodesPerStroke];
        var directions = new Vector3[8];
        for (int stroke = 0; stroke < directions.Length; stroke++)
        {
            DirectionStrokeLogic.Build(stroke, Vector3.right, 1f, Swirl, null, nodes, 0);
            directions[stroke] = (nodes[1] - nodes[0]).normalized;
        }
        int different = 0;
        for (int i = 1; i < directions.Length; i++)
            if (Vector3.Angle(directions[i - 1], directions[i]) > 5f) different++;
        Assert.GreaterOrEqual(different, 5);
    }

    [Test]
    public void OnlyTouchedStrokes_GetCombed()
    {
        Vector3[] roots = DirectionStrokeLogic.FibonacciPoints(80);
        var mess = new float[roots.Length];
        var combed = new bool[roots.Length];
        for (int i = 0; i < mess.Length; i++) mess[i] = 1f;
        const float radius = 0.4f;
        Vector3 point = roots[10];

        int touched = DirectionStrokeLogic.Touch(roots, combed, point, radius);
        Assert.Greater(touched, 0);
        Assert.Less(touched, roots.Length);
        Assert.IsTrue(DirectionStrokeLogic.Step(mess, combed, false, DirectionStrokeLogic.CombSeconds * 0.5f));
        Assert.AreEqual(0.5f, mess[10], 1e-4f);
        DirectionStrokeLogic.Step(mess, combed, false, DirectionStrokeLogic.CombSeconds);
        for (int i = 0; i < roots.Length; i++)
        {
            bool inside = Vector3.Angle(roots[i], point) * Mathf.Deg2Rad <= radius - 1e-3f;
            bool outside = Vector3.Angle(roots[i], point) * Mathf.Deg2Rad >= radius + 1e-3f;
            if (inside) Assert.AreEqual(0f, mess[i], 1e-6f, "root " + i);
            if (outside) Assert.AreEqual(1f, mess[i], 1e-6f, "root " + i);
        }

        // 끝 조건이 차면 남은 획도 ClearSeconds에 걸쳐 가지런해진다.
        DirectionStrokeLogic.Step(mess, combed, true, DirectionStrokeLogic.ClearSeconds);
        for (int i = 0; i < roots.Length; i++) Assert.AreEqual(0f, mess[i], 1e-6f, "root " + i);
        Assert.IsFalse(DirectionStrokeLogic.Step(mess, combed, true, 0.1f));
    }

    [Test]
    public void FastDrag_CombsStrokesBetweenTwoPoints()
    {
        // 빗 반경(0.15)보다 훨씬 먼 두 자리(1 라디안) 사이를 한 프레임에 끌었다. 가운데의 획도 빗겨야 한다.
        const float radius = 0.15f;
        Vector3 from = Vector3.right;
        Vector3 to = Quaternion.AngleAxis(Mathf.Rad2Deg * 1f, Vector3.up) * Vector3.right;
        Vector3 middle = Vector3.Slerp(from, to, 0.5f);
        Vector3 quarter = Vector3.Slerp(from, to, 0.25f);
        Vector3[] roots = { from, to, middle, quarter, Vector3.up, -Vector3.right };

        // 이번 자리 한 점만 보면 가운데 획은 빗기지 않는다.
        var onePoint = new bool[roots.Length];
        DirectionStrokeLogic.Touch(roots, onePoint, to, radius);
        Assert.IsFalse(onePoint[2]);

        var combed = new bool[roots.Length];
        int touched = DirectionStrokeLogic.TouchArc(roots, combed, from, to, radius);
        Assert.AreEqual(4, touched);
        Assert.IsTrue(combed[0]);
        Assert.IsTrue(combed[1]);
        Assert.IsTrue(combed[2], "middle");
        Assert.IsTrue(combed[3], "quarter");
        // 호에서 벗어난 획은 그대로다.
        Assert.IsFalse(combed[4]);
        Assert.IsFalse(combed[5]);

        // 너무 먼 두 자리는 끌어 온 것이 아니라 건너뛴 것이라 이번 자리만 칠한다.
        Vector3 far = Quaternion.AngleAxis(Mathf.Rad2Deg * (DirectionStrokeLogic.MaxArcRadians + 0.3f), Vector3.up) * Vector3.right;
        Vector3 farMiddle = Vector3.Slerp(from, far, 0.5f);
        Vector3[] farRoots = { from, far, farMiddle };
        var farCombed = new bool[farRoots.Length];
        Assert.AreEqual(1, DirectionStrokeLogic.TouchArc(farRoots, farCombed, from, far, radius));
        Assert.IsTrue(farCombed[1]);
        Assert.IsFalse(farCombed[2]);
    }

    [Test]
    public void Strokes_AreReadableAsSeparateStrokes()
    {
        // 공 반지름이 가로 240칸 격자에서 45칸쯤이다. 획 하나가 올로 읽히려면 굵기가 한 칸 반을 넘고, 끝도 한 칸을 넘고, 길이가 다섯 칸을 넘어야 한다.
        const float cell = 1f / 45f;
        Assert.Greater(DirectionStrokeLogic.HalfWidth(0f) * 2f, cell * 1.5f);
        Assert.Greater(DirectionStrokeLogic.HalfWidth(1f) * 2f, cell);
        Assert.Less(DirectionStrokeLogic.HalfWidth(1f), DirectionStrokeLogic.HalfWidth(0f));
        // 획이 서로 붙어 뭉개지지 않는다: 모든 획이 가장 긴 빗은 획이어도 겉넓이(4 파이)의 절반을 덮지 못한다.
        float covered = DirectionStrokeLogic.DefaultCount * DirectionStrokeLogic.CombedLengthMax * DirectionStrokeLogic.Width;
        Assert.Less(covered, 4f * Mathf.PI / 2f);
        var nodes = new Vector3[DirectionStrokeLogic.NodesPerStroke];
        int branched = 0;
        for (int stroke = 0; stroke < 60; stroke++)
        {
            Assert.GreaterOrEqual(DirectionStrokeLogic.Length(1f, stroke), cell * 5f);
            Assert.GreaterOrEqual(DirectionStrokeLogic.Length(0f, stroke), DirectionStrokeLogic.CombedLengthMin - 1e-6f);
            Assert.LessOrEqual(DirectionStrokeLogic.Length(0f, stroke), DirectionStrokeLogic.CombedLengthMax + 1e-6f);
            // 빗지 않은 획 가운데 몇은 끝이 둘로 갈라진다(가지의 두 마디가 다른 점).
            DirectionStrokeLogic.Build(stroke, Vector3.right, 1f, Swirl, null, nodes, 0);
            if (Vector3.Distance(nodes[DirectionStrokeLogic.TrunkNodes], nodes[DirectionStrokeLogic.TrunkNodes + 1]) > 1e-4f) branched++;
            // 빗지 않은 획의 끝은 빗은 획의 끝보다 높이 들려, 윤곽 밖으로 한 칸 넘게 나온다.
            float messyTip = nodes[DirectionStrokeLogic.TrunkNodes - 1].magnitude;
            Assert.Greater(messyTip, 1f + DirectionStrokeLogic.SurfaceLift + cell);
            DirectionStrokeLogic.Build(stroke, Vector3.right, 0f, Swirl, null, nodes, 0);
            Assert.Greater(messyTip, nodes[DirectionStrokeLogic.TrunkNodes - 1].magnitude);
            // 빗은 획에는 가지가 없다.
            Assert.AreEqual(0f, Vector3.Distance(nodes[DirectionStrokeLogic.TrunkNodes], nodes[DirectionStrokeLogic.TrunkNodes + 1]), 1e-6f);
        }
        Assert.Greater(branched, 5);
        Assert.Less(branched, 40);
        // 정점색 r에 넣는 값: 뿌리 0, 끝 1.
        Assert.AreEqual(0f, DirectionStrokeLogic.Along(0), 1e-6f);
        Assert.AreEqual(1f, DirectionStrokeLogic.Along(DirectionStrokeLogic.TrunkNodes - 1), 1e-6f);
    }

    [Test]
    public void AllNodes_AreFinite()
    {
        Vector3[] roots = DirectionStrokeLogic.FibonacciPoints(DirectionStrokeLogic.DefaultCount);
        var nodes = new Vector3[DirectionStrokeLogic.NodesPerStroke];
        float[] values = { 0f, 0.5f, 1f };
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < roots.Length; i++)
            {
                for (int m = 0; m < values.Length; m++)
                {
                    // 두 번째 바퀴는 장이 어디서나 0인 때다.
                    if (pass == 0) DirectionStrokeLogic.Build(i, roots[i], values[m], Swirl, null, nodes, 0);
                    else DirectionStrokeLogic.Build(i, roots[i], values[m], p => Vector3.zero, null, nodes, 0);
                    for (int k = 0; k < nodes.Length; k++)
                    {
                        Assert.IsFalse(float.IsNaN(nodes[k].x) || float.IsNaN(nodes[k].y) || float.IsNaN(nodes[k].z), "stroke " + i);
                        Assert.IsFalse(float.IsInfinity(nodes[k].x) || float.IsInfinity(nodes[k].y) || float.IsInfinity(nodes[k].z), "stroke " + i);
                        Assert.Less(nodes[k].magnitude, 1.2f);
                        Assert.Greater(nodes[k].magnitude, 1f);
                    }
                }
            }
        }
    }
}
