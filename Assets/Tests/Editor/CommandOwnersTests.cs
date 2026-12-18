using BeforeJam.Core;
using NUnit.Framework;

/// <summary>
/// Yarn 명령을 이름마다 한 번만 걸게 하는 주인 표(CommandOwners)의 셈.
/// </summary>
public class CommandOwnersTests
{
    [Test]
    public void Claim_FirstTimeIsNotHeld_SecondTimeIsHeld()
    {
        var owners = new CommandOwners();
        object first = new object();
        object second = new object();

        Assert.IsFalse(owners.Claim("background", first));
        // 앞 판의 주인이 풀지 못하고 남은 이름을 새 주인이 걸면, 앞 처리기를 먼저 풀라고 알린다.
        Assert.IsTrue(owners.Claim("background", second));
    }

    [Test]
    public void Release_ByOldOwnerAfterNewClaim_DoesNotRelease()
    {
        var owners = new CommandOwners();
        object old = new object();
        object current = new object();
        owners.Claim("puzzle", old);
        owners.Claim("puzzle", current);

        // 옛 주인이 늦게 풀어도 새 주인의 것은 남는다.
        Assert.IsFalse(owners.Release("puzzle", old));
        Assert.IsTrue(owners.Release("puzzle", current));
        // 이미 푼 이름은 다시 풀지 않는다.
        Assert.IsFalse(owners.Release("puzzle", current));
    }

    [Test]
    public void Clear_ReturnsHeldNames_AndForgetsThem()
    {
        var owners = new CommandOwners();
        object owner = new object();
        owners.Claim("move", owner);
        owners.Claim("ending", owner);

        CollectionAssert.AreEquivalent(new[] { "move", "ending" }, owners.Clear());
        Assert.IsFalse(owners.Claim("move", owner));
    }
}
