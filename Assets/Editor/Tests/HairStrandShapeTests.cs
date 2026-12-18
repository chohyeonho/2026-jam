// 털 한 올이 휘는 꼴의 셈(HairStrandShape)을 확인한다. 한 올은 마디가 셋 이상이고, 가운데 마디가 뿌리와 끝을 잇는 직선에서 벗어나 있다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class HairStrandShapeTests
{
    // 표면에 누운 올: 법선은 위, 올은 앞으로 뻗고 끝이 조금 들린다.
    static readonly Vector3 Root = new Vector3(0f, 1f, 0f);
    static readonly Vector3 Normal = Vector3.up;
    static readonly Vector3 Reach = new Vector3(0f, 0.02f, 0.075f);

    static float DistanceFromLine(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = (b - a).normalized;
        Vector3 ap = p - a;
        return (ap - ab * Vector3.Dot(ap, ab)).magnitude;
    }

    [Test]
    public void HairStrand_HasThreeOrMoreRows()
    {
        Assert.GreaterOrEqual(HairStrandShape.Rows, 3);
        Assert.AreEqual(0f, HairStrandShape.U(0));
        Assert.AreEqual(1f, HairStrandShape.U(HairStrandShape.Rows - 1));
    }

    [Test]
    public void HairStrand_MiddleNodeLeavesStraightLine()
    {
        Vector3 root = HairStrandShape.Node(Root, Reach, Vector3.zero, Normal, 0f);
        Vector3 tip = HairStrandShape.Node(Root, Reach, Vector3.zero, Normal, 1f);
        for (int r = 1; r < HairStrandShape.Rows - 1; r++)
        {
            Vector3 p = HairStrandShape.Node(Root, Reach, Vector3.zero, Normal, HairStrandShape.U(r));
            Assert.Greater(DistanceFromLine(p, root, tip), Reach.magnitude * 0.05f, "row " + r);
            // 호는 법선 쪽으로 들린다: 뿌리는 서고 끝은 눕는다.
            Vector3 straight = Vector3.Lerp(root, tip, HairStrandShape.U(r));
            Assert.Greater(Vector3.Dot(p - straight, Normal), 0f, "row " + r);
        }
    }

    [Test]
    public void HairStrand_RootAndTipStayWhereStraightStrandHasThem()
    {
        Vector3 bend = new Vector3(0.01f, 0f, 0f);
        Assert.Less(Vector3.Distance(Root, HairStrandShape.Node(Root, Reach, bend, Normal, 0f)), 1e-6f);
        Assert.Less(Vector3.Distance(Root + Reach + bend, HairStrandShape.Node(Root, Reach, bend, Normal, 1f)), 1e-6f);
    }

    [Test]
    public void HairStrand_AllNodesAreFinite()
    {
        // 길이 0인 올, 법선과 나란히 선 올, 보통 올.
        Vector3[] reaches = { Vector3.zero, Normal * 0.1f, Reach, -Reach };
        foreach (Vector3 reach in reaches)
        {
            for (int r = 0; r < HairStrandShape.Rows; r++)
            {
                Vector3 p = HairStrandShape.Node(Root, reach, new Vector3(0.005f, 0f, 0f), Normal, HairStrandShape.U(r));
                Assert.IsTrue(float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z), reach + " row " + r);
            }
        }
    }
}
