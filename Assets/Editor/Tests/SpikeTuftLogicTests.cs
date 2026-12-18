// 벡터가 0인 지점의 종류 가리기(SpikeKindLogic)와 솟는 털 다발의 모양 셈(HairSpikeLogic의 Tuft)을 확인한다.
// 털이 퍼지거나 모이는 곳은 솟는 곳이고, 털이 빙 돌기만 하는 곳은 아니다. 다발의 올은 모두 한쪽 반평면 안에서 기울고 가운데 올이 가장 길다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class SpikeTuftLogicTests
{
    static readonly Vector3 Spot = new Vector3(0.3f, 0.5f, -0.8f).normalized;
    static readonly Vector3 CameraPosition = new Vector3(0f, 0f, -4f); // 공(원점, 반지름 1) 앞 거리 4

    // 가짜 장들: Spot에서 밖으로 퍼지는 장, Spot으로 모이는 장, Spot 둘레를 도는 장.
    static Vector3 Spreading(Vector3 p) => Vector3.ProjectOnPlane(p - Spot, p);
    static Vector3 Gathering(Vector3 p) => -Spreading(p);
    static Vector3 Turning(Vector3 p) => Vector3.Cross(Spot, p);

    static void Measure(System.Func<Vector3, Vector3> field, out float spread, out float turn)
    {
        SpikeKindLogic.Measure(field, Spot, SpikeKindLogic.ProbeRadius, SpikeKindLogic.ProbeSamples, out spread, out turn);
    }

    [Test]
    public void SpreadingField_IsASpike()
    {
        Measure(Spreading, out float spread, out float turn);
        Assert.Greater(spread, 0.95f);
        Assert.Less(Mathf.Abs(turn), 0.05f);
        Assert.IsFalse(SpikeKindLogic.IsWhorl(Spreading, Spot, 1));
    }

    [Test]
    public void GatheringField_IsASpike()
    {
        Measure(Gathering, out float spread, out float turn);
        Assert.Less(spread, -0.95f);
        Assert.Less(Mathf.Abs(turn), 0.05f);
        Assert.IsFalse(SpikeKindLogic.IsWhorl(Gathering, Spot, 1));
    }

    [Test]
    public void TurningField_IsNotASpike()
    {
        Measure(Turning, out float spread, out float turn);
        Assert.Greater(Mathf.Abs(turn), 0.95f);
        Assert.Less(Mathf.Abs(spread), 0.05f);
        Assert.IsTrue(SpikeKindLogic.IsWhorl(Turning, Spot, 1));
    }

    [Test]
    public void MixedField_GoesByTheLargerPart()
    {
        // 퍼지는 성분이 더 크면 솟는 곳, 도는 성분이 더 크면 아니다.
        Assert.IsFalse(SpikeKindLogic.IsWhorl(p => Spreading(p) + 0.5f * Turning(p), Spot, 1));
        Assert.IsTrue(SpikeKindLogic.IsWhorl(p => 0.5f * Spreading(p) + Turning(p), Spot, 1));
        Assert.IsTrue(SpikeKindLogic.IsWhorl(p => 0.5f * Gathering(p) - Turning(p), Spot, 1));
    }

    [Test]
    public void NegativeIndex_IsNeverTurningOnly()
    {
        Assert.IsFalse(SpikeKindLogic.IsWhorl(-1, 0f, 1f));
        Assert.IsFalse(SpikeKindLogic.IsWhorl(Turning, Spot, -1));
        Assert.IsFalse(SpikeKindLogic.IsWhorl(0, 0f, 1f));
    }

    [Test]
    public void Tuft_IsDrawnAtSpikes_AndAtTurningSpotsOnlyWhileTheGoalStillCountsThem()
    {
        Assert.IsTrue(SpikeKindLogic.DrawsTuft(false, 5f, 15f));
        Assert.IsTrue(SpikeKindLogic.DrawsTuft(false, 80f, 15f));
        Assert.IsTrue(SpikeKindLogic.DrawsTuft(true, 80f, 15f));
        Assert.IsFalse(SpikeKindLogic.DrawsTuft(true, 5f, 15f));
    }

    [Test]
    public void TuftStrands_AllLeanIntoOneHalfPlane()
    {
        // 공 앞쪽 여러 자리에서, 모든 올이 기우는 쪽과 같은 반평면 안에 있다(사방으로 벌어지지 않는다).
        for (int yaw = -80; yaw <= 80; yaw += 20)
        {
            for (int pitch = -80; pitch <= 80; pitch += 20)
            {
                Vector3 axis = Quaternion.Euler(pitch, yaw, 0f) * Vector3.back;
                Vector3 toCamera = (CameraPosition - axis).normalized;
                Vector3 lean = HairSpikeLogic.TuftLean(axis, toCamera, Vector3.up);
                Assert.AreEqual(1f, lean.magnitude, 1e-3f);
                Assert.Less(Mathf.Abs(Vector3.Dot(lean, toCamera)), 1e-3f, "기우는 쪽은 보는 쪽에 수직이다");
                for (int k = 0; k < HairSpikeLogic.TuftMaxStrands; k++)
                {
                    for (int step = 0; step <= 2; step++)
                    {
                        Vector3 dir = HairSpikeLogic.TuftDirection(k, axis, lean, toCamera, step * 0.5f);
                        Assert.AreEqual(1f, dir.magnitude, 1e-3f);
                        Assert.Greater(Vector3.Dot(dir, lean), 0.05f, $"yaw {yaw} pitch {pitch} k {k}");
                    }
                }
            }
        }
    }

    [Test]
    public void TuftLean_PointsAwayFromTheBallCenterOnScreen()
    {
        // 화면 오른쪽에 있는 지점의 다발은 오른쪽(바깥쪽)으로, 조금 위로 기운다.
        Vector3 axis = Quaternion.Euler(0f, -60f, 0f) * Vector3.back;
        Assert.Greater(axis.x, 0.5f);
        Vector3 toCamera = (CameraPosition - axis).normalized;
        Vector3 lean = HairSpikeLogic.TuftLean(axis, toCamera, Vector3.up);
        Assert.Greater(lean.x, 0.5f);
        Assert.Greater(lean.y, 0.05f);
    }

    [Test]
    public void TuftFacingTheCamera_KeepsATangentPart()
    {
        // 지점이 카메라를 정면으로 볼 때도 올이 카메라 쪽으로만 서지 않는다: 보는 쪽에 수직인 성분이 남는다.
        Vector3 axis = Vector3.back;
        Vector3 toCamera = Vector3.back;
        Vector3 lean = HairSpikeLogic.TuftLean(axis, toCamera, Vector3.up);
        Assert.Greater(lean.y, 0.99f, "정면에서는 화면 위쪽으로 기운다");
        for (int k = 0; k < HairSpikeLogic.TuftMaxStrands; k++)
        {
            Vector3 dir = HairSpikeLogic.TuftDirection(k, axis, lean, toCamera, 0.5f);
            float across = Vector3.ProjectOnPlane(dir, toCamera).magnitude;
            Assert.Greater(across, 0.4f, $"k {k}");
        }
    }

    [Test]
    public void TuftSideStrands_SitOnBothSidesOfTheMiddleOne()
    {
        Vector3 axis = Vector3.back;
        Vector3 toCamera = Vector3.back;
        Vector3 lean = HairSpikeLogic.TuftLean(axis, toCamera, Vector3.up);
        Vector3 sideways = Vector3.Cross(toCamera, lean);
        Assert.AreEqual(0f, Vector3.Dot(HairSpikeLogic.TuftDirection(0, axis, lean, toCamera, 0.5f), sideways), 1e-4f);
        float one = Vector3.Dot(HairSpikeLogic.TuftDirection(1, axis, lean, toCamera, 0.5f), sideways);
        float two = Vector3.Dot(HairSpikeLogic.TuftDirection(2, axis, lean, toCamera, 0.5f), sideways);
        Assert.Greater(one, 0.05f);
        Assert.Less(two, -0.05f);
    }

    [Test]
    public void TuftMiddleStrand_IsTheLongest_AndLongerThanPlainHair()
    {
        Assert.AreEqual(1f, HairSpikeLogic.TuftLengthShare(0, 0f), 1e-6f);
        Assert.AreEqual(1f, HairSpikeLogic.TuftLengthShare(0, 1f), 1e-6f);
        for (int k = 1; k < HairSpikeLogic.TuftMaxStrands; k++)
        {
            for (int step = 0; step <= 2; step++)
            {
                float share = HairSpikeLogic.TuftLengthShare(k, step * 0.5f);
                Assert.Less(share, 0.95f, $"k {k}");
                Assert.Greater(share, 0.4f, $"k {k}");
            }
        }
        // 올마다 길이가 다르다: 한 칸 옆 올이 두 칸 옆 올보다 길다.
        Assert.Greater(HairSpikeLogic.TuftLengthShare(1, 0.5f), HairSpikeLogic.TuftLengthShare(3, 0.5f));
        // 가운데 올(솟는 털 기본 길이)은 일반 털보다 길다.
        const float hairLength = 0.075f;
        Assert.Greater(HairSpikeLogic.SpikeLength(hairLength, 1.7f), hairLength * 1.2f);
    }
}
