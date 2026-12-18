// 정리가 끝난 뒤 왼쪽 끌기가 털을 빗지 않는지(TailPullLogic.BlocksComb)의 확인. 편집기 화면 없이 돈다.
// 부르는 줄: unity-test <worktree> EditMode TailPullCombBlockTests TestName
using BeforeJam.HairyBall;
using NUnit.Framework;

public class TailPullCombBlockTests
{
    [Test]
    public void BeforeClear_CombIsNotBlocked()
    {
        Assert.IsFalse(TailPullLogic.BlocksComb(false, false));
    }

    [Test]
    public void AfterClear_CombIsBlocked_GrabbingOrNot()
    {
        Assert.IsTrue(TailPullLogic.BlocksComb(true, false));
        Assert.IsTrue(TailPullLogic.BlocksComb(true, true));
    }
}
