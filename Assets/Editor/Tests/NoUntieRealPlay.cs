// 리본 물음의 '풀어 주지 않는다' 길과 '풀어 준다' 길을 실제 플레이와 같은 입력으로 엔딩 화면까지 걷는다.
// StallWalk 와 다른 점: 넘김은 DialogueRunner.RequestNextLine 이 아니라 Input System 에 실제 마우스 누름(왼쪽 단추)을 넣어 보내고,
// 선택지도 메서드를 부르지 않고 아래 화살표와 Enter 를 실제 키보드로 넣어 고른다(선택지는 키보드로만 고른다). 시간을 당기지 않고(실제 시간), 전환을 건너뛰지 않는다.
// 사람처럼 줄마다 한 번 누르고, 아무것도 오지 않으면 0.5초마다 다시 누른다(차원문 전환 중의 누름도 그대로 간다).
// 대사 줄 넘김은 Space 키다. 대사는 키보드로만 넘기므로 NoUntieAndUntieWithMouse 도 이제 Space 로 넘긴다(이름은 예전 그대로).
// 못 넘기면 다른 입력으로 바꾸지 않고 기록한다. NoUntieWithSwapException 은 차원문 전환이 배경을 바꾼 바로 뒤 예외를 한 번 일부러 내고 엔딩까지 가는지 본다.
// 미니게임은 손으로 풀 수 없어 StallWalk 처럼 PuzzleFlow.Finish(true) 로 넘긴다.
// 넘긴 뒤 3초 넘게 아무것도 오지 않고 대사 창이 숨어 있으면 실패로 하고, 그때의 상태(돌고 있는 명령, 배경 이름, 전환 상태, 콘솔 예외)를 기록 파일에 적는다.
// '풀어 주지 않는다' 길의 엔딩 화면은 안풀어줌_엔딩.png 로 찍는다.
// 시험 동안만 Input System 설정의 사본을 걸어 게임 화면에 초점이 없어도 넣은 입력이 게임에 가게 하고, 끝나면 원래 설정으로 돌린다(설정 파일은 바꾸지 않는다).
// call: unity-test <worktree> EditMode NoUntieRealPlay TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BeforeJam.Flow;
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
using Yarn.Unity;

public class NoUntieRealPlay
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const double StallSeconds = 3;
    const double GiveUpSeconds = 15;
    const double PressEvery = 0.5;
    static string Report => Folder + "안풀어줌_멈춤_기록.txt";
    static string ShotPath => Folder + "안풀어줌_엔딩.png";

    static readonly List<string> stalls = new List<string>();
    static readonly List<string> unfinished = new List<string>();
    static readonly List<string> exceptions = new List<string>();
    static Mouse mouse;
    static Keyboard keyboard;
    static bool useSpace;
    static InputSettings savedSettings;

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Log || type == LogType.Warning) return;
        string[] lines = string.IsNullOrEmpty(stack) ? new string[0] : stack.Split('\n');
        string where = lines.Length == 0 ? "" : " @ " + lines[0] + (lines.Length > 1 ? " / " + lines[1] : "");
        string text = type + ": " + condition + where;
        exceptions.Add(text);
        Append("CONSOLE " + text);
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
        for (Type t = o.GetType(); t != null; t = t.BaseType)
        {
            FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
            if (f != null) return f.GetValue(o);
            PropertyInfo p = t.GetProperty(name, Any | BindingFlags.DeclaredOnly);
            if (p != null && p.GetIndexParameters().Length == 0) { try { return p.GetValue(o); } catch (Exception) { return null; } }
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
            if (m != null && m.IsShown) return m;
        return null;
    }

    static string Ended()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        if (stage != null && Get(stage, "endScreen") is GameObject end && end != null && end.activeInHierarchy) return "엔딩";
        if (ShownMenu() != null) return null;
        foreach (UnityEngine.UI.Button b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            TMP_Text label = b.GetComponentInChildren<TMP_Text>();
            if (label != null && label.text.Contains("메인화면으로")) return "게임오버";
        }
        return null;
    }

    // 멈췄을 때 적는 상태: 노드, 배경, 초상, 대사 창, 차원문 전환, 시간 배율, 자동 넘김, 대사 창마다의 투명도, 돌고 있는 명령.
    static string State()
    {
        var sb = new StringBuilder();
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        TMP_Text t = Line();
        sb.Append("노드=").Append(NodeName());
        if (stage != null) sb.Append(" 배경=").Append(stage.CurrentBackground).Append(" 초상=").Append(stage.CurrentPortrait);
        sb.Append(" 창보임=").Append(WindowVisible(t)).Append(" 창글='").Append(t == null ? "" : t.text.Replace("\n", "\\n")).Append("'");
        VnPortalWarp warp = stage == null ? null : stage.PortalWarpEffect;
        sb.Append(" 차원문전환=").Append(warp == null ? "(아직 없음)" : "Running=" + warp.Running + " Strength=" + warp.Strength.ToString("0.00") + " Swapped=" + warp.Swapped + " LastSeconds=" + warp.LastSeconds.ToString("0.00") + " enabled=" + warp.isActiveAndEnabled);
        sb.Append(" 전환겹있음=").Append(GameObject.Find("Portal Warp") != null);
        sb.Append(" timeScale=").Append(Time.timeScale);
        sb.Append(" 자동넘김=").Append(Get(stage, "autoAdvanceArmed"));
        sb.Append(" move차례=").Append(Get(stage, "moveRun")).Append("/").Append(Get(stage, "moveStepsDone"));
        DialogueRunner runner = Runner();
        sb.Append(" 대화중=").Append(runner != null && runner.IsDialogueRunning);
        foreach (LinePresenter p in UnityEngine.Object.FindObjectsByType<LinePresenter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            CanvasGroup g = p.GetComponent<CanvasGroup>();
            sb.Append(" 창[").Append(p.name).Append("] 켜짐=").Append(p.isActiveAndEnabled).Append(" alpha=").Append(g == null ? "-" : g.alpha.ToString("0.00"));
        }
        sb.Append(" 선택지=").Append(Options().Count);
        sb.Append(" 돌고있는명령=").Append(warp != null && warp.Running ? "portalwarp(전환이 아직 돎)" : "portalwarp 아님(전환은 돌지 않음)");
        return sb.ToString();
    }

    static Vector2 ScreenPos(RectTransform r)
    {
        Canvas c = r.GetComponentInParent<Canvas>();
        Camera cam = null;
        if (c != null)
        {
            c = c.rootCanvas;
            if (c.renderMode != RenderMode.ScreenSpaceOverlay) cam = c.worldCamera;
        }
        return RectTransformUtility.WorldToScreenPoint(cam, r.TransformPoint(r.rect.center));
    }

    // 사람이 한 번 누르듯: 그 자리로 옮기고, 누르고, 두 프레임 뒤 뗀다. Space 로 누르는 길이면 Space 키를 누르고 뗀다.
    static IEnumerator Press(Vector2 at)
    {
        if (useSpace)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield break;
        }
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left, true));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
        yield return null;
    }

    // 키 하나를 사람처럼 누르고 두 프레임 뒤 뗀다.
    static IEnumerator PressKey(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        yield return null;
    }

    // 대사 창 자리를 누른다. 떠 있는 대사 창(LinePresenter)의 사각형 가운데를 화면 좌표로 바꿔 누르고, 창이 없으면 화면 아래 가운데를 누른다.
    // 예전에는 늘 화면 아래 가운데(높이 15%)를 눌러, 창이 그 자리에 없으면 클릭이 창에 닿지 않았다.
    static Vector2 LineSpot
    {
        get
        {
            foreach (LinePresenter p in UnityEngine.Object.FindObjectsByType<LinePresenter>(FindObjectsSortMode.None))
            {
                if (p == null || !p.isActiveAndEnabled) continue;
                CanvasGroup g = p.GetComponent<CanvasGroup>();
                if (g != null && g.alpha < 0.05f) continue;
                if (p.transform is RectTransform r) return ScreenPos(r);
            }
            return new Vector2(Screen.width * 0.5f, Screen.height * 0.15f);
        }
    }

    static IEnumerator FreshScene()
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
    }

    // 한 길을 끝까지 걷는다. ribbon 은 리본 물음에서 고를 선택지 글(그 글이 든 선택지를 고른다). 다른 선택지는 맨 앞을 고른다.
    static IEnumerator Walk(string name, string ribbon, bool shot)
    {
        Append("");
        Append("=== 길 " + name + " (리본 물음에서 '" + ribbon + "', 다른 선택지는 맨 앞, 미니게임 성공)");
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        if (Runner() == null || menu == null)
        {
            unfinished.Add(name + ": 러너나 메인 메뉴가 없다");
            Append("STOP: 러너나 메인 메뉴가 없다");
            yield break;
        }
        menu.StartNew();
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Wait(1.5);

        string last = null;
        int sameLinePresses = 0;
        for (int step = 0; step < 400; step++)
        {
            if (PuzzleFlow.IsRunning)
            {
                Append("   미니게임 " + PuzzleFlow.Number + " 열림 -> Finish(true)");
                yield return Wait(1.5);
                PuzzleFlow.Finish(true);
                yield return Wait(1);
                last = null;
                continue;
            }
            string end = Ended();
            if (end != null)
            {
                Append("   끝: " + end + " (" + State() + ")");
                if (shot && end == "엔딩")
                {
                    yield return Wait(2.5);
                    try { if (File.Exists(ShotPath)) File.Delete(ShotPath); } catch (Exception) { }
                    ScreenCapture.CaptureScreenshot(ShotPath);
                    for (int w = 0; w < 300 && !File.Exists(ShotPath); w++) yield return null;
                    Append("   그림 " + ShotPath + " 있음=" + File.Exists(ShotPath));
                }
                Append("=== 길 " + name + " 끝까지 감: " + end);
                yield break;
            }

            TMP_Text text = Line();
            string shown = text == null ? "" : text.text;
            List<MonoBehaviour> options = Options();
            if (options.Count > 0)
            {
                int pick = 0;
                var texts = new List<string>();
                for (int i = 0; i < options.Count; i++)
                {
                    string o = OptionText(options[i]);
                    texts.Add(o);
                    if (o.Contains(ribbon)) pick = i;
                }
                Append("   선택지 [" + string.Join(" | ", texts) + "] -> " + texts[pick] + " (" + State() + ")");
                // 사람이 선택지를 읽고 누르는 틈.
                yield return Wait(1.0);
                // 선택지는 키보드로만 고른다: 창이 뜨면 첫 선택지가 골라져 있으므로 아래 화살표를 pick번 누르고 Enter 로 정한다.
                for (int tryPick = 0; tryPick < 4; tryPick++)
                {
                    List<MonoBehaviour> now = Options();
                    if (now.Count == 0) break;
                    int moves = Mathf.Clamp(pick, 0, now.Count - 1);
                    for (int m = 0; m < now.Count; m++) yield return PressKey(Key.UpArrow);
                    for (int m = 0; m < moves; m++) yield return PressKey(Key.DownArrow);
                    yield return PressKey(Key.Enter);
                    Append("   선택지 아래 화살표 " + moves + "번, Enter" + (tryPick > 0 ? " (다시 " + tryPick + ")" : ""));
                    yield return WaitFor(() => Options().Count == 0, 1.0);
                }
                if (Options().Count > 0)
                {
                    unfinished.Add(name + ": 선택지를 화살표와 Enter 로 고르지 못함");
                    Append("=== 길 " + name + " 선택지를 고르지 못해 멈춤 (" + State() + ")");
                    yield break;
                }
            }
            else
            {
                if (shown != last)
                {
                    Append("   줄: " + shown.Replace("\n", "\\n") + " (" + State() + ")");
                    last = shown;
                    sameLinePresses = 0;
                }
                yield return Press(LineSpot);
            }

            // 누른 뒤: 다음 줄, 선택지, 엔딩, 미니게임 가운데 하나가 오기를 실제 시간으로 기다린다. 오지 않으면 사람처럼 0.5초마다 다시 누른다.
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
                    string at = "멈춤: 길 " + name + ", 누른 뒤 " + StallSeconds + "초 동안 아무것도 오지 않고 창이 숨음. 앞 줄 '" + shown.Replace("\n", "\\n") + "'. 상태: " + State();
                    stalls.Add(at);
                    Append("   " + at);
                    Append("   그때까지의 콘솔 예외와 오류 " + exceptions.Count + "개" + (exceptions.Count == 0 ? "" : ":"));
                    foreach (string e in exceptions) Append("     " + e);
                }
                if (Now - lastPress >= PressEvery && Options().Count == 0)
                {
                    lastPress = Now;
                    if (WindowVisible(t) && now == shown && now.Length > 0)
                    {
                        sameLinePresses++;
                        // 넘김 입력은 길마다 하나(Space 또는 마우스 왼쪽)로만 걷는다. 다른 입력으로 바꾸지 않고, 못 넘기면 기록한다.
                        if (sameLinePresses == 6)
                            Append("   " + (useSpace ? "Space" : "마우스 왼쪽 클릭") + " 누름 6번이 같은 줄을 넘기지 못함 (누른 자리 " + LineSpot + ", " + State() + ")");
                    }
                    yield return Press(LineSpot);
                }
            }
            if (flagged) Append("   " + (came ? "멈춤 뒤 " + (Now - sent).ToString("0.0") + "초 만에 " + why + " 옴" : GiveUpSeconds + "초가 지나도 안 옴. 상태: " + State()));
            if (!came)
            {
                if (!flagged)
                {
                    string at = "멈춤: 길 " + name + ", 앞 줄 '" + shown.Replace("\n", "\\n") + "' 뒤 " + GiveUpSeconds + "초 동안 넘어가지 않음. 상태: " + State();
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

    // 플레이에 들어가 시험 동안의 입력 설정을 건다. title 은 기록 파일 첫 줄에 적는다.
    static IEnumerator Enter(string title)
    {
        stalls.Clear();
        unfinished.Clear();
        exceptions.Clear();
        useSpace = false;
        VnPortalWarp.ThrowAfterNextSwapForTests = false;
        Append("");
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " NoUntieRealPlay " + title + " (실제 시간, 실제 입력, 전환 건너뛰지 않음)");
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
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
        mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
        keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        Append("화면 " + Screen.width + "x" + Screen.height + ", 마우스 " + mouse.name + ", 키보드 " + keyboard.name);
    }

    // 입력 설정을 되돌리고(되돌릴 값이 null 이면 건너뛴다) 플레이에서 나와 판정한다.
    static void Restore()
    {
        VnPortalWarp.ThrowAfterNextSwapForTests = false;
        try { if (savedSettings != null) InputSystem.settings = savedSettings; }
        catch (Exception e) { Append("입력 설정 되돌리기에서 예외(건너뜀): " + e.GetType().Name + " " + e.Message); }
        savedSettings = null;
        Application.logMessageReceived -= OnLog;
    }

    static IEnumerator Leave()
    {
        Append("");
        Append("멈춤 " + stalls.Count + "곳, 끝까지 못 간 길 " + unfinished.Count + "개");
        foreach (string s in stalls) Append("  " + s);
        foreach (string u in unfinished) Append("  " + u);
        yield return new ExitPlayMode();
        Assert.IsEmpty(stalls, string.Join("\n", stalls));
        Assert.IsEmpty(unfinished, string.Join("\n", unfinished));
    }

    // 대사 줄을 Space 키로만 넘기며 두 길을 걷는다.
    [UnityTest]
    [Timeout(900000)]
    public IEnumerator NoUntieAndUntieWithSpace()
    {
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        yield return Enter("Space 로 넘김");
        try
        {
            useSpace = true;
            yield return Walk("리본 안 풀어 줌 (Space)", "풀어 주지", true);
            useSpace = true;
            yield return Walk("리본 풀어 줌 (Space)", "풀어 준다", false);
        }
        finally { Restore(); }
        yield return Leave();
    }

    // 예전에는 대사 줄을 마우스 왼쪽 클릭으로 넘기고 선택지를 마우스로 눌렀다. 대사와 선택지는 이제 키보드로만 다루므로(현호님 12-19 09:16, 09:38)
    // 대사는 Space, 선택지는 화살표와 Enter 로 넘기며 두 길을 걷는다. 시험 이름은 그대로 둔다.
    [UnityTest]
    [Timeout(900000)]
    public IEnumerator NoUntieAndUntieWithMouse()
    {
        yield return Enter("Space 로 넘김 (예전 마우스 시험)");
        try
        {
            useSpace = true;
            yield return Walk("리본 안 풀어 줌 (예전 마우스 시험, Space)", "풀어 주지", false);
            useSpace = true;
            yield return Walk("리본 풀어 줌 (예전 마우스 시험, Space)", "풀어 준다", false);
        }
        finally { Restore(); }
        yield return Leave();
    }

    // 차원문 전환이 배경을 바꾼 바로 뒤에 예외가 한 번 나도 '풀어 주지 않는다' 길이 엔딩까지 가는지 본다(Space 로 넘김).
    [UnityTest]
    [Timeout(900000)]
    public IEnumerator NoUntieWithSwapException()
    {
        yield return Enter("전환의 배경 바꾸기에서 예외 한 번");
        try
        {
            useSpace = true;
            VnPortalWarp.ThrowAfterNextSwapForTests = true;
            yield return Walk("리본 안 풀어 줌 (배경 바꾸기 예외)", "풀어 주지", false);
            bool thrown = !VnPortalWarp.ThrowAfterNextSwapForTests;
            Append("   일부러 던진 예외가 났음=" + thrown + ", 그 예외가 콘솔에 남음=" + exceptions.Exists(e => e.Contains("시험이 일부러 던진 예외")));
            if (!thrown) unfinished.Add("배경 바꾸기 예외: 길에서 차원문 전환이 배경을 바꾸지 않아 예외가 나지 않았다");
        }
        finally { Restore(); }
        yield return Leave();
    }
}
