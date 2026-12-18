using BeforeJam.VN;
using NUnit.Framework;

public class VnContinueTests
{
    [Test]
    public void NothingSaved_NothingToContinue()
    {
        Assert.IsNull(VnContinue.NodeFor(VnContinue.None));
        Assert.IsFalse(VnContinue.CanContinue(VnContinue.None));
    }

    [Test]
    public void EndingSeen_ContinuesJustBeforeTheBranch()
    {
        Assert.AreEqual(VnContinue.BeforeBranchNode, VnContinue.NodeFor(VnContinue.EndingSeen));
        Assert.IsTrue(VnContinue.CanContinue(VnContinue.EndingSeen));
    }
}
