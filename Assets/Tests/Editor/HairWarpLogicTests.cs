// HairWarpLogic(털 방향대로 휘는 배경의 셈) EditMode 시험. asmdef 없이 Editor 폴더의 기본 편집기 어셈블리에 둔다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class HairWarpLogicTests
{
    // 둘레의 털이 모두 화면 오른쪽으로 누운 표본.
    static Vector2[] RimAllRight()
    {
        var rim = new Vector2[HairWarpLogic.DefaultSamples];
        for (int i = 0; i < rim.Length; i++) rim[i] = Vector2.right;
        return rim;
    }

    [Test]
    public void Strength_IsWeakestAtZeroAchievement_AndStrongestAtOne()
    {
        float atZero = HairWarpLogic.Strength(true, 0.35f, 0f);
        float atHalf = HairWarpLogic.Strength(true, 0.35f, 0.5f);
        float atOne = HairWarpLogic.Strength(true, 0.35f, 1f);

        Assert.Less(atZero, atHalf);
        Assert.Less(atHalf, atOne);
        Assert.AreEqual(0.35f, atOne, 1e-6f);
        Assert.AreEqual(atZero, HairWarpLogic.Strength(true, 0.35f, -1f), 1e-6f);
        Assert.AreEqual(atOne, HairWarpLogic.Strength(true, 0.35f, 2f), 1e-6f);
    }

    [Test]
    public void Offset_FarPointMovesLessThanNearPoint()
    {
        Vector2[] rim = RimAllRight();
        float strength = HairWarpLogic.Strength(true, 0.35f, 1f);

        float near = HairWarpLogic.Offset(new Vector2(0f, 1.2f), rim, strength, 1.6f).magnitude;
        float far = HairWarpLogic.Offset(new Vector2(0f, 2.2f), rim, strength, 1.6f).magnitude;

        Assert.Greater(near, 0f);
        Assert.Greater(far, 0f);
        Assert.Less(far, near);
    }

    [Test]
    public void Offset_IsZeroBeyondReach()
    {
        Vector2[] rim = RimAllRight();
        float strength = HairWarpLogic.Strength(true, 0.35f, 1f);

        Assert.AreEqual(Vector2.zero, HairWarpLogic.Offset(new Vector2(2.6f, 0f), rim, strength, 1.6f));
        Assert.AreEqual(Vector2.zero, HairWarpLogic.Offset(new Vector2(-3f, 4f), rim, strength, 1.6f));
        Assert.AreEqual(0f, HairWarpLogic.Falloff(1.6f, 1.6f));
        Assert.AreEqual(0f, HairWarpLogic.Falloff(0.5f, 0f));
    }

    [Test]
    public void Disabled_GivesZeroStrengthAndZeroOffset()
    {
        Vector2[] rim = RimAllRight();
        float strength = HairWarpLogic.Strength(false, 0.35f, 1f);

        Assert.AreEqual(0f, strength);
        Assert.AreEqual(Vector2.zero, HairWarpLogic.Offset(new Vector2(0f, 1.1f), rim, strength, 1.6f));
    }

    [Test]
    public void Offset_FollowsHairDirectionOfNearestRim_NotTowardCenter()
    {
        // 오른쪽 둘레의 털은 위로, 왼쪽 둘레의 털은 아래로 누웠다.
        var rim = new Vector2[HairWarpLogic.DefaultSamples];
        for (int i = 0; i < rim.Length; i++)
            rim[i] = HairWarpLogic.RimPoint(i, rim.Length).x >= 0f ? Vector2.up : Vector2.down;

        Vector2 right = HairWarpLogic.Offset(new Vector2(1.3f, 0f), rim, 0.35f, 1.6f);
        Vector2 left = HairWarpLogic.Offset(new Vector2(-1.3f, 0f), rim, 0.35f, 1.6f);

        Assert.Greater(right.y, 0.05f);
        Assert.Less(left.y, -0.05f);
        // 가운데 쪽(x축)으로는 당기지 않는다.
        Assert.AreEqual(0f, right.x, 1e-5f);
        Assert.AreEqual(0f, left.x, 1e-5f);
    }

    [Test]
    public void Direction_ChangesSmoothlyAroundTheBall()
    {
        // 표본마다 방향이 다른 둘레에서 각도를 조금 옮겨도 값이 조금만 바뀐다(공을 돌릴 때 튀지 않는다).
        var rim = new Vector2[HairWarpLogic.DefaultSamples];
        for (int i = 0; i < rim.Length; i++) rim[i] = i % 2 == 0 ? Vector2.right : Vector2.up;

        Vector2 previous = HairWarpLogic.Direction(new Vector2(1.5f, 0f), rim);
        for (int step = 1; step <= 720; step++)
        {
            float a = step * Mathf.PI * 2f / 720f;
            Vector2 now = HairWarpLogic.Direction(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.5f, rim);
            Assert.Less((now - previous).magnitude, 0.05f);
            previous = now;
        }
    }

    [Test]
    public void EdgeHold_IsZeroOnBorder_AndOneInside()
    {
        Assert.AreEqual(0f, HairWarpLogic.EdgeHold(0f, 0.5f, HairWarpLogic.EdgeMargin));
        Assert.AreEqual(0f, HairWarpLogic.EdgeHold(0.5f, 1f, HairWarpLogic.EdgeMargin));
        Assert.AreEqual(1f, HairWarpLogic.EdgeHold(0.5f, 0.5f, HairWarpLogic.EdgeMargin), 1e-6f);
    }

    [Test]
    public void Pattern_DigitsAndGrid_DrawSomethingButNotEverything()
    {
        int width = HairWarpLogic.GridColumns * HairWarpLogic.TexelsPerCell;
        int height = HairWarpLogic.GridRows * HairWarpLogic.TexelsPerCell;
        foreach (HairWarpPattern kind in new[] { HairWarpPattern.Digits, HairWarpPattern.Grid })
        {
            byte[] mask = HairWarpLogic.Pattern(kind, width, height, 10, HairWarpLogic.TexelsPerCell);
            int filled = 0;
            for (int i = 0; i < mask.Length; i++) if (mask[i] != 0) filled++;

            Assert.AreEqual(width * height, mask.Length);
            Assert.Greater(filled, mask.Length / 20, kind.ToString());
            Assert.Less(filled, mask.Length / 2, kind.ToString());
        }
    }
}
