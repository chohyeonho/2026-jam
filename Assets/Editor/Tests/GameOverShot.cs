// order 289 temp check, branch tgobtn only, never merged.
// Cut down from Assets/Editor/Tests/FlowCheckShots.cs (origin/tgameover a999e72) of this repository: the fail side only.
// call: unity-test <worktree> EditMode GameOverShot TestName
using System;
using System.Collections;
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
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class GameOverShot
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string ShotFile = "게임오버_화면2.png";
    const string ButtonName = "메인화면으로";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "게임오버_화면2_look.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static string Head()
    {
        try
        {
            string git = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ".git");
            string dir = git;
            if (File.Exists(git))
            {
                string t = File.ReadAllText(git).Trim();
                if (t.StartsWith("gitdir:")) dir = t.Substring(7).Trim();
            }
            string head = File.ReadAllText(Path.Combine(dir, "HEAD")).Trim();
            return head.Length >= 40 && !head.StartsWith("ref:") ? head.Substring(0, 7) : head;
        }
        catch (Exception e) { return "HEAD unread: " + e.Message; }
    }

    static IEnumerator Wait(double seconds)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < seconds) yield return null;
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
    static VisualNovelStage Stage() { return UnityEngine.Object.FindFirstObjectByType<VisualNovelStage>(); }

    static string CurrentNode()
    {
        return Get(Get(Runner(), "Dialogue"), "CurrentNode") as string;
    }

    static string LineText()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            if (Get(m, "lineText") is TMP_Text text)
            {
                string who = (Get(m, "characterNameText") as TMP_Text)?.text;
                return (string.IsNullOrEmpty(who) ? "" : who + ": ") + text.text;
            }
        }
        return "(no line presenter)";
    }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
        {
            if (m != null && m.IsShown) return m;
        }
        return null;
    }

    static Button FindButton(string name)
    {
        foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (b != null && b.gameObject.name == name) return b;
        }
        return null;
    }

    static bool GameOverShown()
    {
        VisualNovelStage stage = Stage();
        return stage != null && stage.IsGameOverShown;
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "OptionItem" || !m.gameObject.activeInHierarchy) continue;
            MethodInfo pick = m.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
            if (pick != null) { try { pick.Invoke(m, null); Append("   option picked (first)"); } catch (Exception) { } }
            return;
        }
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception) { } }
    }

    static IEnumerator AdvanceUntil(Func<bool> done, double max, string label)
    {
        int lines = 0;
        string last = LineText();
        double began = EditorApplication.timeSinceStartup;
        bool ok = false;
        while (EditorApplication.timeSinceStartup - began < max)
        {
            yield return Wait(0.4);
            if (done()) { ok = true; break; }
            string now = LineText();
            if (now != last) { last = now; lines++; }
            Next();
        }
        Append(label + ": reached=" + ok + " line changes=" + lines + " last line=" + last + " node=" + CurrentNode()
            + " seconds=" + (EditorApplication.timeSinceStartup - began).ToString("0.0"));
    }

    static IEnumerator WaitFor(Func<bool> done, double max)
    {
        double began = EditorApplication.timeSinceStartup;
        while (!done() && EditorApplication.timeSinceStartup - began < max) yield return null;
    }

    // The button's rectangle on the screen, measured from the top left, in screen pixels and in 1920x1080 terms.
    static string ButtonRect(Button button)
    {
        if (button == null) return "button rect: (no button)";
        var c = new Vector3[4];
        ((RectTransform)button.transform).GetWorldCorners(c);
        float left = c[0].x, right = c[2].x, top = Screen.height - c[2].y, bottom = Screen.height - c[0].y;
        float k = Screen.height > 0 ? 1080f / Screen.height : 1f;
        float kx = Screen.width > 0 ? 1920f / Screen.width : 1f;
        return "button rect (from top left) screen=" + Screen.width + "x" + Screen.height
            + " px x " + left.ToString("0.0") + ".." + right.ToString("0.0") + " y " + top.ToString("0.0") + ".." + bottom.ToString("0.0")
            + " | in 1920x1080: x " + (left * kx).ToString("0.0") + ".." + (right * kx).ToString("0.0")
            + " y " + (top * k).ToString("0.0") + ".." + (bottom * k).ToString("0.0")
            + " center y " + ((top + bottom) * 0.5f * k).ToString("0.0")
            + " | anchoredPosition=" + ((RectTransform)button.transform).anchoredPosition
            + " sizeDelta=" + ((RectTransform)button.transform).sizeDelta;
    }

    [UnityTest]
    [Timeout(600000)]
    public IEnumerator GameOverShot_ButtonSpot()
    {
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);

        DialogueRunner runner = Runner();
        VnMainMenu menu = ShownMenu();
        Append("1 main menu shown=" + (menu != null) + " runner=" + (runner != null));
        if (runner == null || menu == null)
        {
            Append("STOP: no runner or no main menu");
            PlayerPrefs.DeleteKey(VnContinue.Key);
            PlayerPrefs.Save();
            yield return new ExitPlayMode();
            Assert.Fail("no runner or no main menu");
        }

        menu.StartNew();
        yield return Wait(4);
        Append("2 new game: node=" + CurrentNode());

        yield return AdvanceUntil(() => PuzzleFlow.IsRunning, 200, "3 lines to the minigame");
        yield return WaitFor(() => UnityEngine.Object.FindFirstObjectByType<PlayerHealth>() != null, 20);
        yield return Wait(2.5);

        PlayerHealth player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
        if (player != null)
        {
            player.Step(59f, true, false);
            player.Step(1f, true, false);
            player.Step(5f, true, false);
            Append("4 sixty seconds put in: time left=" + player.Health.ToString("0.00") + " failed=" + player.HasFailed + " puzzle running=" + PuzzleFlow.IsRunning);
        }
        else Append("4 no PlayerHealth");
        yield return Wait(1);
        if (PuzzleFlow.IsRunning)
        {
            Append("FALLBACK: the time did not end the puzzle; PuzzleFlow.Finish(false) by hand");
            PuzzleFlow.Finish(false);
        }
        yield return AdvanceUntil(() => GameOverShown() || FindButton(ButtonName) != null, 90, "4 fail lines to the game over screen");
        yield return Wait(2.5);

        Button button = FindButton(ButtonName);
        Append("5 game over: IsGameOverShown=" + GameOverShown() + " button=" + (button != null));
        Append(ButtonRect(button));

        string shot = Folder + ShotFile;
        try { if (File.Exists(shot)) File.Delete(shot); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(shot);
        for (int w = 0; w < 300 && !File.Exists(shot); w++) yield return null;
        Append("   shot " + ShotFile + " exists " + File.Exists(shot));

        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        yield return new ExitPlayMode();
        Append("done, saved value cleared " + DateTime.Now.ToString("HH:mm:ss"));
    }
}
