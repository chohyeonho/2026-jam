// SpikeExclaimLogic: 느낌표 하나가 '다음에 빗을 구역' 위에 뜨는지 본다. 구역이 보이는 쪽이면 그 방향의 공 겉 밖, 뒤쪽이면 공 테두리에 뜨고,
// 다음 구역이 없으면 뜨지 않으며, 새 다음 구역이 0.3초 이어지기 전에는 옮기지 않는다. 느낌표가 놓이는 화면 자리와 크기도 본다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class SpikeExclaimLogicTests
{
    // 카메라는 -z 쪽 4 떨어진 곳에서 공(원점, 반지름 1)을 본다. 카메라 쪽 방향은 -z, 테두리의 코사인은 1/4이다.
    static readonly Vector3 Cam = new Vector3(0f, 0f, -4f);
    static readonly Vector3 ToCam = Vector3.back;
    const float Radius = 1f;
    const float Lift = 0.05f;

    // 카메라 쪽(-z)에서 위(+y)로 degrees만큼 벌어진 방향. 0이면 카메라 정면, 180이면 정반대다.
    static Vector3 FromCamera(float degrees)
    {
        return Quaternion.AngleAxis(degrees, Vector3.right) * Vector3.back;
    }

    static Vector3 Spot(Vector3 direction)
    {
        return SpikeExclaimLogic.MarkSpot(direction, Vector3.zero, Radius, Cam, Vector3.up, Lift);
    }

    [Test]
    public void 다음_구역이_앞쪽이면_그_방향_공_겉_밖에_뜬다()
    {
        Vector3 dir = new Vector3(0.3f, 0.4f, -0.8f).normalized;
        Assert.IsTrue(SpikeExclaimLogic.IsFront(dir, Vector3.zero, Radius, Cam));
        Vector3 at = Spot(dir);
        // 공 가운데에서 그 방향으로, 공 겉보다 조금 밖이다.
        Assert.Less(Vector3.Angle(at, dir), 0.01f);
        Assert.AreEqual(Radius * (1f + Lift), at.magnitude, 1e-4f);
        Assert.Greater(at.magnitude, Radius);
        // 공 가운데가 원점이 아니어도 같다.
        Vector3 center = new Vector3(2f, -1f, 3f);
        Vector3 moved = SpikeExclaimLogic.MarkSpot(dir, center, Radius, center + Cam, Vector3.up, Lift);
        Assert.Less(Vector3.Distance(moved - center, at), 1e-4f);
    }

    [Test]
    public void 다음_구역이_뒤쪽이면_테두리에_뜬다()
    {
        float rimCos = SpikeExclaimLogic.RimCos(Vector3.zero, Radius, Cam);
        Assert.AreEqual(0.25f, rimCos, 1e-4f);
        // 카메라 정반대에서 오른쪽 위로 조금 비킨 뒤쪽 구역.
        Vector3 dir = new Vector3(0.3f, 0.4f, 0.8f).normalized;
        Assert.IsFalse(SpikeExclaimLogic.IsFront(dir, Vector3.zero, Radius, Cam));
        Vector3 normal = SpikeExclaimLogic.SpotNormal(dir, Vector3.zero, Radius, Cam, Vector3.up);
        // 테두리 위다: 카메라 쪽 몫이 테두리의 코사인이고, 카메라에서 본 반지름(sqrt(1 - 1/16))만큼 시선에서 벗어나 있다.
        Assert.AreEqual(1f, normal.magnitude, 1e-4f);
        Assert.AreEqual(rimCos, Vector3.Dot(normal, ToCam), 1e-4f);
        Vector2 side = new Vector2(normal.x, normal.y);
        Assert.AreEqual(Mathf.Sqrt(1f - rimCos * rimCos), side.magnitude, 1e-4f);
        // 화면에서 그 구역 쪽(오른쪽 위, 3:4)의 테두리다.
        Assert.Less(Vector2.Angle(side, new Vector2(0.3f, 0.4f)), 0.01f);
        // 느낌표가 가리키는 자리는 그 테두리 점의 조금 밖이다.
        Vector3 at = Spot(dir);
        Assert.AreEqual(Radius * (1f + Lift), at.magnitude, 1e-4f);
        Assert.Less(Vector3.Angle(at, normal), 0.01f);
    }

    [Test]
    public void 카메라_정반대의_구역은_위쪽_테두리에_뜬다()
    {
        Vector3 normal = SpikeExclaimLogic.SpotNormal(Vector3.forward, Vector3.zero, Radius, Cam, Vector3.up);
        Assert.AreEqual(0f, normal.x, 1e-4f);
        Assert.Greater(normal.y, 0.9f);
        Assert.AreEqual(0.25f, Vector3.Dot(normal, ToCam), 1e-4f);
    }

    [Test]
    public void 앞쪽과_뒤쪽의_경계에서_자리가_이어진다()
    {
        // 테두리는 카메라 쪽에서 acos(1/4), 약 75.52도다. 그 바로 안과 바로 밖의 자리가 붙어 있다.
        float rim = Mathf.Acos(0.25f) * Mathf.Rad2Deg;
        Vector3 inside = FromCamera(rim - 0.1f), outside = FromCamera(rim + 0.1f);
        Assert.IsTrue(SpikeExclaimLogic.IsFront(inside, Vector3.zero, Radius, Cam));
        Assert.IsFalse(SpikeExclaimLogic.IsFront(outside, Vector3.zero, Radius, Cam));
        Assert.Less(Vector3.Distance(Spot(inside), Spot(outside)), 0.01f);
        // 앞에서 뒤로 1도씩 넘어가는 동안 한 걸음도 크게 튀지 않는다(1도는 공 겉에서 0.018쯤).
        Vector3 before = Spot(FromCamera(40f));
        for (float degrees = 41f; degrees <= 170f; degrees += 1f)
        {
            Vector3 now = Spot(FromCamera(degrees));
            Assert.Less(Vector3.Distance(before, now), 0.03f, "at " + degrees);
            before = now;
        }
    }

    [Test]
    public void 시작할_때_다음_구역_위에_바로_뜬다()
    {
        var guide = new ExclaimGuide();
        Assert.AreEqual(0, SpikeExclaimLogic.ActiveCount(guide));
        SpikeExclaimLogic.Step(ref guide, true, Vector3.up, 1f);
        Assert.AreEqual(1, SpikeExclaimLogic.ActiveCount(guide));
        Assert.AreEqual(1f, guide.bornAt, 1e-4f);
        Assert.Less(Vector3.Angle(SpikeExclaimLogic.Current(guide, 1f), Vector3.up), 0.01f);
    }

    [Test]
    public void 다음_구역이_없으면_뜨지_않는다()
    {
        var guide = new ExclaimGuide();
        // 처음부터 없으면(-1) 뜨지 않는다.
        SpikeExclaimLogic.Step(ref guide, false, Vector3.zero, 1f);
        Assert.AreEqual(0, SpikeExclaimLogic.ActiveCount(guide));
        Assert.AreEqual(Vector3.zero, SpikeExclaimLogic.Current(guide, 1f));
        // 떠 있다가 다 빗어 다음 구역이 없어지면 바로 사라진다.
        SpikeExclaimLogic.Step(ref guide, true, Vector3.up, 2f);
        Assert.AreEqual(1, SpikeExclaimLogic.ActiveCount(guide));
        SpikeExclaimLogic.Step(ref guide, false, Vector3.zero, 2.1f);
        Assert.AreEqual(0, SpikeExclaimLogic.ActiveCount(guide));
        // 방향이 0 벡터로 와도(번호가 틀린 구역) 뜨지 않는다.
        SpikeExclaimLogic.Step(ref guide, true, Vector3.zero, 2.2f);
        Assert.AreEqual(0, SpikeExclaimLogic.ActiveCount(guide));
    }

    [Test]
    public void 느낌표는_언제나_하나를_넘지_않는다()
    {
        var guide = new ExclaimGuide();
        Vector3[] regions = { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.down, Vector3.back };
        float now = 0f;
        for (int i = 0; i < 200; i++)
        {
            now += 0.07f;
            // 다음 구역이 이리저리 바뀌고 가끔 없어져도 느낌표는 0개 아니면 1개다.
            bool has = i % 17 != 0;
            SpikeExclaimLogic.Step(ref guide, has, regions[(i / 3) % regions.Length], now);
            Assert.LessOrEqual(SpikeExclaimLogic.ActiveCount(guide), 1);
            Assert.AreEqual(has ? 1 : 0, SpikeExclaimLogic.ActiveCount(guide));
        }
    }

    [Test]
    public void 새_다음_구역이_0_3초_이어지기_전에는_옮기지_않는다()
    {
        Assert.AreEqual(0.3f, SpikeExclaimLogic.HoldSeconds, 1e-6f);
        var guide = new ExclaimGuide();
        SpikeExclaimLogic.Step(ref guide, true, Vector3.up, 1f);
        // 다음 구역이 바뀌어도 0.3초가 차기 전에는 제자리다.
        SpikeExclaimLogic.Step(ref guide, true, Vector3.right, 2f);
        SpikeExclaimLogic.Step(ref guide, true, Vector3.right, 2.15f);
        SpikeExclaimLogic.Step(ref guide, true, Vector3.right, 2.29f);
        Assert.Less(Vector3.Angle(SpikeExclaimLogic.Current(guide, 2.29f), Vector3.up), 0.01f);
        // 0.3초가 차면 옮기기 시작해 0.15초 뒤에 새 구역 위에 있다. 그 사이에는 두 구역의 사이에 있다(미끄러진다).
        SpikeExclaimLogic.Step(ref guide, true, Vector3.right, 2.31f);
        Assert.Less(Vector3.Angle(SpikeExclaimLogic.Current(guide, 2.31f), Vector3.up), 0.01f);
        Vector3 mid = SpikeExclaimLogic.Current(guide, 2.31f + SpikeExclaimLogic.SlideSeconds * 0.5f);
        Assert.AreEqual(45f, Vector3.Angle(mid, Vector3.up), 1f);
        Assert.AreEqual(45f, Vector3.Angle(mid, Vector3.right), 1f);
        Assert.Less(Vector3.Angle(SpikeExclaimLogic.Current(guide, 2.31f + SpikeExclaimLogic.SlideSeconds), Vector3.right), 0.01f);
        // 옮겨도 새로 나타난 것은 아니다(다시 튀지 않는다).
        Assert.AreEqual(1f, guide.bornAt, 1e-4f);
        Assert.AreEqual(1, SpikeExclaimLogic.ActiveCount(guide));
    }

    [Test]
    public void 다음_구역이_잠깐_바뀌었다_돌아오면_옮기지_않는다()
    {
        var guide = new ExclaimGuide();
        SpikeExclaimLogic.Step(ref guide, true, Vector3.up, 1f);
        SpikeExclaimLogic.Step(ref guide, true, Vector3.right, 1.1f);
        SpikeExclaimLogic.Step(ref guide, true, Vector3.right, 1.3f);
        // 원래 구역으로 돌아오면 기다림이 풀린다.
        SpikeExclaimLogic.Step(ref guide, true, Vector3.up, 1.35f);
        // 다시 바뀌면 0.3초를 처음부터 센다: 1.4에 바뀌었으니 1.65에는 아직 제자리다.
        SpikeExclaimLogic.Step(ref guide, true, Vector3.right, 1.4f);
        SpikeExclaimLogic.Step(ref guide, true, Vector3.right, 1.65f);
        Assert.Less(Vector3.Angle(SpikeExclaimLogic.Current(guide, 2f), Vector3.up), 0.01f);
        // 기다리는 사이 또 다른 구역으로 바뀌어도 처음부터 센다.
        SpikeExclaimLogic.Step(ref guide, true, Vector3.forward, 1.68f);
        SpikeExclaimLogic.Step(ref guide, true, Vector3.forward, 1.9f);
        Assert.Less(Vector3.Angle(SpikeExclaimLogic.Current(guide, 2f), Vector3.up), 0.01f);
        SpikeExclaimLogic.Step(ref guide, true, Vector3.forward, 2f);
        Assert.Less(Vector3.Angle(SpikeExclaimLogic.Current(guide, 3f), Vector3.forward), 0.01f);
    }

    // 아래는 느낌표가 놓이는 화면 자리와 크기다. 공 가운데 (500, 400), 공 화면 지름 400, 느낌표 높이 64.
    static readonly Vector2 BallAt = new Vector2(500f, 400f);

    [Test]
    public void 자리가_공_가운데의_오른쪽이면_느낌표는_그보다_오른쪽이다()
    {
        var spot = new Vector2(650f, 400f);
        Vector2 at = SpikeExclaimLogic.MarkCenter(spot, BallAt, 400f, 64f);
        Assert.Greater(at.x, spot.x);
        Assert.AreEqual(spot.y, at.y, 0.01f);
        // 공 지름의 0.06(24) + 느낌표 높이의 절반(32)
        Assert.AreEqual(56f, Vector2.Distance(at, spot), 0.01f);
    }

    [Test]
    public void 자리가_공_가운데의_왼쪽_위면_느낌표는_그보다_왼쪽_위다()
    {
        var spot = new Vector2(400f, 500f);
        Vector2 at = SpikeExclaimLogic.MarkCenter(spot, BallAt, 400f, 64f);
        Assert.Less(at.x, spot.x);
        Assert.Greater(at.y, spot.y);
    }

    [Test]
    public void 자리가_테두리면_느낌표는_공_밖이다()
    {
        // 공 화면 반지름은 200이다. 테두리 위 자리에서 밖 쪽으로 나가니 느낌표 가운데는 공 밖에 있다.
        var spot = BallAt + new Vector2(-200f, 0f);
        Vector2 at = SpikeExclaimLogic.MarkCenter(spot, BallAt, 400f, 64f);
        Assert.Greater(Vector2.Distance(at, BallAt), 200f);
        Assert.AreEqual(BallAt.y, at.y, 0.01f);
    }

    [Test]
    public void 자리가_공_한복판이면_느낌표는_위쪽이다()
    {
        Vector2 at = SpikeExclaimLogic.MarkCenter(BallAt, BallAt, 400f, 64f);
        Assert.AreEqual(BallAt.x, at.x, 0.01f);
        Assert.Greater(at.y, BallAt.y);
        // 한복판에서 조금 비켜난(지름의 0.05 안) 아래쪽 자리도 위쪽으로 나간다.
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
