// 장면 그림 아홉 곳을 찍는다(1040 생산 쪽지). 판정은 하지 않고 그림과 기록만 남긴다. 장면마다 시험 하나라 하나가 실패해도 나머지는 찍힌다.
// 흐름은 MinigameHelpShot, ContinueFromMenu, NewGameConfirm, NoUntieRealPlay 를 따른다: VNMain.unity 를 열고 플레이 모드에 들어가 장면을 새로 불러 메인화면을 띄우고,
// 대본 노드로 건너뛸 때는 메인화면의 Begin(노드)을 부르고(없으면 DialogueRunner.StartDialogue), 대사는 DialogueRunner.RequestNextLine 으로 넘긴다.
// 화면 크기는 플레이 창의 렌더 해상도를 1920x1080 으로 걸어 본다(PlayModeWindow 가 없으면 건너뛰고 기록에 실제 크기를 적는다).
// 시험이 쓰는 PlayerPrefs(vn.progress, vn.spot)는 시작 때 적어 두고 끝에 되돌린다.
// call: unity-test <worktree> EditMode SceneShots1040 TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.Core;
using BeforeJam.Flow;
using BeforeJam.HairyBall;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class SceneShots1040
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\shots_1040\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "장면그림_1040_기록.txt";
    static string ShotPath(string name) => Folder + name + ".png";

    static readonly List<string> failures = new List<string>();
    static int keptProgress;
    static string keptSpot;
    static InputSettings savedSettings;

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

    static void Choose(MonoBehaviour option)
    {
        MethodInfo choose = option.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
        if (choose != null) { try { choose.Invoke(option, null); } catch (Exception e) { Append("   선택 예외: " + e.Message); } }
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
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            TMP_Text text = b.GetComponentInChildren<TMP_Text>(true);
            if (text != null && text.text.Trim() == label) return b;
        }
        return null;
    }

    static bool EndScreen()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        FieldInfo f = stage == null ? null : stage.GetType().GetField("endScreen", Any);
        return f != null && f.GetValue(stage) is GameObject end && end != null && end.activeInHierarchy;
    }

    static string Where()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        return "노드=" + (stage == null ? "(무대 없음)" : stage.CurrentNode) + " 배경=" + (stage == null ? "" : stage.CurrentBackground)
            + " 초상=" + (stage == null ? "" : stage.CurrentPortrait) + " 줄=" + LineText().Replace("\n", "\\n");
    }

    // 플레이 창의 렌더 해상도를 1920x1080 으로 건다. 없는 판이면 건너뛴다.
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
            set.Invoke(null, new object[] { 1920u, 1080u, "SceneShots1040" });
        }
        catch (Exception e) { Append("   해상도 걸기 예외: " + e.GetType().Name + " " + e.Message); }
    }

    static IEnumerator Enter(string title)
    {
        failures.Clear();
        Append("");
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " SceneShots1040 " + title);
        keptProgress = PlayerPrefs.GetInt(VnContinue.Key, VnContinue.None);
        keptSpot = PlayerPrefs.GetString(VnChoiceSave.Key, "");
        SetResolution();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        savedSettings = InputSystem.settings;
        if (savedSettings != null)
        {
            InputSettings settings = ScriptableObject.Instantiate(savedSettings);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
        }
        Append("   화면 " + Screen.width + "x" + Screen.height);
    }

    static IEnumerator Leave()
    {
        try { if (savedSettings != null) InputSystem.settings = savedSettings; } catch (Exception) { }
        savedSettings = null;
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        PlayerPrefs.SetInt(VnContinue.Key, keptProgress);
        if (string.IsNullOrEmpty(keptSpot)) PlayerPrefs.DeleteKey(VnChoiceSave.Key); else PlayerPrefs.SetString(VnChoiceSave.Key, keptSpot);
        PlayerPrefs.Save();
        foreach (string f in failures) Append("   FAIL " + f);
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    static IEnumerator Take(string name)
    {
        string path = ShotPath(name);
        try { Directory.CreateDirectory(Folder); if (File.Exists(path)) File.Delete(path); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(path);
        for (int w = 0; w < 300 && !File.Exists(path); w++) yield return null;
        Append("   그림 " + name + ".png 있음=" + File.Exists(path) + " 화면 " + Screen.width + "x" + Screen.height + " | " + Where());
        if (!File.Exists(path)) failures.Add(name + ": 그림 파일이 생기지 않았다");
    }

    static IEnumerator FreshScene()
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
    }

    // 메인화면에서 대본 노드로 곧바로 들어간다. 메인화면의 Begin(노드)을 쓰고, 없으면 DialogueRunner.StartDialogue 를 부른다.
    static IEnumerator BeginAt(string node)
    {
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        MethodInfo begin = menu == null ? null : menu.GetType().GetMethod("Begin", Any, null, new[] { typeof(string) }, null);
        if (begin != null)
        {
            try { begin.Invoke(menu, new object[] { node }); } catch (Exception e) { Append("   Begin 예외: " + e.GetType().Name + " " + (e.InnerException ?? e).Message); }
        }
        else
        {
            Append("   메인화면 Begin 없음, StartDialogue 로 들어감");
            DialogueRunner runner = Runner();
            MethodInfo start = runner == null ? null : runner.GetType().GetMethod("StartDialogue", new[] { typeof(string) });
            if (start != null) { try { start.Invoke(runner, new object[] { node }); } catch (Exception e) { Append("   StartDialogue 예외: " + (e.InnerException ?? e).Message); } }
        }
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Wait(1.0);
        Append("   " + node + " 로 들어감: " + Where());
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

    // 대사를 넘기며 stop 이 참이 될 때까지 걷는다. 미니게임은 성공으로 건너뛰고, 선택지는 첫 것을 고른다(stop 이 먼저 본다).
    static IEnumerator WalkUntil(Func<bool> stop, int maxSteps, bool[] reached)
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
                Choose(options[0]);
                yield return Wait(0.8);
                continue;
            }
            Next();
            yield return Wait(0.5);
        }
        reached[0] = stop();
    }

    static Func<bool> LineHas(string part) { return () => LineText().Contains(part); }

    // 1. 고모부가 말하는 첫 줄. 이름표가 고모부로 뜬다.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1040_1_UncleNameTag()
    {
        yield return Enter("1 고모부 이름표");
        yield return StartNewGame();
        var reached = new bool[1];
        yield return WalkUntil(LineHas("마침 잘 왔다"), 60, reached);
        if (!reached[0]) failures.Add("고모부 첫 줄에 닿지 못했다(" + Where() + ")");
        yield return Wait(2.5);
        yield return Take("고모부이름표");
        yield return Leave();
    }

    // 2. 메인화면에서 저장이 있을 때 '처음부터'를 눌러 확인창이 뜬 때.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1040_2_ConfirmDim()
    {
        yield return Enter("2 확인창 어둡게");
        VnContinue.Save(VnContinue.MinigameCleared);
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        Button fresh = FindButton("처음부터");
        if (menu == null || fresh == null) failures.Add("메인화면이나 '처음부터' 단추가 없다");
        else
        {
            fresh.onClick.Invoke();
            yield return Wait(1.0);
            Append("   확인창 떠 있음=" + menu.IsConfirmShown);
            if (!menu.IsConfirmShown) failures.Add("확인창이 뜨지 않았다");
        }
        yield return Take("확인창_어둡게");
        if (menu != null && menu.IsConfirmShown) menu.ConfirmNo();
        yield return Leave();
    }

    // 3. 이정 독백 '털이 엉킬수록 성질이 사나워지고, ...' 줄이 다 나온 때.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1040_3_CommaLine()
    {
        yield return Enter("3 쉼표 줄");
        yield return StartNewGame();
        var reached = new bool[1];
        yield return WalkUntil(LineHas("털이 엉킬수록"), 60, reached);
        if (!reached[0]) failures.Add("쉼표 줄에 닿지 못했다(" + Where() + ")");
        yield return Wait(4.0);
        TMP_Text t = Line();
        if (t != null) { t.ForceMeshUpdate(); Append("   줄 수 " + t.textInfo.lineCount + " 보이는 글자 " + t.maxVisibleCharacters + "/" + t.textInfo.characterCount); }
        yield return Take("쉼표줄");
        yield return Leave();
    }

    // 4. 1층 가게 배경(floor1), 이정 줄 '그러니까 네 털을 풀어 줘야 ...' 근처.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1040_4_StoreWarp()
    {
        yield return Enter("4 가게 일렁임");
        yield return BeginAt("Floor1");
        var reached = new bool[1];
        yield return WalkUntil(LineHas("그러니까 네 털을"), 40, reached);
        if (!reached[0]) failures.Add("가게 줄에 닿지 못했다(" + Where() + ")");
        yield return Wait(3.0);
        yield return Take("가게일렁임");
        yield return Leave();
    }

    // 안내창 글의 첫 줄 가운데 화면 자리. 못 찾으면 null.
    static Vector2? HelpFirstLine(MinigameHelp help)
    {
        string shown = help.ShownText ?? "";
        string first = shown.Split('\n')[0].Trim();
        TMP_Text found = null;
        foreach (TMP_Text t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            if (t == null || !t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.text)) continue;
            if (t.text == shown || (first.Length > 0 && t.text.Contains(first))) { found = t; break; }
        }
        if (found == null) return null;
        found.ForceMeshUpdate();
        TMP_TextInfo info = found.textInfo;
        if (info.lineCount == 0) return null;
        TMP_LineInfo line = info.lineInfo[0];
        Vector3 a = info.characterInfo[line.firstCharacterIndex].bottomLeft;
        Vector3 b = info.characterInfo[line.lastCharacterIndex].topRight;
        Vector3 world = found.transform.TransformPoint((a + b) * 0.5f);
        Canvas c = found.canvas != null ? found.canvas.rootCanvas : null;
        Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
        return RectTransformUtility.WorldToScreenPoint(cam, world);
    }

    static IEnumerator PutMouse(Mouse mouse, Vector2 at)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
        yield return null;
        yield return null;
    }

    // 5. 털 빗기 미니게임 안내창 세 장. 빗 커서를 안내창 첫 줄 위에 두고 찍는다.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1040_5_HelpPages()
    {
        yield return Enter("5 안내창 세 장");
        yield return BeginAt("Floor1_Battle");
        MinigameHelp help = null;
        yield return WaitFor(() => { help = UnityEngine.Object.FindAnyObjectByType<MinigameHelp>(); return help != null && help.IsShowing; }, 15);
        if (help == null || !help.IsShowing) failures.Add("미니게임 안내창이 뜨지 않았다");
        else
        {
            yield return Wait(1.5);
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            for (int page = 1; page <= 3; page++)
            {
                if (!help.IsShowing) { failures.Add("안내창이 " + (page - 1) + "장에서 닫혔다"); break; }
                Vector2? spot = HelpFirstLine(help);
                Vector2 at = spot ?? new Vector2(Screen.width * 0.5f, Screen.height * 0.25f);
                Append("   " + page + "장 쪽 " + help.Page + " 글: " + (help.ShownText ?? "").Replace("\n", " / ") + " | 마우스 " + at + (spot == null ? " (첫 줄을 못 찾아 아래 가운데)" : ""));
                yield return PutMouse(mouse, at);
                yield return Wait(0.5);
                yield return PutMouse(mouse, at);
                yield return Take("안내창_" + page + "장");
                if (page < 3) { help.Advance(); yield return Wait(0.6); }
            }
        }
        yield return Leave();
    }

    // 6. 선택지 앞에서 메인화면으로 나가 이어하기로 들어온 직후와 0.3초 뒤.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1040_6_ContinueBackground()
    {
        yield return Enter("6 이어하기 배경");
        VnContinue.Clear();
        yield return StartNewGame();
        var reached = new bool[1];
        yield return WalkUntil(() => Options().Count > 0, 120, reached);
        if (!reached[0]) { failures.Add("선택지에 닿지 못했다(" + Where() + ")"); yield return Leave(); yield break; }
        Append("   나가기 전: " + Where());
        PauseMenu.SetPaused(true);
        yield return Wait(0.5);
        Button toMenu = FindButton("메인화면");
        if (toMenu == null) { failures.Add("일시정지에 '메인화면' 단추가 없다"); yield return Leave(); yield break; }
        toMenu.onClick.Invoke();
        yield return WaitFor(() => ShownMenu() != null && Runner() != null, 20);
        yield return Wait(1);
        Button cont = FindButton("이어하기");
        if (cont == null || !cont.interactable) { failures.Add("메인화면의 '이어하기'가 없거나 꺼져 있다"); yield return Leave(); yield break; }
        cont.onClick.Invoke();
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Take("이어하기_배경");
        yield return Wait(0.3);
        yield return Take("이어하기_배경_0.3초");
        yield return Leave();
    }

    // 7. 리본 물음에서 '풀어 준다'를 고른 뒤 차원문 장면.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1040_7_Portal()
    {
        yield return Enter("7 차원문");
        yield return BeginAt("ContinueBeforeBranch");
        var reached = new bool[1];
        yield return WalkUntil(() => Options().Count > 0, 30, reached);
        if (!reached[0]) { failures.Add("리본 물음에 닿지 못했다(" + Where() + ")"); yield return Leave(); yield break; }
        yield return Wait(1.0);
        MonoBehaviour untie = null;
        foreach (MonoBehaviour o in Options())
        {
            string text = OptionText(o);
            if (text.Contains("풀어 준다") && !text.Contains("않")) untie = o;
        }
        if (untie == null) { failures.Add("'풀어 준다' 선택지가 없다"); yield return Leave(); yield break; }
        Choose(untie);
        yield return WaitFor(LineHas("뾰로로"), 8);
        yield return Wait(2.0);
        yield return Take("차원문");
        yield return Leave();
    }

    // 8. 엔딩 끝 자막: 올라오는 도중(5초)과 다 멈춘 뒤(12초).
    [UnityTest]
    [Timeout(900000)]
    public IEnumerator SceneShots1040_8_EndingCredits()
    {
        yield return Enter("8 엔딩 자막");
        yield return BeginAt("Ending");
        var reached = new bool[1];
        yield return WalkUntil(EndScreen, 200, reached);
        if (!reached[0]) { failures.Add("엔딩 끝 화면에 닿지 못했다(" + Where() + ")"); yield return Leave(); yield break; }
        double shown = Now;
        Append("   끝 화면 뜸");
        while (Now - shown < 5.0) yield return null;
        yield return Take("엔딩자막_5초");
        while (Now - shown < 12.0) yield return null;
        yield return Take("엔딩자막_멈춤");
        yield return Leave();
    }
}
