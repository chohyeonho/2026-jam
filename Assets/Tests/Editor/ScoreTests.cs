using NUnit.Framework;

/// <summary>
/// 본보기 EditMode 시험. 게임 코드(Assembly-CSharp)의 Score를 그대로 부른다.
/// </summary>
public class ScoreTests
{
    [Test]
    public void Add_PointsAreSummed()
    {
        var score = new Score();

        score.Add(10);
        score.Add(5);

        Assert.AreEqual(15, score.Total);
    }

    [Test]
    public void Add_NegativePoints_Throws()
    {
        var score = new Score();

        Assert.Throws<System.ArgumentOutOfRangeException>(() => score.Add(-1));
        Assert.AreEqual(0, score.Total);
    }

    [Test]
    public void Reset_MakesTotalZero()
    {
        var score = new Score();
        score.Add(7);

        score.Reset();

        Assert.AreEqual(0, score.Total);
    }
}
