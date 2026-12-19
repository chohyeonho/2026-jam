// 일시 정지 창이 떠 있는 동안 운영체제 마우스 커서가 보이고 풀리는지 본다(현호님 12-19 11:25, '여기선 왜 일시정지했는데 마우스가 안 떠').
// 세 경우에 Esc 로 일시 정지를 열고 몇 프레임 뒤 Cursor.visible 이 true, Cursor.lockState 가 None 인지 단언하고 1920x1080 으로 찍는다:
// 가 미니게임 조작 안내창이 뜬 때, 나 미니게임이 도는 중, 다 대사 중.
// 경우마다 '계속' 자리를 EventSystem 으로 쏘아 맨 위가 '계속' 단추인지 보고, 마우스 입력으로 '계속'을 누르거나(가, 다) Esc 로 닫은 뒤(나) 멈추기 전 커서 상태로 돌아오는지 단언한다.
// 마지막에 미니게임에서 일시 정지를 열어 '메인화면'을 누르고, 메인 메뉴에서 커서가 보이고 풀려 있는지 단언한다.
// 운영체제 커서는 화면 찍기에 그려지지 않으므로 그림에는 일시 정지 창만 보이고, 커서 값은 기록.txt 에 적는다.
// 흐름은 MinigameHelpBlocksMouse(미니게임 열기, 입력 넣기)와 PortalShot1101(해상도, 대사 들어가기, 찍기)을 따른다.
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
        if (es == null || button == null) return false;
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

    static IEnumerator Take(string name)
    {
        string path = ShotPath(name);
        try { Directory.CreateDirectory(Folder); if (File.Exists(path)) File.Delete(path); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(path);
        for (int w = 0; w < 300 && !File.Exists(path); w++) yield return null;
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

    // Esc 로 일시 정지를 열고 몇 프레임 뒤 커서를 단언하고 찍는다. 그다음 byClick 이면 마우스로 '계속'을 누르고, 아니면 Esc 로 닫는다.
    static IEnumerator PauseCase(string label, string shot, bool byClick)
    {
        bool visibleBefore = Cursor.visible;
        CursorLockMode lockBefore = Cursor.lockState;
        Append(" " + label + " 열기 전: " + CursorNow());

        yield return PressKey(Key.Escape);
        yield return Frames(5);
        Append(" " + label + " 일시 정지 중: " + CursorNow() + " 안내 BlocksMouse=" + MinigameHelp.BlocksMouse + " EventSystem=" + Module());
        if (!PauseMenu.IsPaused) failures.Add(label + ": Esc 로 일시 정지가 열리지 않았다");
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
            yield return Frames(3);
            Append("   Esc 로 닫음: 풀림=" + !PauseMenu.IsPaused);
        }

        yield return Frames(5);
        Append(" " + label + " 닫은 뒤: " + CursorNow());
        if (PauseMenu.IsPaused) failures.Add(label + ": 일시 정지가 닫히지 않았다");
        if (Cursor.visible != visibleBefore) failures.Add(label + ": 닫은 뒤 Cursor.visible 이 " + Cursor.visible + " 다(전 " + visibleBefore + ")");
        if (Cursor.lockState != lockBefore) failures.Add(label + ": 닫은 뒤 lockState 가 " + Cursor.lockState + " 다(전 " + lockBefore + ")");
    }

    static IEnumerator Begin()
    {
        failures.Clear();
        KeepPrefs();
        SetResolution();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
    }

    static IEnumerator End()
    {
        GiveBackInput();
        Application.logMessageReceived -= OnLog;
        if (PauseMenu.IsPaused) PauseMenu.SetPaused(false);
        yield return new ExitPlayMode();
        RestorePrefs();
        foreach (string f in failures) Append("   FAIL " + f);
        Assert.IsEmpty(failures, string.Join("\n", failures));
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

    [UnityTest]
    [Timeout(600000)]
    public IEnumerator PauseCursorShot1125_Minigame()
    {
        Append("");
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " PauseCursorShot1125 미니게임(가 안내창, 나 도는 중, 메인화면)");
        yield return Begin();
        TakeInput();

        yield return Wait(1.0);
        PuzzleCommand command = UnityEngine.Object.FindAnyObjectByType<PuzzleCommand>();
        if (command == null) failures.Add("PuzzleCommand 가 VNMain 에 없다");
        else _ = command.RunPuzzle(1);

        MinigameHelp help = null;
        yield return WaitFor(() => (help = UnityEngine.Object.FindAnyObjectByType<MinigameHelp>()) != null && help.IsShowing, 15);
        if (help == null || !help.IsShowing) failures.Add("미니게임에 들어와도 안내가 뜨지 않았다");
        // 화면이 밝아지기를 기다린다.
        yield return Wait(1.5);

        if (help != null && help.IsShowing)
        {
            yield return PauseCase("가 안내창", "가_안내창", true);
            Append("   가 닫은 뒤 안내 떠 있음=" + help.IsShowing + " BlocksMouse=" + MinigameHelp.BlocksMouse);
            if (help.IsShowing && !MinigameHelp.BlocksMouse) failures.Add("가: 안내가 떠 있는데 BlocksMouse 가 false 다");

            // Space 로 안내를 닫는다.
            for (int i = 0; i < 12 && help.IsShowing; i++) yield return PressKey(Key.Space);
            yield return Wait(0.3);
            if (help.IsShowing) failures.Add("Space 로 안내가 닫히지 않았다");

            yield return PauseCase("나 미니게임", "나_미니게임", false);

            // 메인화면: 일시 정지를 열고 마우스로 '메인화면'을 누른다.
            yield return PressKey(Key.Escape);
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

        yield return End();
    }

    [UnityTest]
    [Timeout(600000)]
    public IEnumerator PauseCursorShot1125_Dialogue()
    {
        Append("");
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " PauseCursorShot1125 대사(다)");
        yield return Begin();

        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
        TakeInput();
        VnMainMenu menu = ShownMenu();
        MethodInfo begin = menu == null ? null : menu.GetType().GetMethod("Begin", Any, null, new[] { typeof(string) }, null);
        if (begin != null)
        {
            try { begin.Invoke(menu, new object[] { "ContinueBeforeBranch" }); } catch (Exception e) { Append("   Begin 예외: " + (e.InnerException ?? e).Message); }
        }
        else
        {
            DialogueRunner runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
            Append("   메인화면 Begin 없음, StartDialogue 로 들어감");
            if (runner != null) { try { runner.StartDialogue("ContinueBeforeBranch"); } catch (Exception e) { Append("   StartDialogue 예외: " + e.Message); } }
        }
        yield return Wait(1.5);
        yield return WaitFor(() => LineText().Length > 0 && !ScreenFade.IsLoading, 15);
        yield return Wait(1.0);
        string line = LineText();
        Append("   대사 줄=" + line.Replace("\n", "\\n"));
        if (line.Length == 0) failures.Add("다: 대사가 뜨지 않았다");

        yield return PauseCase("다 대사", "다_대사", true);
        Append("   다 닫은 뒤 대사 줄=" + LineText().Replace("\n", "\\n"));

        yield return End();
    }
}
