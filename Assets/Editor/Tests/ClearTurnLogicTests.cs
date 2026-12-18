// ClearTurnLogic: 정리가 끝난 순간 공이 스스로 돌아 꼬리 쪽을 화면에 보이는 셈을 본다.
// t=0이면 처음 회전 그대로, t=1이면 꼬리가 카메라 쪽 반구에서 정면보다 옆으로 비낀 자리, 이미 그 자리면 돌지 않고, 가운데 t는 처음과 끝 사이, 끄면 돌지 않는다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class ClearTurnLogicTests
{
    // 카메라는 -z 쪽에서 공(원점)을 본다. 카메라 쪽 방향은 -z, 화면의 위는 +y다.
    static readonly Vector3 ToCam = Vector3.back;
    static readonly Vector3 Up = Vector3.up;
    const float Side = 25f;

    // 공의 로컬 꼬리 방향. 처음 회전이 없으면 카메라의 정반대(+z)다.
    static readonly Vector3 TailLocal = Vector3.forward;

    static Vector3 TailAt(Quaternion rotation) => rotation * TailLocal;

    static Quaternion TargetFrom(Quaternion start) => ClearTurnLogic.Target(start, TailAt(start), ToCam, Up, Side);

    [Test]
    public void t가_0이면_처음_회전_그대로다()
    {
        Quaternion start = Quaternion.Euler(10f, 20f, 5f);
        Quaternion at = ClearTurnLogic.At(start, TargetFrom(start), 0f, true);
        Assert.Less(Quaternion.Angle(start, at), 0.01f);
    }

    [Test]
    public void t가_1이면_꼬리가_카메라_쪽_반구에서_정한_각만큼_비껴_있다()
    {
        Quaternion start = Quaternion.Euler(10f, 20f, 5f);
        Quaternion end = ClearTurnLogic.At(start, TargetFrom(start), 1f, true);
        Vector3 tail = TailAt(end);
        Assert.Greater(Vector3.Dot(tail, ToCam), 0f);
        Assert.AreEqual(Side, Vector3.Angle(tail, ToCam), 0.1f);
        // 옆으로만 비낀다: 화면의 위아래로는 기울지 않는다.
        Assert.AreEqual(0f, Vector3.Dot(tail, Up), 0.01f);
    }

    [Test]
    public void 꼬리가_카메라의_정반대여도_꼬리가_카메라_쪽으로_온다()
    {
        Quaternion start = Quaternion.identity;
        Quaternion end = TargetFrom(start);
        Assert.AreEqual(Side, Vector3.Angle(TailAt(end), ToCam), 0.1f);
        // 반 바퀴쯤(180도에서 비끼는 각을 뺀 만큼) 돈다.
        Assert.AreEqual(180f - Side, Quaternion.Angle(start, end), 0.5f);
    }

    [Test]
    public void 꼬리가_있는_쪽으로_비껴_가장_짧은_길로_돈다()
    {
        // 꼬리가 화면 오른쪽(+x) 옆구리에 있으면 정면의 오른쪽으로, 왼쪽이면 왼쪽으로 비낀다.
        Quaternion right = Quaternion.FromToRotation(TailLocal, Vector3.right);
        Quaternion left = Quaternion.FromToRotation(TailLocal, Vector3.left);
        Assert.Greater(TailAt(TargetFrom(right)).x, 0f);
        Assert.Less(TailAt(TargetFrom(left)).x, 0f);
        Assert.AreEqual(90f - Side, Quaternion.Angle(right, TargetFrom(right)), 0.5f);
        Assert.AreEqual(90f - Side, Quaternion.Angle(left, TargetFrom(left)), 0.5f);
    }

    [Test]
    public void 이미_꼬리가_화면_쪽이면_거의_돌지_않는다()
    {
        // 꼬리가 이미 목표 자리(정면에서 옆으로 25도)면 돌지 않는다.
        Vector3 goal = Quaternion.AngleAxis(Side, Up) * ToCam;
        Quaternion there = Quaternion.FromToRotation(TailLocal, goal);
        Assert.Less(Quaternion.Angle(there, TargetFrom(there)), 0.1f);

        // 꼬리가 카메라를 똑바로 보고 있으면 비끼는 각만큼만 돈다.
        Quaternion facing = Quaternion.FromToRotation(TailLocal, Quaternion.AngleAxis(1f, Up) * ToCam);
        Assert.LessOrEqual(Quaternion.Angle(facing, TargetFrom(facing)), Side + 0.1f);
    }

    [Test]
    public void 가운데_t에서는_회전이_처음과_끝_사이다()
    {
        Quaternion start = Quaternion.Euler(0f, 30f, 0f);
        Quaternion end = TargetFrom(start);
        float whole = Quaternion.Angle(start, end);
        Quaternion half = ClearTurnLogic.At(start, end, 0.5f, true);
        Assert.AreEqual(whole * 0.5f, Quaternion.Angle(start, half), 0.5f);
        Assert.AreEqual(whole * 0.5f, Quaternion.Angle(half, end), 0.5f);

        // 처음과 끝이 부드럽다: 앞 4분의 1에서는 4분의 1보다 덜 돌고, t가 클수록 더 돈다.
        Quaternion quarter = ClearTurnLogic.At(start, end, 0.25f, true);
        Assert.Less(Quaternion.Angle(start, quarter), whole * 0.25f);
        Assert.Less(Quaternion.Angle(start, quarter), Quaternion.Angle(start, half));
    }

    [Test]
    public void 끄면_돌지_않는다()
    {
        Quaternion start = Quaternion.Euler(10f, 20f, 5f);
        Quaternion end = TargetFrom(start);
        Assert.Less(Quaternion.Angle(start, ClearTurnLogic.At(start, end, 0.5f, false)), 0.01f);
        Assert.Less(Quaternion.Angle(start, ClearTurnLogic.At(start, end, 1f, false)), 0.01f);
    }

    [Test]
    public void 도는_시간이_0이면_바로_끝이다()
    {
        Assert.AreEqual(1f, ClearTurnLogic.Progress(0f, 0f));
        Assert.AreEqual(0.5f, ClearTurnLogic.Progress(0.4f, 0.8f), 1e-5f);
        Assert.AreEqual(1f, ClearTurnLogic.Progress(2f, 0.8f));
    }
}
