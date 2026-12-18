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
}
