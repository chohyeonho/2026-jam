// order 290 temp, branch ttrans only, never merged.
// Follows Assets/Editor/Tests/FlowCheckShots.cs of origin/tflow3 (cba196f) and WrapShots.cs of twrap of this repository.
// call: unity-test <worktree> EditMode TransitionShots TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.Core;
using BeforeJam.Flow;
using BeforeJam.HairyBall;
using BeforeJam.VN;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class TransitionShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "전환_look.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            Append("LOG " + type + ": " + condition);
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

    static object Get(object o, string name)
    {
        if (o == null) return null;
        Type t = o.GetType();
        while (t != null)
        {
            PropertyInfo p = t.GetProperty(name, Any | BindingFlags.DeclaredOnly);
            if (p != null) { try { return p.GetValue(o); } catch (Exception) { return null; } }
            FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
            if (f != null) return f.GetValue(o);
            t = t.BaseType;
        }
        return null;
    }

    static DialogueRunner Runner() { return UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
        {
            if (m != null && m.IsShown) return m;
        }
        return null;
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "OptionItem" || !m.gameObject.activeInHierarchy) continue;
            MethodInfo pick = m.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
            if (pick != null) { try { pick.Invoke(m, null); } catch (Exception) { } }
            return;
        }
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception) { } }
    }

    static float CoverAlpha()
    {
        Image cover = Get(ScreenFade.Instance, "cover") as Image;
        return cover != null && cover.enabled ? cover.color.a : 0f;
    }

    static string Player()
    {
        PlayerHealth player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
        return player == null ? "(no PlayerHealth)" : "time left=" + player.Health.ToString("0.00") + " elapsed=" + Get(player, "Elapsed");
    }

    [UnityTest]
    [Timeout(600000)]
    public IEnumerator StoryToMinigame()
    {
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);

        VnMainMenu menu = ShownMenu();
        if (Runner() == null || menu == null)
        {
            Append("STOP: no runner or no main menu");
            Application.logMessageReceived -= OnLog;
            yield return new ExitPlayMode();
            Assert.Fail("no runner or no main menu");
        }
        menu.StartNew();
        yield return Wait(3);

        string mid = Folder + "전환_가운데.png";
        string after = Folder + "전환_뒤.png";
        try { if (File.Exists(mid)) File.Delete(mid); } catch (Exception) { }
        try { if (File.Exists(after)) File.Delete(after); } catch (Exception) { }

        bool midAsked = false;
        bool reached = false;
        float last = 0f;
        double began = EditorApplication.timeSinceStartup;
        double nextAt = began;
        double outStart = -1, inEnd = -1;
        while (EditorApplication.timeSinceStartup - began < 240)
        {
            yield return null;
            double now = EditorApplication.timeSinceStartup;
            float a = CoverAlpha();
            if (a != last)
            {
                if (last <= 0f && outStart < 0) outStart = now;
                Append("   t=" + (now - began).ToString("0.000") + " alpha=" + a.ToString("0.000") + " puzzle running=" + PuzzleFlow.IsRunning
                    + " covering=" + ScreenFade.IsCovering + " timeScale=" + Time.timeScale);
                last = a;
            }
            if (!midAsked && a >= 0.3f && a < 0.9f && !PuzzleFlow.IsRunning)
            {
                midAsked = true;
                ScreenCapture.CaptureScreenshot(mid);
                Append("mid shot asked at alpha=" + a.ToString("0.000"));
            }
            if (PuzzleFlow.IsRunning && !ScreenFade.IsCovering && UnityEngine.Object.FindFirstObjectByType<PlayerHealth>() != null)
            {
                inEnd = now;
                reached = true;
                break;
            }
            if (!PuzzleFlow.IsRunning && !ScreenFade.IsCovering && now >= nextAt)
            {
                nextAt = now + 0.4;
                Next();
            }
        }
        Append("reached minigame=" + reached + " mid asked=" + midAsked + " from first dark to all clear seconds="
            + (outStart >= 0 && inEnd >= 0 ? (inEnd - outStart).ToString("0.00") : "?") + " fadeDuration=" + FadePauseSettings.Current.FadeDuration);
        Append("right after the cover left: " + Player());
        yield return Wait(1.5);
        Append("1.5 s later, nothing combed: " + Player());
        ScreenCapture.CaptureScreenshot(after);
        for (int w = 0; w < 300 && !File.Exists(after); w++) yield return null;
        yield return Wait(0.3);
        Append("mid exists " + File.Exists(mid) + " after exists " + File.Exists(after));
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
    }
}
