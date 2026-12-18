using BeforeJam.VN;
using NUnit.Framework;

public class VnShakeTests
{
    [Test]
    public void OffsetIsZeroAtStartAndOnceItEnds()
    {
        Assert.AreEqual(0, VnShake.OffsetX(0f, 0.6f, 6));
        Assert.AreEqual(0, VnShake.OffsetX(0.6f, 0.6f, 6));
        Assert.AreEqual(0, VnShake.OffsetX(5f, 0.6f, 6));
    }

    [Test]
    public void OffsetStaysWithinAmplitudeAndMovesBothWays()
    {
        bool left = false;
        bool right = false;
        for (int i = 1; i < 600; i++)
        {
            // OffsetX가 int를 돌려주므로 정수 픽셀인 것은 형으로 지켜진다.
            int x = VnShake.OffsetX(i * 0.001f, 0.6f, 6);
            Assert.LessOrEqual(System.Math.Abs(x), 6, "at " + i + " ms");
            if (x < 0) left = true;
            if (x > 0) right = true;
        }
        Assert.IsTrue(left && right);
    }
}
