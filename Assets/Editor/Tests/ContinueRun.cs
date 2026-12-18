// order 289 temp check, branch tcontinue only, never merged.
// Follows Assets/Editor/Tests/ScriptShots.cs of origin/tscript of this repository.
// call: unity-test <worktree> EditMode ContinueRun TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.Core;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class ContinueRun
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "이어하기_기록.txt";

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

    static string CurrentNode(DialogueRunner runner)
    {
        return Get(Get(runner, "Dialogue"), "CurrentNode") as string;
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

    [UnityTest]
    public IEnumerator EndingThenContinue()
    {
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        yield return Wait(2);

        DialogueRunner runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        VnMainMenu menu = ShownMenu();
        Append("first open: runner=" + (runner != null) + " menu shown=" + (menu != null)
            + " can continue=" + (menu != null && menu.CanContinue)
            + " dialogue running=" + (runner != null && runner.IsDialogueRunning)
            + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0));
        Button early = FindButton("이어하기");
        Append("continue button before ending: found=" + (early != null) + " interactable=" + (early != null && early.interactable));

        if (runner != null && menu != null)
        {
            // play node Ending to its end: the menu's own public start, with the runner's start node set to Ending
            runner.startNode = "Ending";
            menu.StartNew();
            MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
            int lines = 0;
            string last = "";
            double began = EditorApplication.timeSinceStartup;
            while (GameObject.Find("Ending Screen") == null && EditorApplication.timeSinceStartup - began < 150)
            {
                yield return Wait(0.4);
                string now = LineText();
                if (now != last) { last = now; lines++; }
                if (next != null) { try { next.Invoke(runner, null); } catch (Exception) { } }
            }
            Append("ending played: line changes=" + lines + " last line=" + last + " end screen=" + (GameObject.Find("Ending Screen") != null)
                + " seconds=" + (EditorApplication.timeSinceStartup - began).ToString("0.0"));
            Append("saved while end screen is up=" + PlayerPrefs.GetInt(VnContinue.Key, 0));

            // the advance input on the end screen: Space
            yield return Wait(1.5);
            Keyboard keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            bool back = false;
            for (int i = 0; i < 30 && !back; i++)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Wait(0.5);
                back = menu == null && ShownMenu() != null;
            }
            Append("space on end screen brought the main menu back=" + back);
            if (!back)
            {
                Append("FALLBACK: the queued Space did not reach the end screen in the check editor; saving and loading scene 0 by hand");
                VnContinue.Save(VnContinue.EndingSeen);
                ScreenFade.LoadScene("VNMain");
                for (int i = 0; i < 40 && !(menu == null && ShownMenu() != null); i++) yield return Wait(0.5);
            }
            yield return Wait(2);

            menu = ShownMenu();
            runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
            Append("after ending: menu shown=" + (menu != null) + " can continue=" + (menu != null && menu.CanContinue)
                + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0)
                + " dialogue running=" + (runner != null && runner.IsDialogueRunning));

            string shot = Folder + "이어하기_메인화면.png";
            if (File.Exists(shot)) File.Delete(shot);
            ScreenCapture.CaptureScreenshot(shot);
            for (int w = 0; w < 300 && !File.Exists(shot); w++) yield return null;
            Append("shot exists " + File.Exists(shot));

            Button button = FindButton("이어하기");
            Append("continue button: found=" + (button != null) + " interactable=" + (button != null && button.interactable));
            if (button != null && button.interactable && menu != null)
            {
                button.onClick.Invoke();
                yield return Wait(0.3);
                Append("continue pressed: started node=" + menu.StartedNode + " menu shown=" + menu.IsShown);
                yield return Wait(3);
                VisualNovelStage stage = UnityEngine.Object.FindFirstObjectByType<VisualNovelStage>();
                Append("current node=" + CurrentNode(runner) + " background=" + (stage != null ? stage.CurrentBackground : "")
                    + " portrait=" + (stage != null ? stage.CurrentPortrait : ""));
                Append("first line=" + LineText());
                Append("puzzle running=" + BeforeJam.Flow.PuzzleFlow.IsRunning);
            }
        }

        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Append("done, saved value cleared");
    }
}
