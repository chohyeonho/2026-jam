// 일시정지의 '메인화면'으로 나간 뒤 메인화면의 '이어하기'가 그 자리로 돌아오는지 실제 단추로 걷는다.
// 세 곳: 대사 도중, 털 빗기(미니게임) 도중, 선택지 앞. 그리고 엔딩 안에서 나가면 차원문 앞(리본 선택지)으로 돌아오는지. 단추는 일시정지 열기 -> '메인화면' 단추 -> 메인화면 -> '이어하기' 단추.
// 흐름은 StallWalk 를 따른다: VNMain.unity 를 열고 플레이 모드에 들어가 메인 메뉴를 StartNew 로 넘긴다.
// 시험이 쓰는 PlayerPrefs(vn.progress, vn.spot)는 시작 때 적어 두고 끝에 되돌린다.
// call: unity-test <worktree> EditMode ContinueFromMenu TestName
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

public class ContinueFromMenu
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "메인화면_이어하기_기록.txt";
    static string ShotPath => Folder + "메인화면_이어하기.png";

    static readonly List<string> failures = new List<string>();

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

    static string NodeName()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        return stage == null ? "(무대 없음)" : stage.CurrentNode;
    }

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
            FieldInfo f = m.GetType().GetField("lineText", Any);
            if (f != null && f.GetValue(m) is TMP_Text text) return text;
        }
        return null;
    }

    static string LineText()
    {
        TMP_Text t = Line();
        return t == null ? "" : t.text;
    }

    static int OptionCount()
    {
        int n = 0;
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (m != null && m.GetType().Name == "OptionItem" && m.gameObject.activeInHierarchy) n++;
        return n;
    }

    static MonoBehaviour FirstOption()
    {
        MonoBehaviour first = null;
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "OptionItem" || !m.gameObject.activeInHierarchy) continue;
            if (first == null || m.transform.GetSiblingIndex() < first.transform.GetSiblingIndex()) first = m;
        }
        return first;
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception e) { Append("RequestNextLine 예외: " + e.Message); } }
    }

    // 글이 label 인 보이는 단추. 일시정지의 '메인화면', 메인화면의 '이어하기'.
    static Button FindButton(string label)
    {
        foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            TMP_Text text = b.GetComponentInChildren<TMP_Text>(true);
            if (text != null && text.text.Trim() == label) return b;
        }
        return null;
    }

    static IEnumerator FreshScene()
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
    }

    // 대사를 넘기며 stop 이 참이 될 때까지 걷는다. 미니게임은 stop 이 아니면 성공으로 건너뛰고, 선택지는 첫 것을 고른다.
    static IEnumerator WalkUntil(Func<bool> stop, int maxSteps, bool[] reached)
    {
        reached[0] = false;
        for (int step = 0; step < maxSteps; step++)
        {
            if (stop()) { reached[0] = true; yield break; }
            if (PuzzleFlow.IsRunning) { yield return Wait(1.5); PuzzleFlow.Finish(true); yield return Wait(2); continue; }
            MonoBehaviour option = OptionCount() > 0 ? FirstOption() : null;
            if (option != null)
            {
                yield return Wait(1.0);
                MethodInfo choose = option.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
                if (choose != null) { try { choose.Invoke(option, null); } catch (Exception e) { Append("   선택 예외: " + e.Message); } }
                yield return Wait(0.8);
                continue;
            }
            Next();
            yield return Wait(0.5);
        }
        reached[0] = stop();
    }

    // 일시정지 -> '메인화면' -> 메인화면 -> '이어하기'. 돌아온 노드를 돌려준다(못 오면 null).
    static IEnumerator PauseMenuContinue(string name, string[] node, bool shot)
    {
        node[0] = null;
        PauseMenu.SetPaused(true);
        yield return Wait(0.5);
        Button toMenu = FindButton("메인화면");
        if (toMenu == null) { failures.Add(name + ": 일시정지에 '메인화면' 단추가 없다"); yield break; }
        toMenu.onClick.Invoke();
        yield return WaitFor(() => ShownMenu() != null && Runner() != null, 20);
        yield return Wait(1);
        if (ShownMenu() == null) { failures.Add(name + ": 메인화면이 뜨지 않았다"); yield break; }
        Append("   적힌 자리: " + PlayerPrefs.GetString(VnChoiceSave.Key, "(없음)"));
        Button cont = FindButton("이어하기");
        if (cont == null) { failures.Add(name + ": 메인화면에 '이어하기' 단추가 없다"); yield break; }
        if (!cont.interactable) { failures.Add(name + ": '이어하기' 단추가 꺼져 있다"); yield break; }
        cont.onClick.Invoke();
        yield return WaitFor(() => ShownMenu() == null, 5);
        if (ShownMenu() != null) { failures.Add(name + ": '이어하기'를 눌러도 메인화면이 그대로다"); yield break; }
        yield return Wait(1.5);
        if (shot)
        {
            try { if (File.Exists(ShotPath)) File.Delete(ShotPath); } catch (Exception) { }
            ScreenCapture.CaptureScreenshot(ShotPath);
            for (int w = 0; w < 300 && !File.Exists(ShotPath); w++) yield return null;
            Append("   그림 " + ShotPath + " 있음=" + File.Exists(ShotPath));
        }
        node[0] = NodeName();
    }

    static string Where()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        TMP_Text t = Line();
        return "노드=" + NodeName() + " 배경=" + (stage == null ? "" : stage.CurrentBackground) + " 초상=" + (stage == null ? "" : stage.CurrentPortrait)
            + " 줄=" + (t == null ? "" : t.text.Replace("\n", "\\n"));
    }

    // 이어하기 뒤 배경이 비어 있지 않은가(현호님 12-19 10:25, 이어하기로 들어가면 배경이 검게 빔): 배경 이름이 있고 배경 그림 칸에 그림이 걸려 켜져 있다.
    // 비었으면 그 까닭을, 아니면 null 을 돌려준다.
    static string BackgroundGap()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        if (stage == null) return "무대가 없다";
        if (string.IsNullOrEmpty(stage.CurrentBackground)) return "배경 이름이 비었다";
        FieldInfo f = typeof(global::BeforeJam.VN.VisualNovelStage).GetField("background", Any);
        Image image = f != null ? f.GetValue(stage) as Image : null;
        if (image == null) return "배경 그림 칸이 없다";
        if (!image.enabled || image.sprite == null) return "배경 그림이 걸려 있지 않다(배경 " + stage.CurrentBackground + ")";
        return null;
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

    [UnityTest]
    [Timeout(1500000)]
    public IEnumerator ContinueFromMenuThreePlaces()
    {
        failures.Clear();
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ContinueFromMenu");
        int keptProgress = PlayerPrefs.GetInt(VnContinue.Key, VnContinue.None);
        string keptSpot = PlayerPrefs.GetString(VnChoiceSave.Key, "");
        VnContinue.Clear();

        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        var reached = new bool[1];
        var node = new string[1];

        // 0. 저장이 없으면 '이어하기'는 꺼져 있다.
        yield return FreshScene();
        Button none = FindButton("이어하기");
        Append("저장 없음: 이어하기 단추 " + (none == null ? "없음" : (none.interactable ? "켜짐" : "꺼짐")));
        if (none == null || none.interactable) failures.Add("저장이 없는데 '이어하기'가 켜져 있다(또는 없다)");

        // 1. 대사 도중: 처음 노드에서 몇 줄 넘긴 뒤 나간다.
        Append("=== 대사 도중");
        yield return StartNewGame();
        int lines = 0;
        yield return WalkUntil(() => ++lines > 4 && Line() != null && Line().text.Length > 0 && OptionCount() == 0 && !PuzzleFlow.IsRunning, 40, reached);
        string before = NodeName();
        string bg = Stage() != null ? Stage().CurrentBackground : "";
        string beforeLine = LineText();
        Append("   나가기 전: " + Where());
        yield return PauseMenuContinue("대사 도중", node, true);
        Append("   돌아온 뒤: " + Where());
        if (node[0] != null && BackgroundGap() != null) failures.Add("대사 도중: 이어하기 뒤 " + BackgroundGap());
        // 노드 처음이 아니라 나간 그 줄이 다시 보여야 한다.
        if (node[0] != null && LineText() != beforeLine) failures.Add("대사 도중: 나간 줄 '" + beforeLine + "'이 아니라 '" + LineText() + "'이 보인다");
        if (node[0] != null && node[0] != before) failures.Add("대사 도중: " + before + "에서 나갔는데 " + node[0] + "로 돌아왔다");
        if (node[0] != null && Stage() != null && Stage().CurrentBackground != bg) failures.Add("대사 도중: 배경이 " + bg + "가 아니라 " + Stage().CurrentBackground);

        // 2. 털 빗기 도중: 미니게임이 열릴 때까지 걷고, 열린 채 나간다. 이어하기로 돌아와 넘기면 미니게임이 다시 열려야 한다.
        Append("=== 털 빗기 도중");
        yield return StartNewGame();
        yield return WalkUntil(() => PuzzleFlow.IsRunning, 400, reached);
        if (!reached[0]) failures.Add("털 빗기 도중: 미니게임에 닿지 못했다");
        else
        {
            yield return Wait(2);
            before = NodeName();
            // 미니게임을 연 명령 바로 앞의 줄. 이어하기는 이 줄에서 멈추고, 넘기면 미니게임이 다시 열린다.
            string puzzleLine = LineText();
            Append("   나가기 전: " + Where() + " 미니게임 " + PuzzleFlow.Number);
            yield return PauseMenuContinue("털 빗기 도중", node, false);
            Append("   돌아온 뒤: " + Where() + " 미니게임 열림=" + PuzzleFlow.IsRunning);
            if (node[0] != null && BackgroundGap() != null) failures.Add("털 빗기 도중: 이어하기 뒤 " + BackgroundGap());
            if (node[0] != null && (PuzzleFlow.IsRunning || LineText() != puzzleLine))
                failures.Add("털 빗기 도중: 미니게임 앞 줄 '" + puzzleLine + "'이 아니라 '" + LineText() + "'(미니게임 열림=" + PuzzleFlow.IsRunning + ")");
            if (node[0] != null && node[0] != before) failures.Add("털 빗기 도중: " + before + "에서 나갔는데 " + node[0] + "로 돌아왔다");
            if (node[0] != null)
            {
                yield return WalkUntil(() => PuzzleFlow.IsRunning, 200, reached);
                Append("   미니게임 다시 열림=" + reached[0]);
                if (!reached[0]) failures.Add("털 빗기 도중: 이어하기 뒤 미니게임이 다시 열리지 않았다");
                else PuzzleFlow.Finish(true);
                yield return Wait(2);
            }
        }

        // 3. 선택지 앞: 첫 선택지가 뜰 때까지 걷고 그 앞에서 나간다. 이어하기로 돌아와 넘기면 같은 선택지가 다시 떠야 한다.
        Append("=== 선택지 앞");
        yield return StartNewGame();
        yield return WalkUntil(() => OptionCount() > 0, 400, reached);
        if (!reached[0]) failures.Add("선택지 앞: 선택지에 닿지 못했다");
        else
        {
            before = NodeName();
            string choiceLine = LineText();
            Append("   나가기 전: " + Where() + " 선택지 " + OptionCount());
            yield return PauseMenuContinue("선택지 앞", node, false);
            Append("   돌아온 뒤: " + Where() + " 선택지 " + OptionCount());
            if (node[0] != null && BackgroundGap() != null) failures.Add("선택지 앞: 이어하기 뒤 " + BackgroundGap());
            // 선택지 화면의 줄은 선택지 창이 함께 보인다(대사 창은 빨리 넘기는 동안 꺼져 있다). 줄은 ContinueAtChoice 가 본다. 여기서는 선택지가 곧바로 보이는지 본다.
            if (node[0] != null && OptionCount() == 0)
                failures.Add("선택지 앞: 이어하기 뒤 선택지가 곧바로 보이지 않는다(나가기 전 줄 '" + choiceLine + "')");
            if (node[0] != null && node[0] != before) failures.Add("선택지 앞: " + before + "에서 나갔는데 " + node[0] + "로 돌아왔다");
            if (node[0] != null)
            {
                yield return WalkUntil(() => OptionCount() > 0, 200, reached);
                Append("   선택지 다시 뜸=" + reached[0] + " (" + Where() + ")");
                if (!reached[0] || NodeName() != before) failures.Add("선택지 앞: 이어하기 뒤 " + before + "의 선택지가 다시 뜨지 않았다");
            }
        }

        // 4. 엔딩 안: 리본 선택지(차원문 앞 갈림)를 지나 엔딩 노드에 들어가 몇 줄 넘긴 뒤 나간다(현호님 12-19 10:45).
        // 이어하기는 엔딩 안의 그 줄이 아니라 차원문 앞, 리본 선택지 화면으로 돌아와야 한다. 배경도 그 자리 것(차원문)이다.
        Append("=== 엔딩 안");
        yield return StartNewGame();
        string portalBg = null;
        int endingLines = 0;
        yield return WalkUntil(() =>
        {
            if (NodeName() == VnContinue.PortalChoiceNode && OptionCount() > 0 && Stage() != null) portalBg = Stage().CurrentBackground;
            return VnContinue.IsEndingNode(NodeName()) && Line() != null && Line().text.Length > 0 && OptionCount() == 0 && ++endingLines > 3;
        }, 600, reached);
        if (!reached[0]) failures.Add("엔딩 안: 엔딩 노드에 닿지 못했다(" + Where() + ")");
        else
        {
            string endingLine = LineText();
            Append("   나가기 전: " + Where() + " 차원문 앞 배경=" + portalBg);
            yield return PauseMenuContinue("엔딩 안", node, false);
            Append("   돌아온 뒤: " + Where() + " 선택지 " + OptionCount());
            if (node[0] != null && BackgroundGap() != null) failures.Add("엔딩 안: 이어하기 뒤 " + BackgroundGap());
            if (node[0] != null && node[0] != VnContinue.PortalChoiceNode)
                failures.Add("엔딩 안: 차원문 앞(" + VnContinue.PortalChoiceNode + ")이 아니라 " + node[0] + "로 돌아왔다(나간 줄 '" + endingLine + "', 보이는 줄 '" + LineText() + "')");
            if (node[0] != null && OptionCount() == 0) failures.Add("엔딩 안: 이어하기 뒤 리본 선택지가 곧바로 보이지 않는다");
            if (node[0] != null && portalBg != null && Stage() != null && Stage().CurrentBackground != portalBg)
                failures.Add("엔딩 안: 배경이 차원문 앞의 " + portalBg + "가 아니라 " + Stage().CurrentBackground);
        }

        yield return new ExitPlayMode();
        PlayerPrefs.SetInt(VnContinue.Key, keptProgress);
        if (string.IsNullOrEmpty(keptSpot)) PlayerPrefs.DeleteKey(VnChoiceSave.Key); else PlayerPrefs.SetString(VnChoiceSave.Key, keptSpot);
        PlayerPrefs.Save();
        foreach (string f in failures) Append("FAIL " + f);
        Append("끝: 실패 " + failures.Count);
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    // 이어하기는 이 판에서 마지막으로 지나간 선택지 바로 앞에서 그 선택지를 다시 묻는다(현호님 12-19 11:24, 11:50).
    // 가: 첫 선택지를 지나 몇 줄 뒤('...말이 쉽죠.' 근처) 나가면 그 선택지가 다시 뜬다. 배경도 그때 것이다.
    // 나: 선택지 전에 나가면 나간 그 줄에서 간다.
    // 다: 미니게임을 깬 뒤 나가면 차원문 앞 리본 물음이 뜬다.
    // call: unity-test <worktree> EditMode ContinueLastChoice TestName
    [UnityTest]
    [Timeout(1500000)]
    public IEnumerator ContinueLastChoiceThreeCases()
    {
        failures.Clear();
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ContinueLastChoice");
        int keptProgress = PlayerPrefs.GetInt(VnContinue.Key, VnContinue.None);
        string keptSpot = PlayerPrefs.GetString(VnChoiceSave.Key, "");
        VnContinue.Clear();

        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        var reached = new bool[1];
        var node = new string[1];

        // 가. 첫 선택지를 지나 세 줄 뒤에 나간다.
        Append("=== 가: 선택지 지난 뒤");
        yield return StartNewGame();
        yield return WalkUntil(() => OptionCount() > 0, 400, reached);
        if (!reached[0]) failures.Add("가: 첫 선택지에 닿지 못했다");
        else
        {
            string choiceNode = NodeName();
            string choiceBg = Stage() != null ? Stage().CurrentBackground : "";
            int after = 0;
            yield return WalkUntil(() => OptionCount() == 0 && Line() != null && Line().text.Length > 0 && ++after > 3, 40, reached);
            Append("   나가기 전: " + Where());
            yield return PauseMenuContinue("가", node, false);
            Append("   돌아온 뒤: " + Where() + " 선택지 " + OptionCount());
            if (node[0] != null && OptionCount() == 0) failures.Add("가: 이어하기 뒤 지나간 선택지가 다시 뜨지 않았다(" + Where() + ")");
            if (node[0] != null && node[0] != choiceNode) failures.Add("가: " + choiceNode + "의 선택지가 아니라 " + node[0] + "로 돌아왔다");
            if (node[0] != null && Stage() != null && Stage().CurrentBackground != choiceBg) failures.Add("가: 배경이 선택지 때의 " + choiceBg + "가 아니라 " + Stage().CurrentBackground);
            if (node[0] != null && BackgroundGap() != null) failures.Add("가: 이어하기 뒤 " + BackgroundGap());
        }

        // 나. 선택지 전, 네 줄 뒤에 나간다.
        Append("=== 나: 선택지 전");
        yield return StartNewGame();
        int lines = 0;
        yield return WalkUntil(() => ++lines > 4 && Line() != null && Line().text.Length > 0 && OptionCount() == 0 && !PuzzleFlow.IsRunning, 40, reached);
        string beforeNode = NodeName();
        string beforeLine = LineText();
        Append("   나가기 전: " + Where());
        yield return PauseMenuContinue("나", node, false);
        Append("   돌아온 뒤: " + Where());
        if (node[0] != null && LineText() != beforeLine) failures.Add("나: 나간 줄 '" + beforeLine + "'이 아니라 '" + LineText() + "'이 보인다");
        if (node[0] != null && node[0] != beforeNode) failures.Add("나: " + beforeNode + "에서 나갔는데 " + node[0] + "로 돌아왔다");
        if (node[0] != null && OptionCount() > 0) failures.Add("나: 선택지 전에 나갔는데 선택지가 떴다");

        // 다. 미니게임을 깨고 리본 물음 전에 나간다.
        Append("=== 다: 미니게임 깬 뒤");
        yield return StartNewGame();
        int cleared = 0;
        yield return WalkUntil(() => VnContinue.Load() >= VnContinue.MinigameCleared && !PuzzleFlow.IsRunning
            && (NodeName() == VnContinue.PortalChoiceNode && OptionCount() > 0
                || OptionCount() == 0 && Line() != null && Line().text.Length > 0 && ++cleared > 2), 600, reached);
        if (!reached[0]) failures.Add("다: 미니게임을 깨고 대사로 돌아오지 못했다(" + Where() + ")");
        else
        {
            Append("   나가기 전: " + Where());
            yield return PauseMenuContinue("다", node, false);
            Append("   돌아온 뒤: " + Where() + " 선택지 " + OptionCount());
            if (node[0] != null && node[0] != VnContinue.PortalChoiceNode && node[0] != VnContinue.BeforeBranchNode)
                failures.Add("다: 차원문 앞 리본 물음이 아니라 " + node[0] + "로 돌아왔다");
            if (node[0] != null && OptionCount() == 0)
            {
                yield return WalkUntil(() => OptionCount() > 0, 40, reached);
                if (!reached[0] || NodeName() != VnContinue.PortalChoiceNode) failures.Add("다: 이어하기 뒤 리본 물음이 뜨지 않았다(" + Where() + ")");
            }
            else if (node[0] != null && NodeName() != VnContinue.PortalChoiceNode) failures.Add("다: 뜬 선택지가 리본 물음이 아니다(" + Where() + ")");
        }

        yield return new ExitPlayMode();
        PlayerPrefs.SetInt(VnContinue.Key, keptProgress);
        if (string.IsNullOrEmpty(keptSpot)) PlayerPrefs.DeleteKey(VnChoiceSave.Key); else PlayerPrefs.SetString(VnChoiceSave.Key, keptSpot);
        PlayerPrefs.Save();
        foreach (string f in failures) Append("FAIL " + f);
        Append("끝 ContinueLastChoice: 실패 " + failures.Count);
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }
}
