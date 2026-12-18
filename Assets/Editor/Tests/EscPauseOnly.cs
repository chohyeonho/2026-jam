// order 290 temp check, branch tesc only, never merged.
// The way of shooting follows ManagerShots (tmgrshot) and MeteorShots (tmeteor) of this repository.
// call: unity-test <worktree> EditMode EscPauseOnly TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.Core;
using BeforeJam.VN;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

public class EscPauseOnly
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string VnScene = "Assets/Scenes/VN/VNMain.unity";
    const string GameScene = "Assets/Scenes/BallCatSandbox.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "esc_기록.txt";

    static int changedCount;
    static Keyboard keyboard;

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            Append("   LOG " + type + ": " + condition);
    }

    static void OnChanged() { changedCount++; }

    static string Commit()
    {
        try
        {
            var info = new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short HEAD")
            {
                WorkingDirectory = Path.GetDirectoryName(Application.dataPath),
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using (var p = System.Diagnostics.Process.Start(info))
            {
                string text = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(5000);
                return text;
            }
        }
        catch (Exception e) { return "? (" + e.Message + ")"; }
    }

    static IEnumerator Wait(double seconds)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < seconds) yield return null;
    }

    static IEnumerator WaitFor(Func<bool> done, double max)
    {
        double began = EditorApplication.timeSinceStartup;
        while (!done() && EditorApplication.timeSinceStartup - began < max) yield return null;
    }

    static PauseMenu Menu() { return UnityEngine.Object.FindFirstObjectByType<PauseMenu>(); }

    static bool PanelShown()
    {
        PauseMenu m = Menu();
        if (m == null) return false;
        FieldInfo f = typeof(PauseMenu).GetField("panel", Any);
        GameObject panel = f != null ? f.GetValue(m) as GameObject : null;
        return panel != null && panel.activeInHierarchy;
    }

    static bool Loading()
    {
        Type fade = typeof(PauseMenu).Assembly.GetType("BeforeJam.Core.ScreenFade");
        PropertyInfo p = fade != null ? fade.GetProperty("IsLoading", Any) : null;
        return p != null && (bool)p.GetValue(null);
    }

    static string State()
    {
        return "IsPaused=" + PauseMenu.IsPaused + " panel=" + PanelShown() + " timeScale=" + Time.timeScale
            + " fullScreenMode=" + Screen.fullScreenMode + " fullScreen=" + Screen.fullScreen
            + " GameSettings.Changed calls=" + changedCount;
    }

    // Esc through a test keyboard of the input system; when the hidden editor drops the key, the same path PauseMenu's action calls.
    static IEnumerator PressEsc(string what)
    {
        bool before = PauseMenu.IsPaused;
        int changedBefore = changedCount;
        if (keyboard == null || !keyboard.added) keyboard = InputSystem.AddDevice<Keyboard>("EscPauseOnlyKeyboard");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
        for (int i = 0; i < 3; i++) yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        for (int i = 0; i < 3; i++) yield return null;
        string way = "input system test keyboard";
        if (PauseMenu.IsPaused == before)
        {
            MethodInfo pressed = typeof(PauseMenu).GetMethod("OnPausePressed", Any);
            if (pressed != null && Menu() != null)
            {
                pressed.Invoke(Menu(), new object[] { default(InputAction.CallbackContext) });
                way = "key not taken by the editor; PauseMenu.OnPausePressed called, the path the Esc action calls";
            }
            else way = "key not taken and OnPausePressed not found";
            for (int i = 0; i < 3; i++) yield return null;
        }
        Append("   " + what + " by " + way + ": " + State() + ", mode change calls during this Esc=" + (changedCount - changedBefore));
    }

    static IEnumerator Shot(string file)
    {
        string shot = Folder + file;
        try { if (File.Exists(shot)) File.Delete(shot); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(shot);
        for (int w = 0; w < 300 && !File.Exists(shot); w++) yield return null;
        yield return Wait(0.3);
        Append("   shot " + file + " exists " + File.Exists(shot));
    }

    static void Hook()
    {
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        GameSettings.Changed -= OnChanged;
        GameSettings.Changed += OnChanged;
        changedCount = 0;
    }

    static void Unhook()
    {
        Application.logMessageReceived -= OnLog;
        GameSettings.Changed -= OnChanged;
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        keyboard = null;
    }

    IEnumerator EscRound(string where, string file)
    {
        Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        yield return Wait(0.5);
        changedCount = 0;
        Append(" " + where + " before Esc: " + State());
        FullScreenMode modeBefore = Screen.fullScreenMode;
        yield return PressEsc("first Esc");
        bool opened = PauseMenu.IsPaused && PanelShown();
        bool modeKept = Screen.fullScreenMode == modeBefore;
        int changedAfterFirst = changedCount;
        yield return Shot(file);
        yield return PressEsc("second Esc");
        bool closed = !PauseMenu.IsPaused && !PanelShown() && Time.timeScale == 1f;
        Append(" " + where + " RESULT: pause shown " + opened + ", full screen mode kept " + modeKept
            + " (" + modeBefore + " -> " + Screen.fullScreenMode + "), mode change calls " + changedCount
            + " (after first Esc " + changedAfterFirst + "), closed by second Esc and going on " + closed);
        Assert.IsTrue(opened, where + ": pause not shown");
        Assert.AreEqual(0, changedCount, where + ": mode change code called");
        Assert.IsTrue(closed, where + ": second Esc did not close");
    }

    [UnityTest]
    [Timeout(300000)]
    public IEnumerator A_Dialogue()
    {
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(Commit() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " dialogue scene " + VnScene);
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(VnScene);
        yield return new EnterPlayMode();
        Hook();
        VnMainMenu menu = null;
        yield return WaitFor(() => (menu = ShownMenu()) != null, 15);
        yield return Wait(1);
        if (menu == null)
        {
            Append("STOP: no main menu");
            Unhook();
            yield return new ExitPlayMode();
            Assert.Fail("no main menu");
        }
        menu.StartNew();
        yield return Wait(3);
        yield return WaitFor(() => !Loading() && Stage() != null, 20);
        yield return Wait(2);
        Append(" stage BeforeJam.VN.VisualNovelStage found " + (Stage() != null) + ", loading " + Loading());
        IEnumerator round = EscRound("dialogue", "esc_대사.png");
        Exception failed = null;
        while (true)
        {
            try { if (!round.MoveNext()) break; }
            catch (Exception e) { failed = e; break; }
            yield return round.Current;
        }
        Unhook();
        yield return new ExitPlayMode();
        if (failed != null) throw failed;
    }

    [UnityTest]
    [Timeout(300000)]
    public IEnumerator B_Minigame()
    {
        Append(Commit() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " minigame scene " + GameScene);
        EditorSceneManager.OpenScene(GameScene);
        yield return new EnterPlayMode();
        Hook();
        yield return WaitFor(() => !Loading(), 20);
        yield return Wait(3);
        IEnumerator round = EscRound("minigame", "esc_미니게임.png");
        Exception failed = null;
        while (true)
        {
            try { if (!round.MoveNext()) break; }
            catch (Exception e) { failed = e; break; }
            yield return round.Current;
        }
        Unhook();
        yield return new ExitPlayMode();
        if (failed != null) throw failed;
    }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
        {
            if (m != null && m.IsShown) return m;
        }
        return null;
    }

    static MonoBehaviour Stage()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m != null && m.GetType().FullName == "BeforeJam.VN.VisualNovelStage") return m;
        }
        return null;
    }
}
