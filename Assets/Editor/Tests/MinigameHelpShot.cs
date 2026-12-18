// 털 빗기 미니게임에 들어오면 화자 이름표 없는 조작 안내 대화창이 뜨는지, 떠 있는 동안 빗지 않고 시간이 흐르지 않는지, 넘기면 닫히는지 본다.
// VNMain.unity 를 플레이 모드로 열고, 대본의 <<puzzle 1>> 과 같은 길(PuzzleCommand.RunPuzzle)로 미니게임을 연다. 안내가 뜬 화면을 찍는다.
// call: unity-test <worktree> EditMode MinigameHelpShot TestName
using System;
using System.Collections;
using System.IO;
using BeforeJam.Flow;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MinigameHelpShot
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    static string Report => Folder + "미니게임_조작안내_기록.txt";
    static string Shot(string name) => Folder + name + ".png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Append("CONSOLE " + type + ": " + condition);
    }

    static double Now => EditorApplication.timeSinceStartup;

    static IEnumerator Wait(double seconds)
    {
        double t = Now;
        while (Now - t < seconds) yield return null;
    }

    static IEnumerator Take(string name)
    {
        if (File.Exists(Shot(name))) File.Delete(Shot(name));
        ScreenCapture.CaptureScreenshot(Shot(name));
        for (int w = 0; w < 300 && !File.Exists(Shot(name)); w++) yield return null;
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " Screen " + Screen.width + "x" + Screen.height);
    }

    [UnityTest]
    public IEnumerator HelpShowsBlocksAndCloses()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("run at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        yield return Wait(1.0);

        PuzzleCommand command = UnityEngine.Object.FindAnyObjectByType<PuzzleCommand>();
        Assert.IsNotNull(command, "PuzzleCommand 가 VNMain 에 없다");
        _ = command.RunPuzzle(1);

        MinigameHelp help = null;
        double t0 = Now;
        while (Now - t0 < 15 && (help == null || !help.IsShowing))
        {
            help = UnityEngine.Object.FindAnyObjectByType<MinigameHelp>();
            yield return null;
        }
        Append("help found " + (help != null) + " showing " + (help != null && help.IsShowing) + " after " + (Now - t0).ToString("0.00") + "s");
        Assert.IsTrue(help != null && help.IsShowing, "미니게임에 들어와도 안내가 뜨지 않았다");
        // 화면이 밝아지기를 기다린다.
        yield return Wait(1.5);

        HairyBallBootstrap boot = UnityEngine.Object.FindAnyObjectByType<HairyBallBootstrap>();
        HairyBallBrush brush = UnityEngine.Object.FindAnyObjectByType<HairyBallBrush>();
        Append("page " + help.Page + " dialogue box " + help.UsesDialogueBox + " text: " + help.ShownText.Replace("\n", " / "));
        Append("brush blocked " + (brush != null && brush.HelpBlocked) + " elapsed " + (boot != null && boot.Health != null ? boot.Health.Elapsed.ToString("0.00") : "?"));
        Assert.IsTrue(brush != null && brush.HelpBlocked, "안내가 떠 있는데 붓이 막히지 않았다");
        yield return Take("미니게임_조작안내");

        help.Advance();
        yield return null;
        Append("after advance: showing " + help.IsShowing + " page " + help.Page + " text: " + help.ShownText.Replace("\n", " / "));
        if (help.IsShowing) yield return Take("미니게임_조작안내_2");
        while (help.IsShowing) help.Advance();
        yield return Wait(0.3);
        string elapsed = boot != null && boot.Health != null ? boot.Health.Elapsed.ToString("0.00") : "?";
        Append("closed: brush blocked " + (brush != null && brush.HelpBlocked) + " elapsed " + elapsed);
        Assert.IsFalse(help.IsShowing, "마지막 화면을 넘겨도 닫히지 않았다");
        Assert.IsFalse(brush != null && brush.HelpBlocked, "닫은 뒤에도 붓이 막혀 있다");
        if (boot != null && boot.Health != null) Assert.AreEqual(0f, boot.Health.Elapsed, 1e-4f, "빗기 전에 시간이 흘렀다");

        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
    }
}
