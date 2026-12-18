// 꼬리가 다 자란 순간의 연출(TailReveal)을 확인한다: 반짝임이 한 번 오르고 내려 끝나는지, 글이 꼬리 위 가까이에 서고 화면 안과 위쪽 여백 밑에 머무는지,
// 꼬리 당기기 층이 없는 공에서 Reveal이 글을 띄우지 않고 오류 없이 지나가는지.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailRevealTests
{
    [Test]
    public void TailRevealFlashRisesOnceAndEnds()
    {
        const float duration = 0.4f;
        Assert.AreEqual(0f, TailReveal.FlashScale(-0.1f, duration), 1e-6f);
        Assert.AreEqual(0f, TailReveal.FlashScale(0f, duration), 1e-6f);
        Assert.AreEqual(1f, TailReveal.FlashScale(duration * 0.5f, duration), 1e-5f);
        Assert.Less(TailReveal.FlashScale(duration * 0.9f, duration), TailReveal.FlashScale(duration * 0.6f, duration));
        Assert.AreEqual(0f, TailReveal.FlashScale(duration, duration), 1e-6f);
        Assert.AreEqual(0f, TailReveal.FlashScale(duration + 1f, duration), 1e-6f);
        Assert.AreEqual(0f, TailReveal.FlashScale(0.1f, 0f), 1e-6f);
        Assert.AreEqual(0.9f, TailReveal.FlashAlpha(duration * 0.5f, duration, 0.9f), 1e-5f);
    }

    [Test]
    public void TailRevealLabelSitsAboveTheTail()
    {
        var screen = new Vector2(1920f, 1080f);
        var half = new Vector2(200f, 20f);
        Vector2 at = TailReveal.LabelPoint(new Vector2(900f, 400f), new Vector2(1000f, 500f), new Vector2(0f, 40f), half, screen, 140f, 24f);
        Assert.AreEqual(950f, at.x, 1e-3f);
        Assert.AreEqual(500f + 40f + 20f, at.y, 1e-3f);
        Assert.Greater(at.y - half.y, 500f, "글 밑변이 꼬리의 높은 끝보다 위에 있다");
    }

    [Test]
    public void TailRevealLabelStaysOnScreenAndUnderTheTopMargin()
    {
        var screen = new Vector2(1920f, 1080f);
        var half = new Vector2(200f, 20f);
        Vector2 high = TailReveal.LabelPoint(new Vector2(1900f, 1000f), new Vector2(1910f, 1070f), new Vector2(0f, 40f), half, screen, 140f, 24f);
        Assert.LessOrEqual(high.y + half.y, screen.y - 140f + 1e-3f);
        Assert.LessOrEqual(high.x + half.x, screen.x - 24f + 1e-3f);
        Vector2 low = TailReveal.LabelPoint(new Vector2(-50f, -300f), new Vector2(10f, -200f), new Vector2(0f, 40f), half, screen, 140f, 24f);
        Assert.GreaterOrEqual(low.x - half.x, 24f - 1e-3f);
        Assert.GreaterOrEqual(low.y - half.y, 24f - 1e-3f);
    }

    [Test]
    public void TailRevealWithoutPullShowsNoLabel()
    {
        var go = new GameObject("Tail Reveal Test");
        try
        {
            var reveal = go.AddComponent<TailReveal>();
            reveal.Reveal();
            Assert.IsTrue(reveal.IsRevealed);
            Assert.IsTrue(reveal.IsFlashing);
            Assert.IsFalse(reveal.IsLabelShown, "꼬리 당기기 층이 없으면 글을 띄우지 않는다");
            Assert.AreEqual(TailRevealSettings.Current.LabelText, reveal.Label.text);
        }
        finally
        {
            Object.DestroyImmediate(go);
            GameObject canvas = GameObject.Find(TailReveal.CanvasName);
            if (canvas != null) Object.DestroyImmediate(canvas);
        }
    }
}
