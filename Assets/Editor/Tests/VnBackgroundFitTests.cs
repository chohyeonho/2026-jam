// 배경을 띄우는 방식의 판정(global::BeforeJam.VN.VisualNovelStage.FitsHeight)을 확인한다: 고양이 차원문 그림은 높이 맞춤, 다른 배경은 채움.
using BeforeJam.VN;
using NUnit.Framework;

public class VnBackgroundFitTests
{
    [Test]
    public void CatPortalFitsHeight_OthersFill()
    {
        Assert.IsTrue(global::BeforeJam.VN.VisualNovelStage.FitsHeight("Bg_CatPortalEnter"));
        Assert.IsTrue(global::BeforeJam.VN.VisualNovelStage.FitsHeight("Bg_CatPortalEnterSketch"));
        Assert.IsFalse(global::BeforeJam.VN.VisualNovelStage.FitsHeight("Bg_Floor1"));
        Assert.IsFalse(global::BeforeJam.VN.VisualNovelStage.FitsHeight(""));
        Assert.IsFalse(global::BeforeJam.VN.VisualNovelStage.FitsHeight(null));
    }

    // 차원문 그림의 좌우(어두운 띠와 단추)를 덮는 판: 왼쪽 판은 보이는 범위의 왼쪽 끝에서 끝나고, 오른쪽 판은 오른쪽 끝에서 시작한다.
    [Test]
    public void SideCovers_LeaveOnlyTheMiddleVisible()
    {
        float left = global::BeforeJam.VN.VisualNovelStage.PortalVisibleLeft;
        float right = global::BeforeJam.VN.VisualNovelStage.PortalVisibleRight;
        Assert.Less(left, right);
        // 톱니 단추는 그림 너비의 0.93 쯤에 있다. 보이는 범위 밖이어야 한다.
        Assert.Less(right, 0.9f);

        UnityEngine.Vector2 l = global::BeforeJam.VN.VisualNovelStage.SideCoverAnchors(true, left, right, 10f);
        UnityEngine.Vector2 r = global::BeforeJam.VN.VisualNovelStage.SideCoverAnchors(false, left, right, 10f);
        Assert.AreEqual(-10f, l.x, 1e-5f);
        Assert.AreEqual(left, l.y, 1e-5f);
        Assert.AreEqual(right, r.x, 1e-5f);
        Assert.AreEqual(11f, r.y, 1e-5f);
    }
}
