// order 289 temp check, branch tstorefront only, never merged.
// Follows Assets/Editor/Tests/ContinueRun.cs of origin/tcontinue (ca61890) of this repository.
// call: unity-test <worktree> EditMode StorefrontShots TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class StorefrontShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "바깥배경_look.txt";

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

    static IEnumerator Scene(string label, string node, string file)
    {
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        yield return Wait(2);

        DialogueRunner runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        VnMainMenu menu = ShownMenu();
        Append(label + ": runner=" + (runner != null) + " menu shown=" + (menu != null));
        if (runner != null && menu != null)
        {
            runner.startNode = node;
            menu.StartNew();
            yield return Wait(4);
            VisualNovelStage stage = UnityEngine.Object.FindFirstObjectByType<VisualNovelStage>();
            Image bg = Get(stage, "background") as Image;
            string rect = "";
            if (bg != null)
            {
                var c = new Vector3[4];
                bg.rectTransform.GetWorldCorners(c);
                rect = "corners(px) x " + c[0].x.ToString("0.0") + ".." + c[2].x.ToString("0.0") + " y " + c[0].y.ToString("0.0") + ".." + c[2].y.ToString("0.0");
            }
            Append(label + ": menu shown after start=" + menu.IsShown + " background name=" + (stage != null ? stage.CurrentBackground : "")
                + " sprite=" + (bg != null && bg.sprite != null ? bg.sprite.name + " " + bg.sprite.rect.width + "x" + bg.sprite.rect.height : "(none)")
                + " " + rect + " screen=" + Screen.width + "x" + Screen.height);
            Append(label + ": first line=" + LineText());
            string shot = Folder + file;
            if (File.Exists(shot)) File.Delete(shot);
            ScreenCapture.CaptureScreenshot(shot);
            for (int w = 0; w < 300 && !File.Exists(shot); w++) yield return null;
            Append(label + ": shot exists " + File.Exists(shot));
        }
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator OpeningAndEnding()
    {
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        yield return Scene("opening", "Start", "바깥배경_오프닝.png");
        yield return Scene("ending", "Ending", "바깥배경_엔딩.png");
        Append("done");
    }
}
