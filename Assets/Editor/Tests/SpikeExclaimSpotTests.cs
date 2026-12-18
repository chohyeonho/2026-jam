// 느낌표 그림이 놓이는 화면 자리(SpikeExclaimLogic.MarkFoot)의 확인.
// 보이는 면: 그림의 아래 끝이 가리키는 자리 그대로다. 뒤쪽: 공의 화면 테두리에서 그림 가운데까지가 정한 거리다(공이 커져도 같다).
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class SpikeExclaimSpotTests
{
    [Test]
    public void 보이는_면에서는_그림의_아래_끝이_가리키는_자리다()
    {
        Vector2 center = new Vector2(960f, 540f);
        Vector2 spot = new Vector2(1015f, 517f);
        Vector2 foot = SpikeExclaimLogic.MarkFoot(true, spot, center, 350f, 64f, 0.5f);
        Assert.AreEqual(spot.x, foot.x, 1e-4f);
        Assert.AreEqual(spot.y, foot.y, 1e-4f);
        // 자리가 공 가운데에 붙어 있어도(눈 위) 그대로 그 자리다.
        Vector2 onCenter = SpikeExclaimLogic.MarkFoot(true, center, center, 350f, 64f, 0.5f);
        Assert.AreEqual(center.x, onCenter.x, 1e-4f);
        Assert.AreEqual(center.y, onCenter.y, 1e-4f);
    }

    [Test]
    public void 뒤쪽에서는_테두리에서_그림_가운데까지가_정한_거리다()
    {
        Vector2 center = new Vector2(960f, 540f);
        float[] rims = { 350f, 470f }; // 처음 크기의 공과 커진 공
        float[] heights = { 64f, 88f };
        Vector2[] dirs = { new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(0.6f, 0.8f), new Vector2(-0.8f, -0.6f) };
        for (int r = 0; r < rims.Length; r++)
            foreach (Vector2 dir in dirs)
            {
                Vector2 spot = center + dir * (rims[r] * 0.93f); // 그쪽 테두리 점(털을 뺀 공 겉)의 화면 자리
                Vector2 foot = SpikeExclaimLogic.MarkFoot(false, spot, center, rims[r], heights[r], 0.5f);
                Vector2 middle = foot + new Vector2(0f, heights[r] * 0.5f);
                Assert.AreEqual(heights[r] * 0.5f, (middle - center).magnitude - rims[r], 1e-3f, "rim " + rims[r] + " dir " + dir);
                Assert.Greater(Vector2.Dot((middle - center).normalized, dir), 0.9999f, "같은 방향");
            }
        // 방향이 없으면(카메라 정반대) 위쪽 테두리다.
        Vector2 top = SpikeExclaimLogic.MarkFoot(false, center, center, 350f, 64f, 0.5f);
        Assert.AreEqual(center.x, top.x, 1e-4f);
        Assert.AreEqual(center.y + 350f + 32f - 32f, top.y, 1e-3f);
    }

    // 끌어들이기(SpikeExclaimLogic.PullIntoScreen)의 확인. 화면 1920x1080, 위 띠 96, 아래 띠 72, 그림 33x88.
    static readonly Vector2 Screen1080 = new Vector2(1920f, 1080f);
    static readonly Vector2 Art = new Vector2(33f, 88f);
    const float Top = 96f;
    const float Bottom = 72f;

    [Test]
    public void 화면_안에_다_들어와_있으면_자리가_그대로다()
    {
        Vector2 center = new Vector2(960f, 540f);
        Vector2[] feet = { new Vector2(1500f, 500f), new Vector2(16.5f, 72f), new Vector2(1903.5f, 1080f - 96f - 88f), new Vector2(960f, 700f) };
        foreach (Vector2 foot in feet)
        {
            Vector2 pulled = SpikeExclaimLogic.PullIntoScreen(foot, Art, Screen1080, Top, Bottom, center);
            Assert.AreEqual(foot.x, pulled.x, 0f, "x " + foot);
            Assert.AreEqual(foot.y, pulled.y, 0f, "y " + foot);
        }
    }

    [Test]
    public void 아래로_나가면_같은_방향을_지켜_아래_띠_위로_끌어들인다()
    {
        Vector2 center = new Vector2(960f, 540f);
        Vector2 foot = new Vector2(1160f, -60f); // 그림이 거의 다 화면 아래로 나갔다
        Vector2 pulled = SpikeExclaimLogic.PullIntoScreen(foot, Art, Screen1080, Top, Bottom, center);
        Assert.AreEqual(Bottom, pulled.y, 1e-3f, "그림의 아래 끝이 아래 띠 바로 위");
        Assert.GreaterOrEqual(pulled.x - Art.x * 0.5f, 0f);
        Assert.LessOrEqual(pulled.x + Art.x * 0.5f, Screen1080.x);
        Vector2 before = foot + new Vector2(0f, Art.y * 0.5f) - center;
        Vector2 after = pulled + new Vector2(0f, Art.y * 0.5f) - center;
        Assert.Greater(Vector2.Dot(before.normalized, after.normalized), 0.9999f, "공 가운데에서 본 방향이 같다");
        Assert.Less(after.magnitude, before.magnitude, "공 쪽으로 당겨졌다");
    }

    [Test]
    public void 위로_나가면_같은_방향을_지켜_위_띠_아래로_끌어들인다()
    {
        Vector2 center = new Vector2(960f, 540f);
        Vector2 foot = new Vector2(700f, 1060f); // 그림이 위 띠와 화면 위로 나갔다
        Vector2 pulled = SpikeExclaimLogic.PullIntoScreen(foot, Art, Screen1080, Top, Bottom, center);
        Assert.AreEqual(Screen1080.y - Top, pulled.y + Art.y, 1e-3f, "그림의 위 끝이 위 띠 바로 아래");
        Assert.GreaterOrEqual(pulled.x - Art.x * 0.5f, 0f);
        Assert.LessOrEqual(pulled.x + Art.x * 0.5f, Screen1080.x);
        Vector2 before = foot + new Vector2(0f, Art.y * 0.5f) - center;
        Vector2 after = pulled + new Vector2(0f, Art.y * 0.5f) - center;
        Assert.Greater(Vector2.Dot(before.normalized, after.normalized), 0.9999f, "공 가운데에서 본 방향이 같다");
        Assert.Less(after.magnitude, before.magnitude, "공 쪽으로 당겨졌다");
    }
}
