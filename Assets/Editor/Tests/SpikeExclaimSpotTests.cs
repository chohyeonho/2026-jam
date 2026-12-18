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

    // 끌어들이기(SpikeExclaimLogic.PullIntoScreen)의 확인. 화면 1920x1080, 그림 33x88, 잘려도 되는 몫 0.33. 끝은 진짜 화면 끝이다.
    static readonly Vector2 Screen1080 = new Vector2(1920f, 1080f);
    static readonly Vector2 Art = new Vector2(33f, 88f);
    const float Cut = 0.33f;

    [Test]
    public void 화면_안에_다_들어와_있으면_자리가_그대로다()
    {
        Vector2 center = new Vector2(960f, 540f);
        // 뒤의 둘은 화면 끝에 걸쳤지만 잘린 몫이 3분의 1보다 작다(아래 20/88, 오른쪽 5/33): 그대로 둔다.
        Vector2[] feet = { new Vector2(1500f, 500f), new Vector2(16.5f, 0f), new Vector2(1903.5f, 1080f - 88f), new Vector2(960f, 700f), new Vector2(960f, -20f), new Vector2(1908.5f, 500f) };
        foreach (Vector2 foot in feet)
        {
            Vector2 pulled = SpikeExclaimLogic.PullIntoScreen(foot, Art, Screen1080, Cut, center);
            Assert.AreEqual(foot.x, pulled.x, 0f, "x " + foot);
            Assert.AreEqual(foot.y, pulled.y, 0f, "y " + foot);
        }
    }

    [Test]
    public void 아래로_나가면_같은_방향을_지켜_아래_3분의_1만_잘린다()
    {
        Vector2 center = new Vector2(960f, 540f);
        Vector2 foot = new Vector2(1160f, -60f); // 그림이 거의 다 화면 아래로 나갔다
        Vector2 pulled = SpikeExclaimLogic.PullIntoScreen(foot, Art, Screen1080, Cut, center);
        float visible = pulled.y + Art.y; // 화면 아래 끝(0) 위로 보이는 높이
        Assert.AreEqual(Art.y * (1f - Cut), visible, 1e-3f, "보이는 높이");
        Assert.AreEqual(2f / 3f, visible / Art.y, 0.01f, "3분의 2가 보인다");
        Assert.GreaterOrEqual(pulled.x - Art.x * 0.5f, 0f);
        Assert.LessOrEqual(pulled.x + Art.x * 0.5f, Screen1080.x);
        Vector2 before = foot + new Vector2(0f, Art.y * 0.5f) - center;
        Vector2 after = pulled + new Vector2(0f, Art.y * 0.5f) - center;
        Assert.Greater(Vector2.Dot(before.normalized, after.normalized), 0.9999f, "공 가운데에서 본 방향이 같다");
        Assert.Less(after.magnitude, before.magnitude, "공 쪽으로 당겨졌다");
    }

    [Test]
    public void 위로_나가면_같은_방향을_지켜_위_3분의_1만_잘린다()
    {
        Vector2 center = new Vector2(960f, 540f);
        Vector2 foot = new Vector2(700f, 1060f); // 그림이 화면 위로 나갔다
        Vector2 pulled = SpikeExclaimLogic.PullIntoScreen(foot, Art, Screen1080, Cut, center);
        float visible = Screen1080.y - pulled.y; // 화면 위 끝 아래로 보이는 높이
        Assert.AreEqual(Art.y * (1f - Cut), visible, 1e-3f, "보이는 높이");
        Assert.AreEqual(2f / 3f, visible / Art.y, 0.01f, "3분의 2가 보인다");
        Assert.GreaterOrEqual(pulled.x - Art.x * 0.5f, 0f);
        Assert.LessOrEqual(pulled.x + Art.x * 0.5f, Screen1080.x);
        Vector2 before = foot + new Vector2(0f, Art.y * 0.5f) - center;
        Vector2 after = pulled + new Vector2(0f, Art.y * 0.5f) - center;
        Assert.Greater(Vector2.Dot(before.normalized, after.normalized), 0.9999f, "공 가운데에서 본 방향이 같다");
        Assert.Less(after.magnitude, before.magnitude, "공 쪽으로 당겨졌다");
    }

    [Test]
    public void 모서리_쪽으로_나가면_두_변_모두_3분의_1_안이다()
    {
        Vector2 center = new Vector2(960f, 540f);
        Vector2 foot = new Vector2(2100f, -100f); // 오른쪽 아래 모서리 밖
        Vector2 pulled = SpikeExclaimLogic.PullIntoScreen(foot, Art, Screen1080, Cut, center);
        float cutRight = pulled.x + Art.x * 0.5f - Screen1080.x;
        float cutBottom = -pulled.y;
        Assert.LessOrEqual(cutRight, Art.x * Cut + 1e-3f, "오른쪽으로 잘린 몫");
        Assert.LessOrEqual(cutBottom, Art.y * Cut + 1e-3f, "아래로 잘린 몫");
        // 먼저 닿는 변(여기서는 오른쪽)이 딱 그 몫만큼 잘린다: 그보다 안으로 더 당기지 않는다.
        Assert.AreEqual(Art.x * Cut, cutRight, 1e-3f, "오른쪽 변이 3분의 1 잘린다");
        Vector2 before = foot + new Vector2(0f, Art.y * 0.5f) - center;
        Vector2 after = pulled + new Vector2(0f, Art.y * 0.5f) - center;
        Assert.Greater(Vector2.Dot(before.normalized, after.normalized), 0.9999f, "공 가운데에서 본 방향이 같다");
    }
}
