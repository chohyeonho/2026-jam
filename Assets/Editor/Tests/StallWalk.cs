// 처음부터 대사를 넘기며 모든 길을 끝(엔딩 화면, 게임 오버 화면)까지 걷고, 넘긴 뒤 멈추는 곳을 찾는다.
// 줄마다 노드, 줄, 배경 이름, 대사 창이 보이는지를 기록에 적는다. 넘김을 보낸 뒤 3초 안에 다음 줄도 선택지도 엔딩도
// 오지 않고 대사 창이 숨은 채면 '멈춤'으로 적고 실패시킨다. 콘솔 오류와 경고는 그대로 모은다.
// 흐름은 찍는 시험(WrapShots)을 따른다: VNMain.unity 를 열고 플레이 모드에 들어가 메인 메뉴를 StartNew 로 넘긴다.
// 미니게임은 PuzzleFlow.Finish 로 건너뛴다(성공 길과 실패 길).
// call: unity-test <worktree> EditMode StallWalk TestName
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

public class StallWalk
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const double StallSeconds = 3;
    const double GiveUpSeconds = 15;
    static string Report => Folder + "멈춤걷기_옛판_기록.txt";
    static string ShotPath => Folder + "멈춤_지나감.png";
    // 이 줄이 보이면 장난감 가게(floor1) 장면을 지나 다음 장면에 온 것이다. 그때 한 장 찍는다.
    const string ShotLine = "가기 전에 하나만";

    static readonly List<string> stalls = new List<string>();
    static readonly List<string> unfinished = new List<string>();
    static bool shotTaken;

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Log) return;
        string first = string.IsNullOrEmpty(stack) ? "" : stack.Split('\n')[0];
        Append("CONSOLE " + type + ": " + condition + (type == LogType.Warning || first == "" ? "" : " @ " + first));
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

    static object Get(object o, string name)
    {
        if (o == null) return null;
        Type t = o.GetType();
        while (t != null)
        {
            FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
            if (f != null) return f.GetValue(o);
            PropertyInfo p = t.GetProperty(name, Any | BindingFlags.DeclaredOnly);
            if (p != null && p.GetIndexParameters().Length == 0) { try { return p.GetValue(o); } catch (Exception) { return null; } }
            t = t.BaseType;
        }
        return null;
    }

    static DialogueRunner Runner() { return UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); }

    static global::BeforeJam.VN.VisualNovelStage Stage() { return UnityEngine.Object.FindFirstObjectByType<global::BeforeJam.VN.VisualNovelStage>(); }

    static string NodeName()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return "(runner 없음)";
        object name = Get(runner, "CurrentNodeName");
        if (name == null) name = Get(Get(runner, "Dialogue"), "CurrentNode");
        return name == null ? "(노드 없음)" : name.ToString();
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
        TMP_Text text = option.GetComponentInChildren<TMP_Text>(true);
        return text == null ? "(글 없음)" : text.text;
    }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
        {
            if (m != null && m.IsShown) return m;
        }
        return null;
    }

    // 엔딩 화면이면 "엔딩", 게임 오버 화면('메인화면으로' 단추)이면 "게임오버", 아니면 null.
    static string Ended()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        if (stage != null && Get(stage, "endScreen") is GameObject end && end != null && end.activeInHierarchy) return "엔딩";
        if (ShownMenu() != null) return null;
        foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            TMP_Text label = b.GetComponentInChildren<TMP_Text>();
            if (label != null && label.text.Contains("메인화면으로")) return "게임오버";
        }
        return null;
    }

    static string Where(TMP_Text text)
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        return "노드=" + NodeName()
            + " 배경=" + (stage == null ? "(무대 없음)" : stage.CurrentBackground)
            + " 초상=" + (stage == null ? "" : stage.CurrentPortrait)
            + " 창보임=" + WindowVisible(text);
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception e) { Append("RequestNextLine 예외: " + e.Message); } }
    }

    static IEnumerator Shot()
    {
        yield return Wait(0.6);
        try { if (File.Exists(ShotPath)) File.Delete(ShotPath); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(ShotPath);
        for (int w = 0; w < 300 && !File.Exists(ShotPath); w++) yield return null;
        Append("   그림 " + ShotPath + " 있음=" + File.Exists(ShotPath));
    }

    static IEnumerator FreshScene()
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
    }

    static bool Continue(VnMainMenu menu)
    {
        foreach (MethodInfo m in typeof(VnMainMenu).GetMethods(Any))
        {
            if (m.GetParameters().Length != 0 || !m.Name.Contains("Continue") || m.ReturnType != typeof(void)) continue;
            Append("   이어하기: " + m.Name);
            try { m.Invoke(menu, null); return true; } catch (Exception e) { Append("   이어하기 예외: " + e.Message); }
        }
        return false;
    }

    // 한 길을 끝까지 걷는다. picks 는 선택지마다 고를 차례(0부터), clear 는 미니게임 성공 여부.
    static IEnumerator Walk(string name, int[] picks, bool clear, bool fromContinue)
    {
        Append("");
        Append("=== 길 " + name + " (선택 " + string.Join(",", picks) + ", 미니게임 " + (clear ? "성공" : "실패") + (fromContinue ? ", 이어하기로 시작" : ", 처음부터") + ")");
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        if (Runner() == null || menu == null)
        {
            unfinished.Add(name + ": 러너나 메인 메뉴가 없다");
            Append("STOP: 러너나 메인 메뉴가 없다");
            yield break;
        }
        if (fromContinue)
        {
            if (!Continue(menu)) { unfinished.Add(name + ": 이어하기 메서드가 없다"); yield break; }
        }
        else menu.StartNew();
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Wait(1.5);

        string last = null;
        int pickAt = 0;
        for (int step = 0; step < 400; step++)
        {
            if (PuzzleFlow.IsRunning)
            {
                Append("   미니게임 " + PuzzleFlow.Number + " 열림 -> Finish(" + clear + ")");
                yield return Wait(1.5);
                PuzzleFlow.Finish(clear);
                yield return Wait(1);
                last = null;
                continue;
            }
            string end = Ended();
            if (end != null)
            {
                Append("   끝: " + end + " (" + Where(Line()) + ")");
                Append("=== 길 " + name + " 끝까지 감: " + end);
                yield break;
            }
            TMP_Text text = Line();
            string shown = text == null ? "" : text.text;
            List<MonoBehaviour> options = Options();
            if (options.Count > 0)
            {
                int pick = pickAt < picks.Length ? picks[pickAt] : 0;
                pickAt++;
                pick = Mathf.Clamp(pick, 0, options.Count - 1);
                var texts = new List<string>();
                foreach (MonoBehaviour o in options) texts.Add(OptionText(o));
                Append("   선택지 [" + string.Join(" | ", texts) + "] -> " + texts[pick] + " (" + Where(text) + ")");
                // 선택지 창이 떠오르는 동안에는 고름을 받지 않을 수 있어 1초 기다린 뒤 고르고, 남아 있으면 다시 고른다(사람이 다시 누르듯).
                yield return Wait(1.0);
                for (int tryPick = 0; tryPick < 8; tryPick++)
                {
                    List<MonoBehaviour> now = Options();
                    if (now.Count == 0) break;
                    MonoBehaviour item = now[Mathf.Clamp(pick, 0, now.Count - 1)];
                    if (tryPick % 2 == 0)
                    {
                        MethodInfo choose = item.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
                        if (choose != null) { try { choose.Invoke(item, null); } catch (Exception e) { Append("   선택 예외: " + e.Message); } }
                        else Append("   선택 메서드 없음");
                    }
                    else
                    {
                        var events = UnityEngine.EventSystems.EventSystem.current;
                        UnityEngine.EventSystems.ExecuteEvents.Execute(item.gameObject, new UnityEngine.EventSystems.PointerEventData(events), UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                        UnityEngine.EventSystems.ExecuteEvents.Execute(item.gameObject, new UnityEngine.EventSystems.BaseEventData(events), UnityEngine.EventSystems.ExecuteEvents.submitHandler);
                    }
                    yield return Wait(0.6);
                    if (tryPick > 0) Append("   다시 고름 " + tryPick);
                }
            }
            else
            {
                if (shown != last)
                {
                    Append("   줄: " + shown.Replace("\n", "\\n") + " (" + Where(text) + ")");
                    last = shown;
                    if (!shotTaken && shown.Contains(ShotLine) && WindowVisible(text))
                    {
                        shotTaken = true;
                        yield return Shot();
                    }
                }
                Next();
            }

            // 넘김(또는 고름)을 보낸 뒤: 다음 줄, 선택지, 엔딩, 미니게임 가운데 하나가 오기를 기다린다.
            // 같은 줄이 보이는 채면 타자 효과를 마치는 넘김일 수 있어 0.5초마다 다시 넘긴다(사람이 누르듯).
            double sent = Now;
            double lastPress = Now;
            bool came = false;
            bool flagged = false;
            string why = "";
            while (Now - sent < GiveUpSeconds)
            {
                yield return null;
                TMP_Text t = Line();
                string now = t == null ? "" : t.text;
                if (PuzzleFlow.IsRunning) { came = true; why = "미니게임"; }
                else if (Ended() != null) { came = true; why = "끝 화면"; }
                else if (Options().Count > 0 && options.Count == 0) { came = true; why = "선택지"; }
                else if (now != shown && now.Length > 0 && WindowVisible(t)) { came = true; why = "다음 줄"; }
                if (came) break;
                if (!flagged && Now - sent >= StallSeconds && !WindowVisible(t))
                {
                    flagged = true;
                    string at = "멈춤: 길 " + name + ", 넘긴 줄 '" + shown.Replace("\n", "\\n") + "' 뒤 " + StallSeconds + "초 동안 아무것도 오지 않고 창이 숨음 (" + Where(t) + ", 지금 글 '" + now.Replace("\n", "\\n") + "')";
                    stalls.Add(at);
                    Append("   " + at);
                }
                if (Now - lastPress >= 0.5)
                {
                    lastPress = Now;
                    if (Options().Count == 0) Next();
                }
            }
            if (flagged) Append("   " + (came ? "멈춤 뒤 " + (Now - sent).ToString("0.0") + "초 만에 " + why + " 옴" : GiveUpSeconds + "초가 지나도 안 옴"));
            if (!came)
            {
                if (!flagged)
                {
                    string at = "멈춤: 길 " + name + ", 넘긴 줄 '" + shown.Replace("\n", "\\n") + "' 뒤 " + GiveUpSeconds + "초 동안 넘어가지 않음 (" + Where(Line()) + ")";
                    stalls.Add(at);
                    Append("   " + at);
                }
                unfinished.Add(name + ": 멈춤으로 끝까지 못 감");
                Append("=== 길 " + name + " 끝까지 못 감");
                yield break;
            }
        }
        unfinished.Add(name + ": 400 걸음 안에 끝나지 않음");
        Append("=== 길 " + name + " 400 걸음 안에 끝나지 않음");
    }

    [UnityTest]
    [Timeout(1500000)]
    public IEnumerator StallWalkAllPaths()
    {
        stalls.Clear();
        unfinished.Clear();
        shotTaken = false;
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " StallWalk");
        // 옛 판(c585cc8) 대본에는 '뚜르르' 줄이 없다. 있으면 확인 묶음이 develop 에 합친 판이라 옛 판이 아니므로 실패시켜 홀로 다시 돌게 한다.
        if (File.ReadAllText("Assets/Dialogue/VNMain.yarn").Contains("뚜르르"))
        {
            Append("옛 판 아님: 대본에 '뚜르르' 줄이 있다 (develop 에 합친 판)");
            Assert.Fail("옛 판 아님: develop 에 합친 판이다");
        }
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;

        yield return Walk("1 바로 갈게요, 리본 풀어 줌", new[] { 0, 0 }, true, false);
        yield return Walk("2 바로 갈게요, 리본 안 풀어 줌", new[] { 0, 1 }, true, false);
        yield return Walk("3 시급 올려 주면, 리본 풀어 줌", new[] { 1, 0 }, true, false);
        yield return Walk("4 시급 올려 주면, 리본 안 풀어 줌", new[] { 1, 1 }, true, false);
        yield return Walk("5 엔딩 뒤 이어하기, 리본 풀어 줌", new[] { 0 }, true, true);
        yield return Walk("6 엔딩 뒤 이어하기, 리본 안 풀어 줌", new[] { 1 }, true, true);
        yield return Walk("7 미니게임 실패", new[] { 0 }, false, false);
        yield return Walk("8 게임 오버 뒤 이어하기, 리본 안 풀어 줌", new[] { 1 }, true, true);

        Append("");
        Append("멈춤 " + stalls.Count + "곳, 끝까지 못 간 길 " + unfinished.Count + "개");
        foreach (string s in stalls) Append("  " + s);
        foreach (string u in unfinished) Append("  " + u);
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Assert.IsEmpty(stalls, string.Join("\n", stalls));
        Assert.IsEmpty(unfinished, string.Join("\n", unfinished));
    }
}
