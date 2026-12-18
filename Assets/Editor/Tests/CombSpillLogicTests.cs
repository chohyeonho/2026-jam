// 빗질이 둘레 털을 미는 셈(CombSpillLogic)과, 그 때문에 빗는 차례가 뜻을 갖는지를 확인한다.
// 차례 시험의 비율(털이 한 점 쪽 45도 안을 향한 정점의 몫)은 여기 도우미로 직접 센다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class CombSpillLogicTests
{
    const float Radius = 0.35f;
    const float Reach = 1.5f;
    const float Strength = 0.3f;
    const float SideRatio = 0.5f;

    static readonly Vector3 Center = Vector3.forward;
    static readonly Vector3 Drag = Vector3.right;

    // 빗 자리에서 끄는 방향 기준 bearing(도, 0이 바로 앞, 왼쪽이 +)으로 각거리 distance(라디안)만큼 떨어진 점.
    static Vector3 PointAt(float bearingDegrees, float distance)
    {
        Vector3 t = Drag.normalized;
        Vector3 left = Vector3.Cross(Center, t);
        float b = bearingDegrees * Mathf.Deg2Rad;
        Vector3 u = Mathf.Cos(b) * t + Mathf.Sin(b) * left;
        return (Mathf.Cos(distance) * Center + Mathf.Sin(distance) * u).normalized;
    }

    static float WeightAt(float bearingDegrees, float distance, float strength = Strength, bool enabled = true)
    {
        return CombSpillLogic.Weight(Center, Drag, PointAt(bearingDegrees, distance), Radius, Reach, strength, SideRatio, enabled, out _);
    }

    [Test]
    public void PointAhead_IsDisturbed()
    {
        Assert.Greater(WeightAt(0f, Radius), 0.25f);
        Assert.Greater(WeightAt(30f, Radius * 1.2f), 0f);
    }

    [Test]
    public void PointBehind_IsNotDisturbed()
    {
        Assert.AreEqual(0f, WeightAt(180f, Radius));
        Assert.AreEqual(0f, WeightAt(150f, Radius));
        Assert.AreEqual(0f, WeightAt(-135f, Radius * 1.2f));
    }

    [Test]
    public void PointAtSide_GetsSideRatioOfFront()
    {
        float front = WeightAt(0f, Radius);
        float side = WeightAt(90f, Radius);
        Assert.AreEqual(front * SideRatio, side, 1e-3f);
    }

    [Test]
    public void OutsideReach_IsZero()
    {
        Assert.AreEqual(0f, WeightAt(0f, Radius * Reach + 0.01f));
        Assert.AreEqual(0f, WeightAt(60f, Radius * 2.5f));
        Assert.Greater(WeightAt(0f, Radius * Reach - 0.05f), 0f);
    }

    [Test]
    public void TurnedOff_IsZero()
    {
        Assert.AreEqual(0f, WeightAt(0f, Radius, Strength, false));
        Assert.AreEqual(0f, WeightAt(0f, Radius, 0f, true));
    }

    [Test]
    public void MoreStrength_DisturbsMore()
    {
        float weak = WeightAt(20f, Radius, 0.2f);
        float strong = WeightAt(20f, Radius, 0.5f);
        Assert.Greater(strong, weak);

        // 같은 털이 세기가 클수록 끄는 방향에서 더 돌아가고 더 짧아진다.
        Vector3 point = PointAt(20f, Radius);
        Vector3 lying = Vector3.ProjectOnPlane(Drag, point).normalized;
        CombSpillLogic.Weight(Center, Drag, point, Radius, Reach, 0.5f, SideRatio, true, out Vector3 push);
        Vector3 afterWeak = CombSpillLogic.Disturb(lying, push, weak, 1f);
        Vector3 afterStrong = CombSpillLogic.Disturb(lying, push, strong, 1f);
        Assert.Greater(Vector3.Angle(lying, afterStrong), Vector3.Angle(lying, afterWeak));
        Assert.Less(afterStrong.magnitude, afterWeak.magnitude);
    }

    [Test]
    public void Push_IsSidewaysOnThePointsSide_AndTangent()
    {
        Vector3 left = Vector3.Cross(Center, Drag.normalized);
        Vector3 leftPoint = PointAt(40f, Radius);
        Vector3 rightPoint = PointAt(-40f, Radius);
        CombSpillLogic.Weight(Center, Drag, leftPoint, Radius, Reach, Strength, SideRatio, true, out Vector3 pushLeft);
        CombSpillLogic.Weight(Center, Drag, rightPoint, Radius, Reach, Strength, SideRatio, true, out Vector3 pushRight);
        Assert.Greater(Vector3.Dot(pushLeft, left), 0.8f);
        Assert.Less(Vector3.Dot(pushRight, left), -0.8f);
        Assert.AreEqual(0f, Vector3.Dot(pushLeft, leftPoint), 1e-4f);
        Assert.AreEqual(1f, pushLeft.magnitude, 1e-4f);
    }

    [Test]
    public void SameInput_GivesSameResult()
    {
        Vector3 point = PointAt(33f, Radius * 1.1f);
        float a = CombSpillLogic.Weight(Center, Drag, point, Radius, Reach, Strength, SideRatio, true, out Vector3 pushA);
        float b = CombSpillLogic.Weight(Center, Drag, point, Radius, Reach, Strength, SideRatio, true, out Vector3 pushB);
        Assert.AreEqual(a, b);
        Assert.AreEqual(pushA, pushB);
    }

    [Test]
    public void Defaults_AreUsed_WhenAssetsHoldNoValue()
    {
        string[] paths =
        {
            "Assets/ScriptableObjects/HairyBall/HairyBallSettings.asset",
            "Assets/ScriptableObjects/HairyBall/BallCatSettings.asset",
        };
        foreach (string path in paths)
        {
            var settings = AssetDatabase.LoadAssetAtPath<HairyBallSettings>(path);
            Assert.IsNotNull(settings, path);
            // 번짐은 지금 꺼 둔다. 자산에 줄이 없으니 코드 기본값(끔)이 쓰인다. 나머지 값은 다시 켤 때 쓸 값이다.
            Assert.IsFalse(settings.combSpill, path);
            Assert.Greater(settings.combSpillReach, 1f, path);
            Assert.Greater(settings.combSpillStrength, 0f, path);
            Assert.Greater(settings.combSpillSideRatio, 0f, path);
        }
    }

    // ---- 장 위에서 차례를 본다 ----

    static readonly float[] BandEdgesDegrees = { 150f, 120f, 90f, 60f, 30f, 12f };
    const int Meridians = 12;

    // P에서 각거리 theta(도), 둘레 각 phi(도)인 점.
    static Vector3 Around(Vector3 p, float thetaDegrees, float phiDegrees)
    {
        Vector3 a = Vector3.Cross(p, Mathf.Abs(p.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        Vector3 b = Vector3.Cross(p, a);
        float theta = thetaDegrees * Mathf.Deg2Rad;
        float phi = phiDegrees * Mathf.Deg2Rad;
        return (Mathf.Cos(theta) * p + Mathf.Sin(theta) * (Mathf.Cos(phi) * a + Mathf.Sin(phi) * b)).normalized;
    }

    // HairyBallBrush.Update와 같은 걸음(붓 반지름 절반)으로 from에서 to까지 빗는다.
    static void Comb(HairyBallBrush brush, HairyBallSettings settings, Vector3 from, Vector3 to)
    {
        float angle = Vector3.Angle(from, to) * Mathf.Deg2Rad;
        float step = Mathf.Max(settings.brushRadius * 0.5f, 1e-3f);
        int steps = Mathf.Max(1, Mathf.CeilToInt(angle / step));
        Vector3 previous = from;
        for (int i = 1; i <= steps; i++)
        {
            Vector3 current = Vector3.Slerp(from, to, i / (float)steps).normalized;
            brush.Stroke(previous, current);
            previous = current;
        }
    }

    // 털이 P 쪽 45도 안을 향한 정점의 몫. P에서 5도 안과 150도 밖은 세지 않는다.
    static float RatioToward(SphereField field, Vector3 p)
    {
        var vertices = field.Vertices;
        var vectors = field.Vectors;
        int counted = 0;
        int toward = 0;
        for (int i = 0; i < vertices.Count; i++)
        {
            Vector3 n = vertices[i];
            float away = Vector3.Angle(n, p);
            if (away < 5f || away > 150f) continue;
            counted++;
            Vector3 want = Vector3.ProjectOnPlane(p - n, n);
            if (vectors[i].sqrMagnitude < 1e-10f || want.sqrMagnitude < 1e-10f) continue;
            if (Vector3.Angle(vectors[i], want) <= 45f) toward++;
        }
        return counted > 0 ? toward / (float)counted : 0f;
    }

    // 같은 빗질들을 먼 띠부터(farFirst) 또는 가까운 띠부터 차례로 한 뒤의 비율.
    static float RatioAfterCombing(bool farFirst, bool spill)
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var go = new GameObject("CombSpillOrderTest");
        try
        {
            settings.combSpill = spill;
            var field = go.AddComponent<SphereField>();
            field.Init(settings);
            var brush = go.AddComponent<HairyBallBrush>();
            brush.Init(field, settings, null, null);
            Vector3 p = HairyBallGoal.TailOf(settings);

            int bands = BandEdgesDegrees.Length - 1;
            for (int k = 0; k < bands; k++)
            {
                int band = farFirst ? k : bands - 1 - k;
                for (int m = 0; m < Meridians; m++)
                {
                    float phi = 360f * m / Meridians;
                    Comb(brush, settings, Around(p, BandEdgesDegrees[band], phi), Around(p, BandEdgesDegrees[band + 1], phi));
                }
            }
            return RatioToward(field, p);
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void CombingFarToNear_LeavesMoreHairTowardThePoint_ThanNearToFar()
    {
        float farFirst = RatioAfterCombing(true, true);
        float nearFirst = RatioAfterCombing(false, true);
        float farFirstOff = RatioAfterCombing(true, false);
        float nearFirstOff = RatioAfterCombing(false, false);
        string values = "comb order ratios: farFirst=" + farFirst.ToString("F4") + " nearFirst=" + nearFirst.ToString("F4")
            + " (spill off: farFirst=" + farFirstOff.ToString("F4") + " nearFirst=" + nearFirstOff.ToString("F4") + ")";
        TestContext.WriteLine(values);
        Debug.Log(values);
        Assert.Greater(farFirst, nearFirst + 0.05f, values);
        Assert.Greater(farFirst - nearFirst, farFirstOff - nearFirstOff, values);
    }
}
