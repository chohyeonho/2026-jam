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
}
