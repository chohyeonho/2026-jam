// 대본의 모든 선택지마다, 각 갈래를 고르면 그 갈래의 첫 대사 줄이 대사 창(Yarn의 LinePresenter)에 실제로 보이는지 본다.
// 처음부터 걷다가 선택지가 뜰 때마다 n번째를 고르고(길마다 n = 0, 1, 2 ...), 고른 뒤에는 넘기지 않고 기다리며 대사 창에 보인 줄을 적는다.
// 기대하는 첫 줄은 대본 파일(VNMain.yarn)에서 그 선택지 줄 아래로 들여쓴 첫 대사 줄이다(명령과 주석은 건너뛴다). 대본 글자는 바꾸지 않는다.
// 갈래 안 줄이 화면에 뜨지 않고 지나가면(선택 뒤 넘김이 한 번 더 들어가거나, 대사 창이 꺼진 채 지나가면) 실패다.
// 대사 넘김은 ContinueAtChoice 처럼 DialogueRunner.RequestNextLine, 선택지는 OptionItem.InvokeOptionSelected. 미니게임은 PuzzleFlow.Finish(true)로 건너뛴다.
// call: unity-test <worktree> EditMode ChoiceBranchFirstLine TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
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

public class ChoiceBranchFirstLine
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string YarnPath = "Assets/Dialogue/VNMain.yarn";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    // 고른 뒤 갈래의 첫 줄이 대사 창에 뜨기를 기다리는 시간(초). 그동안 넘기지 않는다.
    const double FirstLineWait = 6;
    static string Report => Folder + "선택지_갈래_첫줄_기록.txt";

    static readonly List<string> failures = new List<string>();
    static readonly HashSet<string> checkedBranches = new HashSet<string>();
    static List<(int indent, string text)> script;
    static int mostOptions;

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

    static string OptionText(MonoBehaviour option)
    {
        TMP_Text text = option == null ? null : option.GetComponentInChildren<TMP_Text>(true);
        return text == null ? "" : text.text;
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

    // 대사 창에 지금 보이는 줄의 글(빈칸, 줄바꿈, 꾸밈 태그를 뺀 것). 대사 창이 꺼져 있거나 투명하면 빈 글.
    static string ShownLine()
    {
        foreach (LinePresenter presenter in UnityEngine.Object.FindObjectsByType<LinePresenter>(FindObjectsSortMode.None))
        {
            if (presenter == null || !presenter.isActiveAndEnabled || presenter.lineText == null) continue;
            if (!presenter.lineText.gameObject.activeInHierarchy) continue;
            CanvasGroup group = presenter.GetComponent<CanvasGroup>();
            if (group != null && group.alpha < 0.01f) continue;
            string text = Norm(presenter.lineText.text);
            if (text.Length > 0) return text;
        }
        return "";
    }

    static string Norm(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = Regex.Replace(s, "<[^>]*>", "");
        var sb = new StringBuilder(s.Length);
        foreach (char c in s) if (!char.IsWhiteSpace(c)) sb.Append(c);
        return sb.ToString();
    }

    // 대본 줄에서 말만: 선택지 표시(->), 줄 태그(#...), 조건(<<if ...>>), 화자 이름(이름: )을 뗀다.
    static string Body(string line)
    {
        string s = (line ?? "").Trim();
        if (s.StartsWith("->")) s = s.Substring(2).Trim();
        int tag = s.IndexOf(" #", StringComparison.Ordinal);
        if (tag >= 0) s = s.Substring(0, tag);
        int cond = s.IndexOf("<<", StringComparison.Ordinal);
        if (cond > 0) s = s.Substring(0, cond);
        int colon = s.IndexOf(": ", StringComparison.Ordinal);
        if (colon > 0 && colon <= 12) s = s.Substring(colon + 2);
        return s.Trim();
    }

    static void LoadScript()
    {
        script = new List<(int, string)>();
        foreach (string raw in File.ReadAllLines(Path.GetFullPath(YarnPath)))
        {
            int indent = 0;
            int i = 0;
            for (; i < raw.Length && (raw[i] == ' ' || raw[i] == '\t'); i++) indent += raw[i] == '\t' ? 4 : 1;
            script.Add((indent, raw.Substring(i).TrimEnd()));
        }
    }

    // 화면의 선택지 글과 같은 대본의 선택지 줄마다, 그 아래로 들여쓴 첫 대사 줄. 갈래에 대사 줄이 없으면 넣지 않는다.
    static List<string> ExpectedFirstLines(string optionShown)
    {
        var found = new List<string>();
        string want = Norm(Body(optionShown));
        if (want.Length == 0) return found;
        for (int i = 0; i < script.Count; i++)
        {
            (int indent, string text) = script[i];
            if (!text.StartsWith("->") || Norm(Body(text)) != want) continue;
            for (int j = i + 1; j < script.Count; j++)
            {
                (int innerIndent, string inner) = script[j];
                if (inner.Length == 0 || inner.StartsWith("//")) continue;
                if (innerIndent <= indent) break;
                if (inner.StartsWith("<<")) continue;
                if (inner.StartsWith("->")) break;
                found.Add(Norm(Body(inner)));
                break;
            }
        }
        return found;
    }

    static bool Matches(string shown, List<string> expected)
    {
        if (shown.Length == 0) return false;
        foreach (string e in expected)
            if (e.Length > 0 && (shown.Contains(e) || (e.Contains(shown) && shown.Length >= e.Length / 2))) return true;
        return false;
    }

    static void Choose(MonoBehaviour item)
    {
        MethodInfo choose = item.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
        if (choose != null) { try { choose.Invoke(item, null); } catch (Exception) { } }
        else if (item is Button button) button.onClick.Invoke();
    }

    // 선택지에서 pick번째를 고르고, 넘기지 않은 채 그 갈래의 첫 줄이 대사 창에 보이는지 본다.
    static IEnumerator PickAndCheck(int pick)
    {
        yield return Wait(0.8);
        List<MonoBehaviour> now = Options();
        if (now.Count == 0) yield break;
        mostOptions = Math.Max(mostOptions, now.Count);
        MonoBehaviour item = now[Mathf.Clamp(pick, 0, now.Count - 1)];
        string option = OptionText(item);
        List<string> expected = ExpectedFirstLines(option);
        string all = string.Join(" | ", now.ConvertAll(OptionText));
        Append("   선택지 [" + all + "] 고름: " + option + " 기대하는 첫 줄: " + (expected.Count == 0 ? "(갈래에 대사 줄 없음)" : string.Join(" / ", expected)));

        // 사람처럼 먼저 고른 뒤(골라져 있음) 누른다.
        if (item is Selectable selectable) selectable.Select();
        yield return null;
        Choose(item);

        var seen = new List<string>();
        bool shown = false;
        bool pickedAgain = false;
        double began = Now;
        while (Now - began < FirstLineWait)
        {
            string line = ShownLine();
            if (line.Length > 0 && (seen.Count == 0 || seen[seen.Count - 1] != line)) seen.Add(line);
            if (expected.Count > 0 && Matches(line, expected)) { shown = true; break; }
            if (expected.Count == 0 && Now - began > 1.5) break;
            // 창이 그대로면 한 번만 다시 누른다(앞 누름이 창이 다 뜨기 전이었을 때).
            if (!pickedAgain && Now - began > 2 && Options().Count > 0)
            {
                pickedAgain = true;
                List<MonoBehaviour> again = Options();
                Choose(again[Mathf.Clamp(pick, 0, again.Count - 1)]);
            }
            yield return null;
        }

        checkedBranches.Add(option);
        Append("      본 줄: " + (seen.Count == 0 ? "(없음)" : string.Join(" / ", seen)) + (expected.Count == 0 ? "" : shown ? "  -> 첫 줄 보임" : "  -> 첫 줄 안 보임"));
        if (expected.Count > 0 && !shown)
            failures.Add("'" + option + "' 를 골랐는데 갈래의 첫 줄(" + string.Join(" / ", expected) + ")이 대사 창에 보이지 않았다. 본 줄: " + (seen.Count == 0 ? "(없음)" : string.Join(" / ", seen)));
    }

    static IEnumerator FreshScene()
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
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

        for (int step = 0; step < 600; step++)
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
                yield return PickAndCheck(pick);
                continue;
            }

            Next();
            yield return Wait(0.35);
        }
        failures.Add("길 " + pick + ": 600걸음 안에 끝에 닿지 않았다");
    }

    [UnityTest]
    public IEnumerator EveryBranchShowsItsFirstLine()
    {
        try { File.WriteAllText(Report, "선택지 갈래 첫 줄 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n"); } catch (Exception) { }
        failures.Clear();
        checkedBranches.Clear();
        mostOptions = 0;
        LoadScript();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;

        // 첫째 갈래만 고르는 길, 둘째만 고르는 길 ... 걸으며 만난 가장 많은 선택지 수만큼 걷는다.
        for (int pick = 0; pick < Math.Max(2, mostOptions) && pick < 6; pick++)
            yield return Walk(pick);

        VnContinue.Clear();
        yield return new ExitPlayMode();
        Append("확인한 갈래 " + checkedBranches.Count + ", 어긋남 " + failures.Count);
        foreach (string f in failures) Append("FAIL " + f);
        Assert.Greater(checkedBranches.Count, 0, "선택지를 하나도 만나지 못했다");
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }
}
