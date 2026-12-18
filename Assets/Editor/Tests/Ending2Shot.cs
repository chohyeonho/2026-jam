// order 289 temp check, branch tend2shot only, never merged.
// Follows Assets/Editor/Tests/Ending1Shot.cs (origin/tending1) of this repository.
// call: unity-test <worktree> EditMode Ending2Shot TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.VN;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public class Ending2Shot
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string ProgressKey = "vn.progress";
    const string EndingName = "second";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Shot => Folder + "엔딩2_화면.png";
    static string Report => Folder + "엔딩2_look.txt";
    static readonly List<string> errors = new List<string>();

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

    static void ClearProgress()
    {
        PlayerPrefs.DeleteKey(ProgressKey);
        PlayerPrefs.Save();
    }

    static Transform EndScreen(VisualNovelStage stage)
    {
        return stage != null ? stage.transform.Find("Ending Screen") : null;
    }

    static object Call(object o, string method, params object[] args)
    {
        if (o == null) return null;
        foreach (MethodInfo m in o.GetType().GetMethods(Any))
        {
            if (m.Name != method || m.GetParameters().Length != args.Length) continue;
            try { return m.Invoke(o, args); } catch (Exception e) { Append(method + " threw: " + e.Message); return null; }
        }
        Append("no method " + method + " on " + o.GetType().Name);
        return null;
    }

    static bool Shown(Component menu)
    {
        if (menu == null) return false;
        PropertyInfo p = menu.GetType().GetProperty("IsShown", Any);
        return p != null && p.GetValue(menu) is bool b && b;
    }

    static void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(type + ": " + message);
    }

    [UnityTest]
    public IEnumerator Shoot()
    {
        LogAssert.ignoreFailingMessages = true;
        try { File.Delete(Shot); File.Delete(Report); } catch (Exception) { }
        Append(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        ClearProgress();
        errors.Clear();

        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived += OnLog;

        // main menu, at most 15 s
        VisualNovelStage stage = null;
        Component menu = null;
        double start = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - start < 15)
        {
            if (stage == null) stage = UnityEngine.Object.FindFirstObjectByType<VisualNovelStage>();
            if (stage != null && menu == null) menu = stage.GetComponent("VnMainMenu");
            if (Shown(menu)) break;
            yield return null;
        }
        Append("stage found: " + (stage != null) + ", menu shown: " + Shown(menu));
        yield return Wait(0.5);
        if (menu != null) Call(menu, "StartNew");
        yield return Wait(1.5);
        Append("menu shown after StartNew: " + Shown(menu));

        // the script has no branch to ending 2 yet, so the stage is asked directly
        if (stage != null) Call(stage, "ShowEnding", EndingName);
        Append("shown name: " + EndingName + " (VisualNovelStage.ShowEnding called directly)");
        start = EditorApplication.timeSinceStartup;
        while (EndScreen(stage) == null && EditorApplication.timeSinceStartup - start < 15) yield return null;
        Transform screen = EndScreen(stage);
        Append("ending screen built: " + (screen != null));
        yield return Wait(3.0); // fade in

        if (screen != null)
        {
            Transform picture = screen.Find("Picture");
            if (picture != null)
            {
                var image = picture.GetComponent<UnityEngine.UI.Image>();
                var rt = (RectTransform)picture;
                Append("picture sprite: " + (image != null && image.sprite != null ? image.sprite.name + " " + image.sprite.rect.width + "x" + image.sprite.rect.height : "(none)")
                    + ", rect " + rt.rect.width.ToString("F1") + "x" + rt.rect.height.ToString("F1")
                    + ", canvas " + ((RectTransform)screen).rect.width.ToString("F1") + "x" + ((RectTransform)screen).rect.height.ToString("F1")
                    + ", pivot " + rt.pivot);
            }
            else Append("picture: (none, placeholder text only)");
            Append("text child: " + (screen.Find("Text") != null));
        }
        Append("screen " + Screen.width + "x" + Screen.height);

        ScreenCapture.CaptureScreenshot(Shot);
        start = EditorApplication.timeSinceStartup;
        while (!File.Exists(Shot) && EditorApplication.timeSinceStartup - start < 10) yield return null;
        yield return Wait(0.5);
        Append("shot written: " + File.Exists(Shot));

        Application.logMessageReceived -= OnLog;
        Append("Error logs: " + errors.Count);
        foreach (string e in errors) Append("  " + e);

        yield return new ExitPlayMode();
        ClearProgress();
        Assert.IsTrue(File.Exists(Shot), "no screenshot");
    }
}
