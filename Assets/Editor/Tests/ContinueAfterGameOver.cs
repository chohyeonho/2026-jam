// 미니게임에서 져 게임 오버가 뜬 뒤 '메인화면으로'를 누르면 메인화면의 '이어하기'가 켜져 있고,
// 누르면 미니게임 진입 직전 대목(VnContinue.BeforeMinigameNode)에서 다시 시작해 미니게임이 다시 열리는지 실제 단추로 걷는다.
// 별똥별 숨은 완화의 진 횟수(MeteorEasing.Losses)가 이 이어하기 뒤에도 남는지도 본다.
// 흐름은 ContinueFromMenu 를 따른다: VNMain.unity 를 열고 플레이 모드에 들어가 메인화면을 StartNew 로 넘긴다.
// 시험이 쓰는 PlayerPrefs(vn.progress, vn.choice, 진 횟수)는 시작 때 적어 두고 끝에 되돌린다.
// call: unity-test <worktree> EditMode ContinueAfterGameOver TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.Flow;
using BeforeJam.HairyBall;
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

public class ContinueAfterGameOver
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "게임오버_이어하기_기록.txt";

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

    static bool GameOverShown()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        return stage != null && stage.IsGameOverShown;
    }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
            if (m != null && m.IsShown) return m;
        return null;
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

    // 글이 label 인 보이는 단추. 게임 오버의 '메인화면으로', 메인화면의 '이어하기'.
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

    // 대사를 넘기고 선택지는 첫 것을 골라 stop 이 참이 될 때까지 걷는다. 미니게임은 건드리지 않는다(stop 이 미니게임을 본다).
    static IEnumerator WalkUntil(Func<bool> stop, int maxSteps, bool[] reached)
    {
        reached[0] = false;
        for (int step = 0; step < maxSteps; step++)
        {
            if (stop()) { reached[0] = true; yield break; }
            if (PuzzleFlow.IsRunning) { yield return Wait(0.5); continue; }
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

    [UnityTest]
    [Timeout(900000)]
    public IEnumerator FailMinigameThenContinue()
    {
        failures.Clear();
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ContinueAfterGameOver");
        int keptProgress = PlayerPrefs.GetInt(VnContinue.Key, VnContinue.None);
        string keptSpot = PlayerPrefs.GetString(VnChoiceSave.Key, "");
        int keptLosses = PlayerPrefs.GetInt(MeteorEasing.LossesKey, 0);
        VnContinue.Clear();

        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        var reached = new bool[1];
        int lossesAfterFail = -1;

        // 1. 처음부터 -> 미니게임까지 걷는다. 처음부터는 진 횟수를 0으로 되돌린다.
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        if (menu == null) failures.Add("메인화면이 없다");
        else
        {
            menu.StartNew();
            yield return WaitFor(() => ShownMenu() == null, 5);
            yield return Wait(1.5);
            Append("처음부터 뒤 진 횟수=" + MeteorEasing.Losses);
            yield return WalkUntil(() => PuzzleFlow.IsRunning, 200, reached);
            Append("미니게임 열림=" + reached[0] + " 진행값=" + VnContinue.Load() + " 노드=" + NodeName());
            if (!reached[0]) failures.Add("처음부터 걸어 미니게임에 닿지 못했다");
        }

        // 2. 미니게임 실패: 시간이 다 된 때(PlayerHealth)처럼 진 횟수를 하나 올리고 Finish(false).
        Button toMenu = null;
        if (failures.Count == 0)
        {
            yield return Wait(2);
            MeteorEasing.AddLoss();
            PuzzleFlow.Finish(false);
            lossesAfterFail = MeteorEasing.Losses;
            Append("실패 뒤 진 횟수=" + lossesAfterFail);

            // 3. '안 맞네' 줄을 넘겨 게임 오버 화면까지.
            yield return WalkUntil(GameOverShown, 40, reached);
            Append("게임 오버 뜸=" + reached[0] + " 노드=" + NodeName() + " 진행값=" + VnContinue.Load()
                + " 저장점=" + PlayerPrefs.GetString(VnChoiceSave.Key, "(없음)"));
            if (!reached[0]) failures.Add("미니게임 실패 뒤 게임 오버 화면이 뜨지 않았다");
            else
            {
                toMenu = FindButton("메인화면으로");
                if (toMenu == null) failures.Add("게임 오버 화면에 '메인화면으로' 단추가 없다");
            }
        }

        // 4. '메인화면으로' -> 메인화면.
        Button cont = null;
        if (toMenu != null)
        {
            toMenu.onClick.Invoke();
            yield return WaitFor(() => ShownMenu() != null && Runner() != null, 20);
            yield return Wait(1);
            Append("메인화면 뜸=" + (ShownMenu() != null) + " 진행값=" + VnContinue.Load()
                + " 저장점=" + PlayerPrefs.GetString(VnChoiceSave.Key, "(없음)") + " 진 횟수=" + MeteorEasing.Losses);
            if (ShownMenu() == null) failures.Add("'메인화면으로' 뒤 메인화면이 뜨지 않았다");

            // 5. '이어하기'가 켜져 있어야 한다.
            cont = FindButton("이어하기");
            Append("이어하기 단추 " + (cont == null ? "없음" : (cont.interactable ? "켜짐" : "꺼짐")));
            if (cont == null) failures.Add("메인화면에 '이어하기' 단추가 없다");
            else if (!cont.interactable) { failures.Add("게임 오버 뒤 '이어하기' 단추가 꺼져 있다"); cont = null; }
        }

        // 6. 누르면 미니게임 직전 대목에서 다시 시작해 미니게임이 다시 열린다.
        if (cont != null)
        {
            cont.onClick.Invoke();
            yield return WaitFor(() => ShownMenu() == null, 5);
            if (ShownMenu() != null) failures.Add("'이어하기'를 눌러도 메인화면이 그대로다");
            yield return Wait(1);
            string startedAt = NodeName();
            Append("이어하기 시작 노드=" + startedAt);
            if (startedAt != VnContinue.BeforeMinigameNode)
                failures.Add("이어하기가 미니게임 직전 대목(" + VnContinue.BeforeMinigameNode + ")이 아니라 " + startedAt + "에서 시작했다");
            yield return WalkUntil(() => PuzzleFlow.IsRunning, 200, reached);
            Append("이어하기 뒤 미니게임 다시 열림=" + reached[0] + " 진 횟수=" + MeteorEasing.Losses);
            if (!reached[0]) failures.Add("이어하기 뒤 미니게임이 다시 열리지 않았다");
        }

        if (lossesAfterFail >= 0 && MeteorEasing.Losses != lossesAfterFail)
            failures.Add("이어하기로 다시 들어가며 진 횟수가 " + lossesAfterFail + "에서 " + MeteorEasing.Losses + "로 바뀌었다");

        if (PuzzleFlow.IsRunning) PuzzleFlow.Abandon();
        yield return new ExitPlayMode();

        PlayerPrefs.SetInt(VnContinue.Key, keptProgress);
        if (string.IsNullOrEmpty(keptSpot)) PlayerPrefs.DeleteKey(VnChoiceSave.Key); else PlayerPrefs.SetString(VnChoiceSave.Key, keptSpot);
        PlayerPrefs.SetInt(MeteorEasing.LossesKey, keptLosses);
        PlayerPrefs.Save();

        Append("실패 " + failures.Count + "건");
        foreach (string f in failures) Append("  - " + f);
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }
}
