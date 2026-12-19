// 미니게임을 깬 뒤와 엔딩을 본 뒤의 이어하기가 차원문 앞 갈림(리본 물음, 차원문 배경)에서 시작하는지 실제 단추로 걷고 찍는다(현호님 12-19 11:24, 1124 생산 쪽지).
// 흐름은 ContinueFromMenu 와 PortalShot1101 을 따른다: VNMain.unity 를 열고 플레이 모드에 들어가 장면을 새로 불러 메인화면을 띄우고, 단추로 걷는다. 경우마다 시험 하나.
// 엔딩 화면의 넘김 입력은 누르지 않는다. 그 입력 뒤에 ShowEnding 이 하는 일(VnContinue.Save(EndingSeen), 빌드 0번 씬 VNMain 다시 열기)을 시험이 그대로 한다.
// 이어하기를 누르고 1초 뒤의 첫 화면을 1920x1080 으로 shots_1124 에 찍고, 기록.txt 에 노드, 줄 글, 배경을 적는다.
// 시험이 쓰는 PlayerPrefs(vn.progress, vn.choice, vn.beforeMinigameLine)는 시작 때 적어 두고 끝에 되돌린다.
// call: unity-test <worktree> EditMode ContinueBranchShot1124 TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.Core;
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

public class ContinueBranchShot1124
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\shots_1124\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "기록.txt";
    static string ShotPath(string name) => Folder + name + ".png";

    static readonly List<string> failures = new List<string>();
    static bool hadProgress, hadChoice, hadBeforeLine;
    static int keptProgress;
    static string keptChoice, keptBeforeLine;

    static void Append(string line)
    {
        try { Directory.CreateDirectory(Folder); File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Append("   CONSOLE " + type + ": " + condition);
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

    static string NodeName()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        return stage == null ? "(무대 없음)" : stage.CurrentNode;
    }

    static string Background()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        return stage == null ? "" : (stage.CurrentBackground ?? "");
    }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
            if (m != null && m.IsShown) return m;
        return null;
    }

    static string LineText()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            FieldInfo f = m.GetType().GetField("lineText", Any);
            if (f != null && f.GetValue(m) is TMP_Text text && text != null) return text.text ?? "";
        }
        return "";
    }

    static string Plain(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new System.Text.StringBuilder();
        foreach (char c in s.Replace("<br>", "")) if (!char.IsWhiteSpace(c)) sb.Append(c);
        return sb.ToString();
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

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception e) { Append("   RequestNextLine 예외: " + e.Message); } }
    }

    static Button FindButton(string label)
    {
        foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            TMP_Text text = b.GetComponentInChildren<TMP_Text>(true);
            if (text != null && text.text.Trim() == label) return b;
        }
        return null;
    }

    // 엔딩 화면(VisualNovelStage 의 endScreen)이 떠 있으면 참.
    static bool EndScreenShown()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        if (stage == null) return false;
        FieldInfo f = typeof(global::BeforeJam.VN.VisualNovelStage).GetField("endScreen", Any);
        GameObject go = f == null ? null : f.GetValue(stage) as GameObject;
        return go != null && go.activeInHierarchy;
    }

    static string Where()
    {
        return "노드=" + NodeName() + " | 줄=" + LineText().Replace("\n", "\\n") + " | 배경=" + Background() + " | 선택지 " + Options().Count;
    }

    static void SetResolution()
    {
        try
        {
            Type t = Type.GetType("UnityEditor.PlayModeWindow, UnityEditor");
            MethodInfo set = null;
            if (t != null)
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Static | BindingFlags.Public))
                    if (m.Name == "SetCustomRenderingResolution" && m.GetParameters().Length == 3) set = m;
            if (set == null) { Append("   PlayModeWindow.SetCustomRenderingResolution 없음"); return; }
            set.Invoke(null, new object[] { 1920u, 1080u, "ContinueBranchShot1124" });
        }
        catch (Exception e) { Append("   해상도 걸기 예외: " + e.GetType().Name + " " + e.Message); }
    }

    // 대사를 넘기며 stop 이 참이 될 때까지 걷는다. 미니게임은 성공으로 건너뛰고, 선택지는 prefer 가 든 것을, 없으면 첫 것을 고른다.
    static IEnumerator WalkUntil(Func<bool> stop, int maxSteps, bool[] reached, string prefer)
    {
        reached[0] = false;
        for (int step = 0; step < maxSteps; step++)
        {
            if (stop()) { reached[0] = true; yield break; }
            if (PuzzleFlow.IsRunning) { yield return Wait(1.5); PuzzleFlow.Finish(true); yield return Wait(2); continue; }
            List<MonoBehaviour> options = Options();
            if (options.Count > 0)
            {
                yield return Wait(1.0);
                MonoBehaviour pick = options[0];
                if (!string.IsNullOrEmpty(prefer))
                    foreach (MonoBehaviour o in options) if (OptionText(o).Contains(prefer)) { pick = o; break; }
                Append("   선택: " + OptionText(pick));
                MethodInfo choose = pick.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
                if (choose != null) { try { choose.Invoke(pick, null); } catch (Exception e) { Append("   선택 예외: " + e.Message); } }
                yield return Wait(0.8);
                continue;
            }
            Next();
            yield return Wait(0.5);
        }
        reached[0] = stop();
    }

    static IEnumerator FreshScene()
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
    }

    static IEnumerator StartNewGame()
    {
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        if (menu == null) { failures.Add("메인화면이 없다"); yield break; }
        menu.StartNew();
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Wait(1.5);
    }

    // 일시정지 -> '메인화면' 단추 -> 메인화면.
    static IEnumerator PauseToMenu(string name)
    {
        PauseMenu.SetPaused(true);
        yield return Wait(0.5);
        Button toMenu = FindButton("메인화면");
        if (toMenu == null) { failures.Add(name + ": 일시정지에 '메인화면' 단추가 없다"); yield break; }
        toMenu.onClick.Invoke();
        yield return WaitFor(() => ShownMenu() != null && Runner() != null, 20);
        yield return Wait(1);
        if (ShownMenu() == null) failures.Add(name + ": 메인화면이 뜨지 않았다");
    }

    // 엔딩 화면이 뜬 뒤: ShowEnding 이 넘김 입력 뒤에 하는 일(진행값 EndingSeen 적기, 빌드 0번 씬 VNMain 다시 열기)을 그대로 한다.
    static IEnumerator EndingToMenu(string name)
    {
        yield return Wait(2);
        VnContinue.Save(VnContinue.EndingSeen);
        yield return FreshScene();
        if (ShownMenu() == null) failures.Add(name + ": 엔딩 뒤 메인화면이 뜨지 않았다");
    }

    // 메인화면의 '이어하기'를 누르고 1초 뒤의 첫 화면을 찍는다.
    static IEnumerator PressContinue(string name)
    {
        Append("   누르기 전 저장: 진행값=" + VnContinue.Load() + " 저장점=" + PlayerPrefs.GetString(VnChoiceSave.Key, "(없음)"));
        Button cont = FindButton("이어하기");
        if (cont == null) { failures.Add(name + ": 메인화면에 '이어하기' 단추가 없다"); yield break; }
        if (!cont.interactable) { failures.Add(name + ": '이어하기' 단추가 꺼져 있다"); yield break; }
        cont.onClick.Invoke();
        yield return WaitFor(() => ShownMenu() == null, 5);
        if (ShownMenu() != null) { failures.Add(name + ": '이어하기'를 눌러도 메인화면이 그대로다"); yield break; }
        yield return Wait(1.0);
        string path = ShotPath(name);
        try { Directory.CreateDirectory(Folder); if (File.Exists(path)) File.Delete(path); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(path);
        for (int w = 0; w < 300 && !File.Exists(path); w++) yield return null;
        yield return Wait(0.3);
        Append(" " + name + ".png 있음=" + File.Exists(path) + " 화면 " + Screen.width + "x" + Screen.height);
        Append("   이어하기 1초 뒤: " + Where());
        if (!File.Exists(path)) failures.Add(name + ": 그림 파일이 생기지 않았다");
    }

    // 차원문 앞 갈림(리본 물음의 노드)과 차원문 배경인가.
    static void AssertBranch(string name)
    {
        if (NodeName() != VnContinue.PortalChoiceNode && NodeName() != VnContinue.BeforeBranchNode)
            failures.Add(name + ": 갈림길(" + VnContinue.PortalChoiceNode + ")이 아니라 " + Where());
        if (!Background().Contains("portal"))
            failures.Add(name + ": 배경이 차원문이 아니라 '" + Background() + "'");
    }

    static IEnumerator Open(string name, string title)
    {
        failures.Clear();
        Append("");
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ContinueBranchShot1124 " + name + ": " + title);
        hadProgress = PlayerPrefs.HasKey(VnContinue.Key);
        keptProgress = PlayerPrefs.GetInt(VnContinue.Key, VnContinue.None);
        hadChoice = PlayerPrefs.HasKey(VnChoiceSave.Key);
        keptChoice = PlayerPrefs.GetString(VnChoiceSave.Key, "");
        hadBeforeLine = PlayerPrefs.HasKey(VnContinue.BeforeMinigameLineKey);
        keptBeforeLine = PlayerPrefs.GetString(VnContinue.BeforeMinigameLineKey, "");
        SetResolution();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
    }

    static IEnumerator Close()
    {
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        if (hadProgress) PlayerPrefs.SetInt(VnContinue.Key, keptProgress); else PlayerPrefs.DeleteKey(VnContinue.Key);
        if (hadChoice) PlayerPrefs.SetString(VnChoiceSave.Key, keptChoice); else PlayerPrefs.DeleteKey(VnChoiceSave.Key);
        if (hadBeforeLine) PlayerPrefs.SetString(VnContinue.BeforeMinigameLineKey, keptBeforeLine); else PlayerPrefs.DeleteKey(VnContinue.BeforeMinigameLineKey);
        PlayerPrefs.Save();
        foreach (string f in failures) Append("   FAIL " + f);
        if (failures.Count == 0) Append("   통과");
    }

    static void SetOldSave(int progress, string node, int lineCount, string background)
    {
        VnContinue.Clear();
        PlayerPrefs.SetInt(VnContinue.Key, progress);
        var point = new VnChoicePoint { node = node, atLine = true, lineCount = lineCount, background = background };
        PlayerPrefs.SetString(VnChoiceSave.Key, JsonUtility.ToJson(point));
        PlayerPrefs.Save();
    }

    [UnityTest]
    [Timeout(900000)]
    public IEnumerator ContinueBranchShot1124_가_AfterMinigame()
    {
        yield return Open("가", "미니게임을 깬 직후(리본 물음 전) 메인으로 나가 이어하기");
        yield return StartNewGame();
        var reached = new bool[1];
        yield return WalkUntil(() => NodeName() == "Floor1_After" && LineText().Length > 0 && Options().Count == 0, 400, reached, null);
        if (!reached[0]) failures.Add("가: 미니게임 뒤 차원문 대사에 닿지 못했다(" + Where() + ")");
        else
        {
            yield return Wait(1);
            Append("   나가기 전: " + Where());
            yield return PauseToMenu("가");
            if (ShownMenu() != null) { yield return PressContinue("가"); AssertBranch("가"); }
        }
        yield return Close();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    [UnityTest]
    [Timeout(900000)]
    public IEnumerator ContinueBranchShot1124_나_BigEnding()
    {
        yield return Open("나", "풀어 준다 -> 큰 엔딩 끝까지 -> 메인 -> 이어하기");
        yield return StartNewGame();
        var reached = new bool[1];
        yield return WalkUntil(EndScreenShown, 600, reached, "풀어 준다");
        if (!reached[0]) failures.Add("나: 큰 엔딩 화면에 닿지 못했다(" + Where() + ")");
        else
        {
            Append("   엔딩 화면: " + Where());
            yield return EndingToMenu("나");
            if (ShownMenu() != null) { yield return PressContinue("나"); AssertBranch("나"); }
        }
        yield return Close();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    [UnityTest]
    [Timeout(900000)]
    public IEnumerator ContinueBranchShot1124_다_SmallEnding()
    {
        yield return Open("다", "풀어 주지 않는다 -> 작은 엔딩 끝까지 -> 메인 -> 이어하기");
        yield return StartNewGame();
        var reached = new bool[1];
        yield return WalkUntil(EndScreenShown, 600, reached, "않는다");
        if (!reached[0]) failures.Add("다: 작은 엔딩 화면에 닿지 못했다(" + Where() + ")");
        else
        {
            Append("   엔딩 화면: " + Where());
            yield return EndingToMenu("다");
            if (ShownMenu() != null) { yield return PressContinue("다"); AssertBranch("다"); }
        }
        yield return Close();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    [UnityTest]
    [Timeout(900000)]
    public IEnumerator ContinueBranchShot1124_라_PauseInEnding()
    {
        yield return Open("라", "엔딩 도중 일시정지로 메인 -> 이어하기");
        yield return StartNewGame();
        var reached = new bool[1];
        int endingLines = 0;
        yield return WalkUntil(() => VnContinue.IsEndingNode(NodeName()) && LineText().Length > 0 && Options().Count == 0 && ++endingLines > 3, 600, reached, "풀어 준다");
        if (!reached[0]) failures.Add("라: 엔딩 노드에 닿지 못했다(" + Where() + ")");
        else
        {
            Append("   나가기 전: " + Where());
            yield return PauseToMenu("라");
            if (ShownMenu() != null) { yield return PressContinue("라"); AssertBranch("라"); }
        }
        yield return Close();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    [UnityTest]
    [Timeout(900000)]
    public IEnumerator ContinueBranchShot1124_마_OldEndingSave()
    {
        yield return Open("마", "엔딩 노드 안에 적힌 옛 저장만 있을 때 이어하기");
        SetOldSave(VnContinue.MinigameCleared, "Ending", 3, "morning");
        yield return FreshScene();
        if (ShownMenu() == null) failures.Add("마: 메인화면이 뜨지 않았다");
        else { yield return PressContinue("마"); AssertBranch("마"); }
        yield return Close();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    [UnityTest]
    [Timeout(900000)]
    public IEnumerator ContinueBranchShot1124_바_BeforeMinigame()
    {
        yield return Open("바", "미니게임 전(털 빗기 도중) 메인 -> 이어하기는 미니게임 직전 줄");
        yield return StartNewGame();
        var reached = new bool[1];
        string last = "";
        yield return WalkUntil(() =>
        {
            if (!PuzzleFlow.IsRunning && LineText().Length > 0) last = LineText();
            return PuzzleFlow.IsRunning;
        }, 400, reached, null);
        if (!reached[0]) failures.Add("바: 미니게임에 닿지 못했다(" + Where() + ")");
        else
        {
            yield return Wait(3);
            Append("   미니게임 직전 줄: " + last.Replace("\n", "\\n"));
            yield return PauseToMenu("바");
            if (ShownMenu() != null)
            {
                yield return PressContinue("바");
                if (!NodeName().StartsWith("Floor1")) failures.Add("바: 1층(미니게임 직전 대목)이 아니라 " + Where());
                if (Plain(LineText()) != Plain(last)) failures.Add("바: 미니게임 직전 줄 '" + last + "'이 아니라 '" + LineText() + "'");
            }
        }
        yield return Close();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    // 현호님 그림(밤 가게 앞, '자, 그럼 오늘도 돈 벌러 가 볼까...')의 경우: 미니게임을 깼다는 진행값 옆에 처음 가게 앞(Start)의 줄 저장점이 남아 있을 때.
    [UnityTest]
    [Timeout(900000)]
    public IEnumerator ContinueBranchShot1124_사_StaleStartSave()
    {
        yield return Open("사", "진행값은 미니게임을 깸인데 처음 가게 앞의 줄 저장점이 남아 있을 때 이어하기");
        SetOldSave(VnContinue.MinigameCleared, "Start", 20, "opening");
        yield return FreshScene();
        if (ShownMenu() == null) failures.Add("사: 메인화면이 뜨지 않았다");
        else { yield return PressContinue("사"); AssertBranch("사"); }
        yield return Close();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }
}
