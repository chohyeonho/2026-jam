// 선택지에서 이어하기: 처음부터 대사를 넘기며 걷다가 선택지가 뜰 때마다 메인화면으로 나갔다가(씬을 다시 연다) '이어하기'를 누르고,
// 같은 선택지가 다시 보이고 배경과 초상이 같은지 본다. 선택지는 걸으며 만나는 대로 센다(노드 이름을 박지 않는다).
// 돌아온 선택지에서 고르고 계속 걷는다. 길은 첫째 선택지만 고르는 길과 둘째 선택지만 고르는 길 둘이다. 미니게임은 PuzzleFlow.Finish(true)로 건너뛴다.
// call: unity-test <worktree> EditMode ContinueAtChoice TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.Flow;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class ContinueAtChoice
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "이어하기_선택지_기록.txt";
    static string ShotPath => Folder + "이어하기_선택지.png";

    static readonly List<string> failures = new List<string>();
    static int checkedChoices;
    static bool shotTaken;

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static double Now => EditorApplication.timeSinceStartup;

    static IEnumerator Wait(double seconds)
    {
        double t = Now;
        while (Now - t < seconds) yield return null;
    }

    static IEnumerator WaitFor(Func<bool> done, double max)
    {
        double began = Now;
        while (!done() && Now - began < max) yield return null;
    }

    static DialogueRunner Runner() { return UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); }

    static global::BeforeJam.VN.VisualNovelStage Stage() { return UnityEngine.Object.FindFirstObjectByType<global::BeforeJam.VN.VisualNovelStage>(); }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
            if (m != null && m.IsShown) return m;
        return null;
    }

    static List<MonoBehaviour> Options()
    {
        var list = new List<MonoBehaviour>();
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "OptionItem" || !m.gameObject.activeInHierarchy) continue;
            list.Add(m);
        }
        list.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        return list;
    }

    static string OptionTexts()
    {
        var texts = new List<string>();
        foreach (MonoBehaviour o in Options())
        {
            TMP_Text text = o.GetComponentInChildren<TMP_Text>(true);
            texts.Add(text == null ? "(글 없음)" : text.text);
        }
        return string.Join(" | ", texts);
    }

    static bool Ended()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        FieldInfo f = stage == null ? null : stage.GetType().GetField("endScreen", Any);
        if (f != null && f.GetValue(stage) is GameObject end && end != null && end.activeInHierarchy) return true;
        if (ShownMenu() != null) return false;
        foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            TMP_Text label = b.GetComponentInChildren<TMP_Text>();
            if (label != null && label.text.Contains("메인화면으로")) return true;
        }
        return false;
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception) { } }
    }

    static IEnumerator FreshScene()
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
    }

    static IEnumerator Pick(int pick)
    {
        yield return Wait(1.0);
        for (int tryPick = 0; tryPick < 8; tryPick++)
        {
            List<MonoBehaviour> now = Options();
            if (now.Count == 0) yield break;
            MonoBehaviour item = now[Mathf.Clamp(pick, 0, now.Count - 1)];
            // 사람처럼 먼저 고른 뒤(골라져 있음) 누른다.
            if (item is Selectable selectable) selectable.Select();
            yield return null;
            MethodInfo choose = item.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
            if (choose != null) { try { choose.Invoke(item, null); } catch (Exception) { } }
            else if (item is Button button) button.onClick.Invoke();
            yield return Wait(0.6);
        }
    }

    static IEnumerator Walk(int pick)
    {
        Append("");
        Append("=== 길: 선택지마다 " + pick + "번째를 고른다");
        VnContinue.Clear();
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        if (menu == null || Runner() == null) { failures.Add("길 " + pick + ": 메인화면이나 러너가 없다"); yield break; }
        menu.StartNew();
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Wait(1.5);

        for (int step = 0; step < 500; step++)
        {
            if (PuzzleFlow.IsRunning)
            {
                yield return Wait(1.5);
                PuzzleFlow.Finish(true);
                yield return Wait(1);
                continue;
            }
            if (Ended()) { Append("   끝에 닿음"); yield break; }

            if (Options().Count > 0)
            {
                yield return Wait(0.8);
                global::BeforeJam.VN.VisualNovelStage stage = Stage();
                string options = OptionTexts();
                string background = stage.CurrentBackground;
                string portrait = stage.CurrentPortrait;
                Append("   선택지 [" + options + "] 배경=" + background + " 초상=" + portrait + " 저장=" + VnChoiceSave.HasSave);

                // 메인화면으로 나갔다가 이어하기.
                yield return FreshScene();
                menu = ShownMenu();
                if (menu == null) { failures.Add("메인화면이 다시 뜨지 않았다: " + options); yield break; }
                if (!menu.CanContinue) failures.Add("이어하기를 누를 수 없다: " + options);
                menu.Continue();
                yield return WaitFor(() => Options().Count > 0, 20);
                yield return Wait(1.2);
                stage = Stage();
                string againOptions = OptionTexts();
                string againBackground = stage == null ? "" : stage.CurrentBackground;
                string againPortrait = stage == null ? "" : stage.CurrentPortrait;
                Append("   이어하기 뒤 [" + againOptions + "] 배경=" + againBackground + " 초상=" + againPortrait);
                if (againOptions != options) failures.Add("선택지가 다르다: [" + options + "] -> [" + againOptions + "]");
                if (againBackground != background) failures.Add("배경이 다르다(" + options + "): " + background + " -> " + againBackground);
                if (againPortrait != portrait) failures.Add("초상이 다르다(" + options + "): " + portrait + " -> " + againPortrait);
                checkedChoices++;

                if (!shotTaken)
                {
                    shotTaken = true;
                    try { if (File.Exists(ShotPath)) File.Delete(ShotPath); } catch (Exception) { }
                    ScreenCapture.CaptureScreenshot(ShotPath);
                    for (int w = 0; w < 300 && !File.Exists(ShotPath); w++) yield return null;
                    Append("   그림 " + ShotPath + " 있음=" + File.Exists(ShotPath));
                }

                yield return Pick(pick);
                yield return Wait(0.5);
                continue;
            }

            Next();
            yield return Wait(0.35);
        }
        failures.Add("길 " + pick + ": 500걸음 안에 끝에 닿지 않았다");
    }

    [UnityTest]
    public IEnumerator EveryChoiceComesBackOnContinue()
    {
        try { File.WriteAllText(Report, "선택지에서 이어하기 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n"); } catch (Exception) { }
        failures.Clear();
        checkedChoices = 0;
        shotTaken = false;
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;

        yield return Walk(0);
        yield return Walk(1);

        VnContinue.Clear();
        yield return new ExitPlayMode();
        Append("확인한 선택지 " + checkedChoices + ", 어긋남 " + failures.Count);
        foreach (string f in failures) Append("FAIL " + f);
        Assert.Greater(checkedChoices, 0, "선택지를 하나도 만나지 못했다");
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }
}
