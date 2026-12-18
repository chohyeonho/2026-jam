// 문 체력의 셈(DoorHealthLogic)과 층(DoorHealth)을 확인한다: 간격마다 줄고, 0 아래로 내려가지 않고, 다하는 때가 셈과 같고, 끄면 줄지 않는다.
using BeforeJam.Flow;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class DoorHealthLogicTests
{
    [Test]
    public void Health_DropsOncePerInterval()
    {
        Assert.AreEqual(30f, DoorHealthLogic.Remaining(30f, 0f, 3f, 1f, true));
        Assert.AreEqual(30f, DoorHealthLogic.Remaining(30f, 2.9f, 3f, 1f, true));
        Assert.AreEqual(29f, DoorHealthLogic.Remaining(30f, 3f, 3f, 1f, true));
        Assert.AreEqual(29f, DoorHealthLogic.Remaining(30f, 5.9f, 3f, 1f, true));
        Assert.AreEqual(28f, DoorHealthLogic.Remaining(30f, 6f, 3f, 1f, true));
        Assert.AreEqual(3, DoorHealthLogic.Hits(9f, 3f));
        Assert.AreEqual(24f, DoorHealthLogic.Remaining(30f, 9f, 3f, 2f, true));
    }

    [Test]
    public void Health_NeverGoesBelowZero()
    {
        Assert.AreEqual(0f, DoorHealthLogic.Remaining(30f, 1000f, 3f, 1f, true));
        Assert.AreEqual(0f, DoorHealthLogic.Remaining(5f, 3f, 3f, 100f, true));
        Assert.AreEqual(0f, DoorHealthLogic.Fraction(30f, DoorHealthLogic.Remaining(30f, 1000f, 3f, 1f, true)));
    }

    [Test]
    public void Health_ReachesZero_AtTheComputedTime()
    {
        float breakAt = DoorHealthLogic.SecondsToBreak(30f, 3f, 1f);
        Assert.AreEqual(90f, breakAt, 1e-4f);
        Assert.Greater(DoorHealthLogic.Remaining(30f, breakAt - 0.01f, 3f, 1f, true), 0f);
        Assert.AreEqual(0f, DoorHealthLogic.Remaining(30f, breakAt, 3f, 1f, true));

        // 타격 크기로 나누어떨어지지 않으면 올림한 타격 수에서 다한다: 10 / 3 은 네 번.
        float uneven = DoorHealthLogic.SecondsToBreak(10f, 2f, 3f);
        Assert.AreEqual(8f, uneven, 1e-4f);
        Assert.Greater(DoorHealthLogic.Remaining(10f, uneven - 0.01f, 2f, 3f, true), 0f);
        Assert.AreEqual(0f, DoorHealthLogic.Remaining(10f, uneven, 2f, 3f, true));
    }

    [Test]
    public void Health_DoesNotDrop_WhenDisabled()
    {
        Assert.AreEqual(30f, DoorHealthLogic.Remaining(30f, 1000f, 3f, 1f, false));
        Assert.AreEqual(1f, DoorHealthLogic.Fraction(30f, DoorHealthLogic.Remaining(30f, 1000f, 3f, 1f, false)));
    }

    [Test]
    public void DefaultSettings_BreakAtNinetySeconds()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        try
        {
            Assert.IsTrue(settings.doorHealthEnabled);
            Assert.AreEqual(90f, DoorHealthLogic.SecondsToBreak(settings.doorHealthTotal, settings.doorHitInterval, settings.doorHitDamage), 1e-3f);
        }
        finally
        {
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void Layer_StopsAtZero_AndFailsThePuzzleOnce_OnlyWhenOpenedByFlow()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var host = new GameObject("DoorHealthTest");
        int finished = 0;
        bool lastCleared = true;
        System.Action<bool> onFinished = cleared => { finished++; lastCleared = cleared; };
        bool wasRunning = PuzzleFlow.IsRunning;
        PuzzleFlow.Finished += onFinished;
        try
        {
            settings.doorHealthTotal = 2f;
            settings.doorHitInterval = 1f;
            settings.doorHitDamage = 1f;

            // 혼자 연 씬: 0에서 멈추고 퍼즐을 끝내지 않는다.
            PuzzleFlow.IsRunning = false;
            DoorHealth door = DoorHealth.Attach(host, settings, null, null);
            door.Tick(1f);
            Assert.AreEqual(1f, door.Remaining);
            door.Tick(1f);
            door.Tick(5f);
            Assert.AreEqual(0f, door.Remaining);
            Assert.IsTrue(door.IsBroken);
            Assert.AreEqual(0, finished);

            // 다시 열면(Init) 가득 찬다. 퍼즐로 열렸으면 0에서 실패를 한 번만 부른다.
            door.Init(settings, null, null);
            Assert.AreEqual(2f, door.Remaining);
            PuzzleFlow.IsRunning = true;
            door.Tick(2f);
            door.Tick(2f);
            Assert.AreEqual(1, finished);
            Assert.IsFalse(lastCleared);
            Assert.IsFalse(PuzzleFlow.IsRunning);

            // 끄면 줄지 않는다.
            settings.doorHealthEnabled = false;
            door.Init(settings, null, null);
            door.Tick(100f);
            Assert.AreEqual(2f, door.Remaining);
            Assert.IsFalse(door.IsBroken);
        }
        finally
        {
            PuzzleFlow.Finished -= onFinished;
            PuzzleFlow.IsRunning = wasRunning;
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(settings);
        }
    }
}
