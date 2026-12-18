// 빗질 효과의 셈(CombSparkLogic): 간격을 채워야 나고, 한꺼번에 둘을 넘지 않고, 털이 안 밀리거나 정리가 끝난 뒤에는 안 난다.
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using NUnit.Framework;
using UnityEngine;

public class CombSparkLogicTests
{
    const float Every = 10f;
    const int Max = 2;

    // 빗을 오른쪽으로 stepCells칸씩 frames번 끌며 난 스파크 수를 센다. 떠 있는 수는 active로 고정한다.
    static int Drag(ref CombSparkState state, int frames, float stepCells, bool furMoved, bool cleared, int active, ref float x)
    {
        int made = 0;
        for (int i = 0; i < frames; i++)
        {
            x += stepCells;
            if (CombSparkLogic.Step(ref state, true, cleared, true, furMoved, new Vector2(x, 50f), Every, Max, active)) made++;
        }
        return made;
    }

    static CombSparkState Started(out float x)
    {
        var state = new CombSparkState();
        x = 20f;
        // 첫 프레임은 자리만 기억한다.
        Assert.IsFalse(CombSparkLogic.Step(ref state, true, false, true, true, new Vector2(x, 50f), Every, Max, 0));
        return state;
    }

    [Test]
    public void NoSparkBeforeTheGapIsFilled()
    {
        CombSparkState state = Started(out float x);
        Assert.AreEqual(0, Drag(ref state, 4, 2f, true, false, 0, ref x), "8칸만 가서는 나지 않는다");
    }

    [Test]
    public void OneSparkWhenTheGapIsFilled()
    {
        CombSparkState state = Started(out float x);
        Assert.AreEqual(1, Drag(ref state, 5, 2f, true, false, 0, ref x), "10칸을 가면 하나가 난다");
        Assert.AreEqual(0, Drag(ref state, 4, 2f, true, false, 0, ref x), "낸 뒤에는 거리를 다시 센다");
        Assert.AreEqual(1, Drag(ref state, 1, 2f, true, false, 0, ref x));
        Assert.AreEqual(Vector2.right, state.direction);
    }

    [Test]
    public void OneFrameNeverMakesMoreThanOne()
    {
        CombSparkState state = Started(out float x);
        Assert.AreEqual(1, Drag(ref state, 1, 55f, true, false, 0, ref x), "한 프레임에 55칸을 가도 하나다");
    }

    [Test]
    public void NeverMoreThanTwoAtOnce()
    {
        CombSparkState state = Started(out float x);
        Assert.AreEqual(1, Drag(ref state, 5, 2f, true, false, 1, ref x), "하나 떠 있으면 둘째가 난다");
        Assert.AreEqual(0, Drag(ref state, 50, 2f, true, false, 2, ref x), "둘이 떠 있으면 건너뛴다");
        Assert.AreEqual(1, Drag(ref state, 5, 2f, true, false, 1, ref x), "자리가 나면 다시 난다");
    }

    [Test]
    public void NoSparkWhenTheFurDoesNotMove()
    {
        CombSparkState state = Started(out float x);
        Assert.AreEqual(0, Drag(ref state, 50, 2f, false, false, 0, ref x), "털이 안 밀리면 아무리 가도 나지 않는다");
        Assert.AreEqual(0f, state.traveled);
    }

    [Test]
    public void NoSparkAfterTheClear()
    {
        CombSparkState state = Started(out float x);
        Assert.AreEqual(0, Drag(ref state, 50, 2f, true, true, 0, ref x), "정리가 끝난 뒤에는 나지 않는다");
    }

    [Test]
    public void NoSparkWhenOffOrNotCombing()
    {
        var state = new CombSparkState();
        for (int i = 0; i < 30; i++)
        {
            Assert.IsFalse(CombSparkLogic.Step(ref state, false, false, true, true, new Vector2(i * 3f, 0f), Every, Max, 0));
            Assert.IsFalse(CombSparkLogic.Step(ref state, true, false, false, true, new Vector2(i * 3f, 0f), Every, Max, 0));
        }
    }

    [Test]
    public void DefaultsAreTheFirstTrialValues()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        Assert.IsTrue(settings.combSparkEnabled);
        Assert.AreEqual(10f, settings.combSparkEveryCells);
        Assert.AreEqual(2, settings.combSparkMax);
        Assert.AreEqual(10f, settings.combSparkCells);
        Object.DestroyImmediate(settings);
    }

    [Test]
    public void FrontIsAheadOfTheCombEdgeAlongTheDrag()
    {
        float lead = CombSparkLogic.Lead(4f);
        Assert.AreEqual(4f + CombSparkLogic.EdgeGapCells, lead);
        Assert.AreEqual(new Vector2(100f, 60f + lead), CombSparkLogic.Front(new Vector2(100f, 60f), Vector2.up, lead));
        Assert.AreEqual(90f, CombSparkLogic.AngleDegrees(Vector2.up), 1e-3f);
    }
}
