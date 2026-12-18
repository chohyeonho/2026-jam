// <<hold 초>>가 대사 창을 숨긴 채 넘김을 막지 않는지 본다. 저장소 대본은 고치지 않고, 대화 도중에 hold 명령의 처리기(VisualNovelStage.Hold)를 직접 부른다.
// 확인하는 것: hold 가 걸린 뒤 넘김을 보내면 0.5초 안에 다음 줄이 창에 뜨고, 그 줄이 떠 있는 동안 창은 늘 보이며,
// 그 줄에서 다시 넘김을 보내면 0.5초 안에 그다음 줄이 온다. 누르지 않으면 정한 초가 지난 뒤 저절로 넘어간다.
// 그동안 콘솔에 예외(Yarn <<wait>> 취소 예외 같은)가 나지 않는다.
// 흐름은 StallWalk 를 따른다: VNMain.unity 를 열고 플레이 모드에 들어가 메인 메뉴를 StartNew 로 넘긴다.
// call: unity-test <worktree> EditMode HoldNeverStalls TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Yarn.Unity;

public class HoldNeverStalls
{
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const double PressLimit = 0.5;
    const float HoldSeconds = 1.5f;

    static readonly List<string> exceptions = new List<string>();

    static double Now => EditorApplication.timeSinceStartup;

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Exception) exceptions.Add(condition);
    }

    static object Get(object o, string name)
    {
        if (o == null) return null;
        for (Type t = o.GetType(); t != null; t = t.BaseType)
        {
            FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
            if (f != null) return f.GetValue(o);
        }
        return null;
    }

    static DialogueRunner Runner() { return UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); }

    // 이름이 같은 다른 VisualNovelStage(전역 이름공간)가 있어 StallWalk 처럼 전체 이름으로 쓴다.
    static global::BeforeJam.VN.VisualNovelStage Stage() { return UnityEngine.Object.FindFirstObjectByType<global::BeforeJam.VN.VisualNovelStage>(); }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
            if (m != null && m.IsShown) return m;
        return null;
    }

    static TMP_Text Line()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            if (Get(m, "lineText") is TMP_Text text) return text;
        }
        return null;
    }

    static bool WindowVisible(TMP_Text text)
    {
        if (text == null || !text.gameObject.activeInHierarchy) return false;
        float alpha = 1f;
        for (Transform t = text.transform; t != null; t = t.parent)
        {
            CanvasGroup group = t.GetComponent<CanvasGroup>();
            if (group != null) alpha *= group.alpha;
            Canvas canvas = t.GetComponent<Canvas>();
            if (canvas != null && !canvas.enabled) return false;
        }
        return alpha > 0.05f;
    }

    static string Shown()
    {
        TMP_Text t = Line();
        return t != null && WindowVisible(t) ? t.text : "";
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner != null) runner.RequestNextLine();
    }

    // before 와 다른 줄이 창에 보이게 뜰 때까지 기다린다. 걸린 초를 got 에 넣는다(오지 않으면 아주 큰 값).
    static IEnumerator WaitNewLine(string before, double max, double[] got)
    {
        double began = Now;
        got[0] = double.MaxValue;
        while (Now - began <= max)
        {
            string now = Shown();
            if (now.Length > 0 && now != before) { got[0] = Now - began; yield break; }
            yield return null;
        }
    }

    static IEnumerator Wait(double seconds)
    {
        double t = Now;
        while (Now - t < seconds) yield return null;
    }

    [UnityTest]
    [Timeout(180000)]
    public IEnumerator HoldLineAdvancesOnPressAndByItself()
    {
        exceptions.Clear();
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;

        double began = Now;
        while (ShownMenu() == null && Now - began < 15) yield return null;
        VnMainMenu menu = ShownMenu();
        Assert.IsNotNull(menu, "메인 메뉴가 뜨지 않았다");
        Assert.IsNotNull(Stage(), "VisualNovelStage 가 없다");
        menu.StartNew();
        double[] got = new double[1];
        yield return WaitNewLine("", 10, got);
        Assert.Less(got[0], 10, "첫 줄이 뜨지 않았다");
        yield return Wait(0.5);

        // 1. 누름: hold 를 건 뒤 넘김을 보내면 0.5초 안에 다음 줄이 창에 뜬다.
        string a = Shown();
        Stage().Hold(5f);
        Next();
        yield return WaitNewLine(a, PressLimit, got);
        Assert.LessOrEqual(got[0], PressLimit, "hold 뒤 넘김을 보냈는데 0.5초 안에 다음 줄이 오지 않았다 (지금 글 '" + Shown() + "')");
        string b = Shown();

        // 2. 그 줄을 띄운 채 기다리는 동안 창은 늘 보인다. 기다리는 중에 넘김을 보내면 0.5초 안에 그다음 줄이 온다.
        double held = Now;
        while (Now - held < 1.0)
        {
            Assert.IsTrue(WindowVisible(Line()), "hold 가 걸린 줄을 기다리는 동안 대사 창이 숨었다");
            yield return null;
        }
        Assert.IsTrue(Stage().AutoAdvanceWaiting, "hold 가 걸린 줄에서 자동 넘김을 기다리고 있지 않다");
        Next();
        yield return WaitNewLine(b, PressLimit, got);
        Assert.LessOrEqual(got[0], PressLimit, "hold 중 넘김을 보냈는데 0.5초 안에 다음 줄이 오지 않았다 (지금 글 '" + Shown() + "')");
        yield return Wait(0.5);

        // 3. 누르지 않으면 정한 초가 지난 뒤 저절로 넘어간다. 기다리는 동안 창은 보인다.
        string c = Shown();
        Stage().Hold(HoldSeconds);
        Next();
        yield return WaitNewLine(c, PressLimit, got);
        Assert.LessOrEqual(got[0], PressLimit, "hold 뒤 넘김을 보냈는데 0.5초 안에 다음 줄이 오지 않았다");
        string d = Shown();
        double armed = Now;
        while (Shown() == d && Now - armed < HoldSeconds + 3)
        {
            Assert.IsTrue(WindowVisible(Line()), "자동 넘김을 기다리는 동안 대사 창이 숨었다");
            yield return null;
        }
        Assert.AreNotEqual(d, Shown(), "hold " + HoldSeconds + "초가 지나도 저절로 넘어가지 않았다");

        Application.logMessageReceived -= OnLog;
        Assert.IsEmpty(exceptions, "예외가 났다: " + string.Join(" | ", exceptions));
        yield return new ExitPlayMode();
    }
}
