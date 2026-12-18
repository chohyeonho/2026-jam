// 저장에 남는 것은 가장 최근 판의 가장 최근 자리 하나이고, '처음부터'는 판 저장(VnSaveKeys.Run)을 모두 지우며 설정 값은 남기는지 본다.
// (가) 깬 판 뒤 처음부터로 새 판을 시작해 털 빗기 전에 메인화면으로 나가면, 이어하기가 갈래 직전이 아니라 그 자리로 간다.
// (나) 예전 판 값(갈래 직전 진행값, 리본 선택지 저장점, 그 자리)을 남긴 채 시작해도 같다.
// (다) 판 저장 키를 모두 채운 뒤 처음부터를 누르면 모두 비고, 설정 값(소리 크기 셋)은 남는다.
// 흐름은 ContinueFromMenu 를 따른다. 시험이 쓰는 PlayerPrefs 는 시작 때 적어 두고 끝에 되돌린다.
// call: unity-test <worktree> EditMode SaveLatestOnly TestName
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

public class SaveLatestOnly
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string OldChoiceNode = "RibbonChoice";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "저장_최근판_기록.txt";

    static readonly string[] IntKeys = { VnContinue.Key, VnSaveKeys.MeteorLosses, GameSettings.MasterKey, GameSettings.BgmKey, GameSettings.SfxKey };
    static readonly string[] StringKeys = { VnChoiceSave.Key, VnContinue.SpotKey };

    static readonly List<string> failures = new List<string>();
    readonly Dictionary<string, object> kept = new Dictionary<string, object>();

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    void Keep()
    {
        kept.Clear();
        foreach (string k in IntKeys) kept[k] = PlayerPrefs.HasKey(k) ? (object)PlayerPrefs.GetInt(k) : null;
        foreach (string k in StringKeys) kept[k] = PlayerPrefs.HasKey(k) ? (object)PlayerPrefs.GetString(k) : null;
    }

    void Restore()
    {
        foreach (KeyValuePair<string, object> p in kept)
        {
            if (p.Value == null) PlayerPrefs.DeleteKey(p.Key);
            else if (p.Value is int i) PlayerPrefs.SetInt(p.Key, i);
            else PlayerPrefs.SetString(p.Key, (string)p.Value);
        }
        PlayerPrefs.Save();
    }

    static void WriteOldRun()
    {
        PlayerPrefs.SetInt(VnContinue.Key, VnContinue.MinigameCleared);
        PlayerPrefs.SetString(VnChoiceSave.Key, JsonUtility.ToJson(new VnChoicePoint { node = OldChoiceNode }));
        PlayerPrefs.SetString(VnContinue.SpotKey, JsonUtility.ToJson(new VnContinue.Spot { node = OldChoiceNode }));
        PlayerPrefs.SetInt(VnSaveKeys.MeteorLosses, 2);
        PlayerPrefs.Save();
    }

    // ---------- 셈만 보는 시험 ----------

    [Test]
    public void SaveOverwritesEvenWhenNearer()
    {
        Keep();
        try
        {
            VnContinue.Clear();
            VnContinue.Save(VnContinue.MinigameCleared);
            VnContinue.Save(VnContinue.MinigameReached);
            Assert.AreEqual(VnContinue.MinigameReached, VnContinue.Load(), "앞 판이 더 멀리 갔어도 이번 판의 진행값이 남아야 한다");
            Assert.AreEqual(VnContinue.BeforeMinigameNode, VnContinue.NodeFor(VnContinue.Load()));
        }
        finally { Restore(); }
    }

    [Test]
    public void SaveDropsOlderChoiceAndSpot()
    {
        Keep();
        try
        {
            WriteOldRun();
            VnContinue.Save(VnContinue.MinigameReached);
            Assert.IsFalse(VnChoiceSave.HasSave, "진행값이 적히면 그 앞의 선택지 저장점은 지워진다");
            Assert.IsNull(VnContinue.LoadSpot(), "진행값이 적히면 그 앞의 그 자리는 지워진다");

            WriteOldRun();
            VnChoiceSave.Save(new VnChoicePoint { node = "Start" });
            Assert.IsNull(VnContinue.LoadSpot(), "선택지 저장점이 적히면 그 앞의 그 자리는 지워진다");
        }
        finally { Restore(); }
    }

    [Test]
    public void ClearEmptiesEveryRunKeyAndKeepsSettings()
    {
        Keep();
        try
        {
            WriteOldRun();
            PlayerPrefs.SetInt(GameSettings.MasterKey, 137);
            PlayerPrefs.SetInt(GameSettings.BgmKey, 61);
            PlayerPrefs.SetInt(GameSettings.SfxKey, 182);
            foreach (string k in VnSaveKeys.Run) Assert.IsTrue(PlayerPrefs.HasKey(k), k + " 를 채우지 못했다");
            VnContinue.Clear();
            foreach (string k in VnSaveKeys.Run) Assert.IsFalse(PlayerPrefs.HasKey(k), k + " 가 남았다");
            Assert.AreEqual(137, PlayerPrefs.GetInt(GameSettings.MasterKey, -1));
            Assert.AreEqual(61, PlayerPrefs.GetInt(GameSettings.BgmKey, -1));
            Assert.AreEqual(182, PlayerPrefs.GetInt(GameSettings.SfxKey, -1));
        }
        finally { Restore(); }
    }

    // ---------- 실제 단추로 걷는 시험 ----------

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

    static int OptionCount()
    {
        int n = 0;
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (m != null && m.GetType().Name == "OptionItem" && m.gameObject.activeInHierarchy) n++;
        return n;
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception e) { Append("RequestNextLine 예외: " + e.Message); } }
    }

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

    static IEnumerator StartNewGame(string name)
    {
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        if (menu == null) { failures.Add(name + ": 메인화면이 없다"); yield break; }
        menu.StartNew();
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Wait(1.5);
    }

    // 털 빗기(미니게임) 전, 선택지가 없는 대사 줄에 닿을 때까지 몇 줄 넘긴다.
    static IEnumerator WalkFewLines()
    {
        int lines = 0;
        for (int step = 0; step < 40; step++)
        {
            if (++lines > 4 && Line() != null && Line().text.Length > 0 && OptionCount() == 0 && !PuzzleFlow.IsRunning) yield break;
            Next();
            yield return Wait(0.5);
        }
    }

    // 일시정지 -> '메인화면' -> 메인화면 -> '이어하기'. 돌아온 노드를 돌려준다(못 오면 null).
    static IEnumerator PauseMenuContinue(string name, string[] node)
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
        Append("   적힌 자리: " + PlayerPrefs.GetString(VnContinue.SpotKey, "(없음)"));
        Button cont = FindButton("이어하기");
        if (cont == null || !cont.interactable) { failures.Add(name + ": '이어하기' 단추가 없거나 꺼져 있다"); yield break; }
        cont.onClick.Invoke();
        yield return WaitFor(() => ShownMenu() == null, 5);
        if (ShownMenu() != null) { failures.Add(name + ": '이어하기'를 눌러도 메인화면이 그대로다"); yield break; }
        yield return Wait(1.5);
        node[0] = NodeName();
    }

    static IEnumerator NewRunThenContinue(string name, bool oldValuesAfterStart)
    {
        Append("=== " + name);
        // 깬 판의 저장이 남아 있다.
        WriteOldRun();
        yield return StartNewGame(name);
        if (!oldValuesAfterStart && PlayerPrefs.HasKey(VnContinue.Key)) failures.Add(name + ": 처음부터 뒤에도 진행값이 남았다");
        // (나) 처음부터를 거치지 않은 판처럼, 예전 판 값이 남은 채로 이번 판을 걷는다.
        if (oldValuesAfterStart) WriteOldRun();
        yield return WalkFewLines();
        string before = NodeName();
        Append("   나가기 전: 노드=" + before + " 줄=" + (Line() == null ? "" : Line().text.Replace("\n", "\\n")));
        var node = new string[1];
        yield return PauseMenuContinue(name, node);
        Append("   돌아온 뒤: 노드=" + node[0]);
        if (node[0] == null) yield break;
        if (node[0] == VnContinue.BeforeBranchNode || node[0] == OldChoiceNode) failures.Add(name + ": 앞 판의 갈래 직전(" + node[0] + ")으로 갔다");
        else if (node[0] != before) failures.Add(name + ": " + before + "에서 나갔는데 " + node[0] + "로 돌아왔다");
    }

    [UnityTest]
    [Timeout(1200000)]
    public IEnumerator SaveLatestOnlyWalk()
    {
        failures.Clear();
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " SaveLatestOnly");
        Keep();

        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();

        yield return NewRunThenContinue("(가) 깬 판 뒤 처음부터", false);
        yield return NewRunThenContinue("(나) 예전 판 값이 남은 채", true);

        // (다) 판 저장 키를 모두 채우고 설정 값을 적은 뒤 처음부터를 누른다.
        Append("=== (다) 처음부터는 판 저장을 모두 지운다");
        WriteOldRun();
        PlayerPrefs.SetInt(GameSettings.MasterKey, 137);
        PlayerPrefs.SetInt(GameSettings.BgmKey, 61);
        PlayerPrefs.SetInt(GameSettings.SfxKey, 182);
        PlayerPrefs.Save();
        foreach (string k in VnSaveKeys.Run) if (!PlayerPrefs.HasKey(k)) failures.Add("(다): " + k + " 를 채우지 못했다");
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        if (menu == null) failures.Add("(다): 메인화면이 없다");
        else menu.StartNew();
        foreach (string k in VnSaveKeys.Run)
        {
            bool left = PlayerPrefs.HasKey(k);
            Append("   " + k + " 남음=" + left);
            if (left) failures.Add("(다): 처음부터 뒤에 " + k + " 가 남았다");
        }
        int master = PlayerPrefs.GetInt(GameSettings.MasterKey, -1), bgm = PlayerPrefs.GetInt(GameSettings.BgmKey, -1), sfx = PlayerPrefs.GetInt(GameSettings.SfxKey, -1);
        Append("   설정 값: " + master + " " + bgm + " " + sfx);
        if (master != 137 || bgm != 61 || sfx != 182) failures.Add("(다): 설정 값이 바뀌었다: " + master + " " + bgm + " " + sfx);
        yield return Wait(1);

        yield return new ExitPlayMode();
        Restore();
        foreach (string f in failures) Append("실패: " + f);
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }
}
