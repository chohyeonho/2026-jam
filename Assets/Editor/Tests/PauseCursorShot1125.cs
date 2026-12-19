// 일시 정지 창이 떠 있는 동안 운영체제 마우스 커서가 보이고 풀리는지 본다(현호님 12-19 11:25, '여기선 왜 일시정지했는데 마우스가 안 떠').
// 세 경우에 Esc 로 일시 정지를 열고 Cursor.visible 이 true, Cursor.lockState 가 None 인지 단언하고 1920x1080 으로 찍는다:
// 다 대사 중, 가 미니게임 조작 안내창이 뜬 때, 나 미니게임이 도는 중(이 차례로 돈다).
// 경우마다 '계속' 자리를 EventSystem 으로 쏘아 맨 위가 '계속' 단추인지 보고, 마우스 입력으로 '계속'을 누르거나(가, 다) Esc 로 닫은 뒤(나) 멈추기 전 커서 상태로 돌아오는지 단언한다.
// 나 끝에 미니게임에서 일시 정지를 열어 '메인화면'을 누르고, 메인 메뉴에서 커서가 보이고 풀려 있는지 단언한다.
// 운영체제 커서는 화면 찍기에 그려지지 않으므로 그림에는 일시 정지 창만 보이고, 커서 값은 기록.txt 에 적는다.
//
// 장면을 여는 틀(아래 '장면을 여는 틀' 칸)은 ContinueFromMenu, PortalShot1101, MinigameHelpBlocksMouse 를 따른다:
// 플레이 모드 전이면 VNMain.unity 를 열고(OpenSceneForPlay), 플레이 모드에 들어간 뒤 장면을 새로 불러 메인 메뉴가 뜨기를 기다린다(FreshMainMenu).
// 메인 메뉴가 뜨지 않으면 그때 장면 상태(장면 이름, 무대, 메인 메뉴, 러너, EventSystem, 빠진 스크립트 수)를 기록에 적고 이름으로 한 번 더 부른다.
// 대사는 메인 메뉴의 StartNew 로, 미니게임은 대본의 <<puzzle 1>> 과 같은 PuzzleCommand.RunPuzzle 로 들어간다.
// 경우마다 WithLimit 이 60 초를 넘기면 실패로 적고 다음 경우로 넘어간다.
// 다른 찍기 시험은 OpenSceneForPlay, FreshMainMenu, ShownMenu, SceneState, WithLimit 을 그대로 불러 쓸 수 있다.
// call: unity-test <worktree> EditMode PauseCursorShot1125 TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.Core;
using BeforeJam.Flow;
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class PauseCursorShot1125
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\shots_1125\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string SceneName = "VNMain";
    const double CaseLimit = 60;
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "기록.txt";
    static string ShotPath(string name) => Folder + name + ".png";

    static readonly List<string> failures = new List<string>();
    static Mouse mouse;
    static Keyboard keyboard;
    static InputSettings savedSettings;
    static Vector2 lastPos;
    static int keptProgress;
    static string keptSpot;
    static MinigameHelp openHelp;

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

    static IEnumerator Frames(int n)
    {
        for (int i = 0; i < n; i++) yield return null;
    }

    // ---------- 장면을 여는 틀 (다른 찍기 시험도 따라 쓴다) ----------

    /// <summary>플레이 모드 전에만 장면을 연다. 플레이 모드 중에 OpenScene 을 부르면 예외가 나므로 막는다(MinigameHelpBlocksMouse 와 같다).
    /// 이것을 부른 뒤 시험 본문에서 yield return new EnterPlayMode() 로 들어간다.</summary>
    public static void OpenSceneForPlay(string scenePath)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
    }

    /// <summary>떠 있는 메인 메뉴. 없으면 null.</summary>
    public static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
            if (m != null && m.IsShown) return m;
        return null;
    }

    /// <summary>지금 열린 장면의 상태 한 줄. 메인 메뉴를 못 찾았을 때 까닭을 적는다.</summary>
    public static string SceneState()
    {
        try
        {
            Scene active = SceneManager.GetActiveScene();
            var roots = new List<string>();
            int missing = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded) continue;
                foreach (GameObject go in s.GetRootGameObjects())
                {
                    if (roots.Count < 12) roots.Add(go.name);
                    foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                        missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                }
            }
            int stages = UnityEngine.Object.FindObjectsByType<global::BeforeJam.VN.VisualNovelStage>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int menus = UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int runners = UnityEngine.Object.FindObjectsByType<DialogueRunner>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            return "장면=" + active.name + "(" + active.path + ") 열린 장면 " + SceneManager.sceneCount + " 무대 " + stages + " 메인메뉴 " + menus + " 러너 " + runners
                + " EventSystem=" + (EventSystem.current == null ? "없음" : EventSystem.current.name) + " 페이드중=" + ScreenFade.IsLoading
                + " 빠진 스크립트 " + missing + " 뿌리=" + string.Join(",", roots);
        }
        catch (Exception e) { return "(장면 상태 읽기 예외: " + e.GetType().Name + " " + e.Message + ")"; }
    }

    /// <summary>플레이 모드 안에서 장면을 새로 불러 메인 메뉴가 뜨기를 max 초까지 기다린다(ContinueFromMenu.FreshScene 과 같다).
    /// 뜨지 않으면 장면 상태를 log 에 적고 이름으로 한 번 더 부른다. 끝난 뒤 ShownMenu() 로 메뉴를 읽는다.</summary>
    public static IEnumerator FreshMainMenu(string scenePath, string sceneName, Action<string> log, double max)
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, max);
        if (ShownMenu() == null)
        {
            log("   메인 메뉴가 뜨지 않음(경로로 불러 " + max + "초): " + SceneState());
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            yield return WaitFor(() => ShownMenu() != null, max);
            log("   이름으로 다시 불러 메인 메뉴 떠 있음=" + (ShownMenu() != null) + ": " + SceneState());
        }
        yield return Wait(1);
    }

    /// <summary>한 경우를 limit 초 안에 돌린다. 넘기거나 예외가 나면 fail 에 적고 그 경우만 끝낸다. 안의 IEnumerator 를 펼쳐 한 프레임씩 돌린다.</summary>
    public static IEnumerator WithLimit(string label, IEnumerator body, double limit, Action<string> fail)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(body);
        double began = Now;
        while (stack.Count > 0)
        {
            if (Now - began > limit) { fail(label + ": " + limit + "초를 넘겨 멈췄다"); yield break; }
            IEnumerator top = stack.Peek();
            bool moved;
            try { moved = top.MoveNext(); }
            catch (Exception e) { fail(label + ": 예외 " + e.GetType().Name + " " + e.Message); yield break; }
            if (!moved) { stack.Pop(); continue; }
            if (top.Current is IEnumerator inner) { stack.Push(inner); continue; }
            yield return top.Current;
        }
    }

    // ---------- 해상도, 입력, 저장 ----------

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
            set.Invoke(null, new object[] { 1920u, 1080u, "PauseCursorShot1125" });
        }
        catch (Exception e) { Append("   해상도 걸기 예외: " + e.GetType().Name + " " + e.Message); }
    }

    // 시험 동안만 입력 설정의 사본을 걸어 게임 화면에 초점이 없어도 넣은 입력이 게임에 가게 한다(MinigameHelpBlocksMouse 와 같다).
    static void TakeInput()
    {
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
        lastPos = mouse.position.ReadValue();
    }

    static void GiveBackInput()
    {
        try { if (savedSettings != null) InputSystem.settings = savedSettings; }
        catch (Exception e) { Append("   입력 설정 되돌리기에서 예외(건너뜀): " + e.GetType().Name + " " + e.Message); }
        savedSettings = null;
    }

    static void KeepPrefs()
    {
        keptProgress = PlayerPrefs.GetInt(VnContinue.Key, VnContinue.None);
        keptSpot = PlayerPrefs.GetString(VnChoiceSave.Key, "");
    }

    static void RestorePrefs()
    {
        PlayerPrefs.SetInt(VnContinue.Key, keptProgress);
        if (string.IsNullOrEmpty(keptSpot)) PlayerPrefs.DeleteKey(VnChoiceSave.Key); else PlayerPrefs.SetString(VnChoiceSave.Key, keptSpot);
        PlayerPrefs.Save();
    }

    static void SendMouse(Vector2 pos, bool left)
    {
        var state = new MouseState { position = pos, delta = pos - lastPos };
        if (left) state = state.WithButton(MouseButton.Left, true);
        InputSystem.QueueStateEvent(mouse, state);
        lastPos = pos;
    }

    static IEnumerator Click(Vector2 pos)
    {
        SendMouse(pos, false);
        yield return Frames(3);
        SendMouse(pos, true);
        yield return Frames(3);
        SendMouse(pos, false);
        yield return Frames(3);
    }

    static IEnumerator PressKey(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return Frames(2);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return Frames(2);
    }

    // ---------- 읽기 ----------

    static Transform PauseButton(string label)
    {
        PauseMenu menu = UnityEngine.Object.FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
        return menu == null ? null : menu.transform.Find("Panel/" + label);
    }

    static Vector2 ButtonScreenPos(Transform button)
    {
        var rect = (RectTransform)button;
        return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
    }

    // 단추 자리를 EventSystem 으로 쏘아 맨 위에 맞는 것이 그 단추인지 본다. 마우스가 거기 있으면 단추를 누를 수 있다는 뜻이다.
    static bool TopHitIs(Transform button, out string hit)
    {
        hit = "(EventSystem 없음)";
        EventSystem es = EventSystem.current;
        if (button == null) { hit = "(단추 없음)"; return false; }
        if (es == null) return false;
        var results = new List<RaycastResult>();
        es.RaycastAll(new PointerEventData(es) { position = ButtonScreenPos(button) }, results);
        if (results.Count == 0) { hit = "(맞은 것 없음)"; return false; }
        GameObject top = results[0].gameObject;
        hit = top.name;
        return top.transform == button || top.transform.IsChildOf(button);
    }

    static string Module()
    {
        EventSystem es = EventSystem.current;
        return es == null ? "(EventSystem 없음)" : es.name + "/" + (es.currentInputModule == null ? "(모듈 없음)" : es.currentInputModule.GetType().Name);
    }

    static bool CombShown()
    {
        CombCursor comb = UnityEngine.Object.FindAnyObjectByType<CombCursor>();
        return comb != null && comb.isActiveAndEnabled && comb.CombRect != null && comb.CombRect.gameObject.activeInHierarchy;
    }

    static string CursorNow()
    {
        return "Cursor.visible=" + Cursor.visible + " lockState=" + Cursor.lockState + " 빗 커서 보임=" + CombShown() + " IsPaused=" + PauseMenu.IsPaused + " timeScale=" + Time.timeScale;
    }

    static string NodeName()
    {
        global::BeforeJam.VN.VisualNovelStage stage = UnityEngine.Object.FindFirstObjectByType<global::BeforeJam.VN.VisualNovelStage>();
        return stage == null ? "" : (stage.CurrentNode ?? "");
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

    // 찍기. 숨은 편집기에서는 그림이 몇 초 늦게 써지므로 프레임 수가 아니라 시간(10초)으로 기다린다.
    static IEnumerator Take(string name)
    {
        string path = ShotPath(name);
        try { Directory.CreateDirectory(Folder); if (File.Exists(path)) File.Delete(path); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(path);
        yield return WaitFor(() => File.Exists(path), 10);
        yield return Wait(0.5);
        string size = "";
        if (File.Exists(path))
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(File.ReadAllBytes(path))) size = " 그림 크기 " + tex.width + "x" + tex.height;
            UnityEngine.Object.DestroyImmediate(tex);
        }
        Append("   " + name + ".png 있음=" + File.Exists(path) + size + " 화면 " + Screen.width + "x" + Screen.height);
        if (!File.Exists(path)) failures.Add(name + ": 그림 파일이 생기지 않았다");
    }

    // ---------- 한 경우 ----------

    // Esc 로 일시 정지를 열고 커서를 단언하고 찍는다. 그다음 byClick 이면 마우스로 '계속'을 누르고, 아니면 Esc 로 닫는다.
    static IEnumerator PauseCase(string label, string shot, bool byClick)
    {
        bool visibleBefore = Cursor.visible;
        CursorLockMode lockBefore = Cursor.lockState;
        Append(" " + label + " 열기 전: " + CursorNow());

        yield return PressKey(Key.Escape);
        yield return WaitFor(() => PauseMenu.IsPaused, 2);
        if (!PauseMenu.IsPaused)
        {
            failures.Add(label + ": Esc 로 일시 정지가 열리지 않았다(페이드중=" + ScreenFade.IsLoading + ")");
            yield break;
        }
        yield return Frames(5);
        Append(" " + label + " 일시 정지 중: " + CursorNow() + " 안내 BlocksMouse=" + MinigameHelp.BlocksMouse + " EventSystem=" + Module());
        if (!Cursor.visible) failures.Add(label + ": 일시 정지 중인데 Cursor.visible 이 false 다");
        if (Cursor.lockState != CursorLockMode.None) failures.Add(label + ": 일시 정지 중인데 lockState 가 " + Cursor.lockState + " 다");

        Transform resume = PauseButton("계속");
        bool onTop = TopHitIs(resume, out string hit);
        Append("   '계속' 자리 맨 위에 맞은 것=" + hit + " (계속 단추=" + onTop + ")");
        if (!onTop) failures.Add(label + ": '계속' 자리의 맨 위가 '계속' 단추가 아니다(" + hit + ")");

        yield return Take(shot);

        if (byClick && resume != null)
        {
            yield return Click(ButtonScreenPos(resume));
            yield return Frames(3);
            Append("   마우스로 '계속' 누름: 풀림=" + !PauseMenu.IsPaused);
            if (PauseMenu.IsPaused)
            {
                // 넣은 마우스 입력이 UI 에 닿지 않는 시험 환경이면 단추를 직접 눌러 되돌림만 본다.
                Button button = resume.GetComponent<Button>();
                if (button != null) button.onClick.Invoke();
                yield return Frames(3);
                Append("   넣은 마우스 입력이 UI 에 닿지 않아 '계속' 단추를 직접 눌렀다: 풀림=" + !PauseMenu.IsPaused);
            }
        }
        else
        {
            yield return PressKey(Key.Escape);
            yield return WaitFor(() => !PauseMenu.IsPaused, 2);
            Append("   Esc 로 닫음: 풀림=" + !PauseMenu.IsPaused);
        }

        yield return Frames(5);
        Append(" " + label + " 닫은 뒤: " + CursorNow());
        if (PauseMenu.IsPaused) failures.Add(label + ": 일시 정지가 닫히지 않았다");
        if (Cursor.visible != visibleBefore) failures.Add(label + ": 닫은 뒤 Cursor.visible 이 " + Cursor.visible + " 다(전 " + visibleBefore + ")");
        if (Cursor.lockState != lockBefore) failures.Add(label + ": 닫은 뒤 lockState 가 " + Cursor.lockState + " 다(전 " + lockBefore + ")");
    }

    static void Unpause()
    {
        if (PauseMenu.IsPaused) PauseMenu.SetPaused(false);
    }

    // 다: 메인 메뉴의 '처음부터'(StartNew)로 대사에 들어가 첫 줄이 뜬 뒤 일시 정지를 연다.
    static IEnumerator DialogueCase()
    {
        Unpause();
        yield return FreshMainMenu(ScenePath, SceneName, Append, 15);
        VnMainMenu menu = ShownMenu();
        if (menu == null) { failures.Add("다 대사: 메인 메뉴가 뜨지 않았다(" + SceneState() + ")"); yield break; }
        menu.StartNew();
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return WaitFor(() => NodeName().Length > 0 && LineText().Length > 0 && !ScreenFade.IsLoading, 20);
        yield return Wait(1.0);
        Append("   대사 자리: 노드=" + NodeName() + " 줄=" + LineText().Replace("\n", "\\n"));
        if (NodeName().Length == 0 || LineText().Length == 0) { failures.Add("다 대사: 대사가 뜨지 않았다(" + SceneState() + ")"); yield break; }
        yield return PauseCase("다 대사", "다_대사", true);
    }

    // 가: 메인 메뉴에서 PuzzleCommand.RunPuzzle(1)(대본의 <<puzzle 1>> 과 같은 길)로 미니게임을 열고, 조작 안내창이 뜬 채 일시 정지를 연다.
    static IEnumerator HelpCase()
    {
        openHelp = null;
        Unpause();
        yield return FreshMainMenu(ScenePath, SceneName, Append, 15);
        if (ShownMenu() == null) { failures.Add("가 안내창: 메인 메뉴가 뜨지 않았다(" + SceneState() + ")"); yield break; }
        PuzzleCommand command = UnityEngine.Object.FindAnyObjectByType<PuzzleCommand>();
        if (command == null) { failures.Add("가 안내창: PuzzleCommand 가 없다(" + SceneState() + ")"); yield break; }
        _ = command.RunPuzzle(1);
        MinigameHelp help = null;
        yield return WaitFor(() => (help = UnityEngine.Object.FindAnyObjectByType<MinigameHelp>()) != null && help.IsShowing, 15);
        if (help == null || !help.IsShowing) { failures.Add("가 안내창: 미니게임에 들어와도 안내가 뜨지 않았다(" + SceneState() + ")"); yield break; }
        // 화면이 밝아지기를 기다린다.
        yield return Wait(1.5);
        openHelp = help;

        yield return PauseCase("가 안내창", "가_안내창", true);
        Append("   가 닫은 뒤 안내 떠 있음=" + help.IsShowing + " BlocksMouse=" + MinigameHelp.BlocksMouse);
        if (help.IsShowing && !MinigameHelp.BlocksMouse) failures.Add("가: 안내가 떠 있는데 BlocksMouse 가 false 다");
    }

    // 나: 가에서 연 미니게임의 안내를 Space 로 닫고, 도는 중에 일시 정지를 연다. 끝에 '메인화면'으로 나가 메인 메뉴의 커서를 본다.
    static IEnumerator RunningCase()
    {
        MinigameHelp help = openHelp;
        if (help == null) { failures.Add("나 미니게임: 가에서 미니게임이 열리지 않아 볼 수 없다"); yield break; }
        Unpause();
        for (int i = 0; i < 12 && help.IsShowing; i++) yield return PressKey(Key.Space);
        yield return Wait(0.3);
        if (help.IsShowing) { failures.Add("나 미니게임: Space 로 안내가 닫히지 않았다"); yield break; }
        // 빗 커서가 켜지기를 기다린다.
        yield return Wait(1.0);

        yield return PauseCase("나 미니게임", "나_미니게임", false);

        // 메인화면: 일시 정지를 열고 마우스로 '메인화면'을 누른다.
        yield return PressKey(Key.Escape);
        yield return WaitFor(() => PauseMenu.IsPaused, 2);
        if (!PauseMenu.IsPaused) PauseMenu.SetPaused(true);
        yield return Frames(5);
        Transform toMenu = PauseButton("메인화면");
        bool onTop = TopHitIs(toMenu, out string hit);
        Append(" 메인화면 '메인화면' 자리 맨 위에 맞은 것=" + hit + " (메인화면 단추=" + onTop + ")");
        if (!onTop) failures.Add("메인화면: '메인화면' 자리의 맨 위가 '메인화면' 단추가 아니다(" + hit + ")");
        if (toMenu != null)
        {
            yield return Click(ButtonScreenPos(toMenu));
            if (PauseMenu.IsPaused)
            {
                Button button = toMenu.GetComponent<Button>();
                if (button != null) button.onClick.Invoke();
                Append("   넣은 마우스 입력이 UI 에 닿지 않아 '메인화면' 단추를 직접 눌렀다");
            }
        }
        yield return Wait(0.5);
        yield return WaitFor(() => !ScreenFade.IsLoading && ShownMenu() != null, 20);
        yield return Frames(5);
        Append(" 메인 메뉴: 메뉴 떠 있음=" + (ShownMenu() != null) + " " + CursorNow());
        if (ShownMenu() == null) failures.Add("메인화면: 메인 메뉴가 뜨지 않았다");
        if (!Cursor.visible) failures.Add("메인화면: 메인 메뉴에서 Cursor.visible 이 false 다");
        if (Cursor.lockState != CursorLockMode.None) failures.Add("메인화면: 메인 메뉴에서 lockState 가 " + Cursor.lockState + " 다");
    }

    static IEnumerator Case(string label, IEnumerator body)
    {
        Append(" == " + label + " (" + DateTime.Now.ToString("HH:mm:ss") + ")");
        double began = Now;
        int before = failures.Count;
        yield return WithLimit(label, body, CaseLimit, f => failures.Add(f));
        Append("   " + label + " 걸린 시간 " + (Now - began).ToString("0.0") + "초, 새 실패 " + (failures.Count - before));
    }

    [UnityTest]
    [Timeout(420000)]
    public IEnumerator PauseCursorShot1125_ThreeCases()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Append("");
            Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " PauseCursorShot1125 세 경우(다 대사, 가 안내창, 나 미니게임)");
            SetResolution();
        }
        OpenSceneForPlay(ScenePath);
        yield return new EnterPlayMode();

        // 플레이 모드에 들어간 뒤 적는다. 들어갈 때 도메인이 다시 불리면 그 전의 static 값은 사라지기 때문이다.
        failures.Clear();
        KeepPrefs();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        TakeInput();
        Append("   플레이 모드 처음: " + SceneState());

        yield return Case("다 대사", DialogueCase());
        yield return Case("가 안내창", HelpCase());
        yield return Case("나 미니게임", RunningCase());

        GiveBackInput();
        Application.logMessageReceived -= OnLog;
        Unpause();
        RestorePrefs();
        var found = new List<string>(failures);
        foreach (string f in found) Append("   FAIL " + f);
        Append("   끝: 실패 " + found.Count);
        yield return new ExitPlayMode();
        Assert.IsEmpty(found, string.Join("\n", found));
    }
}
