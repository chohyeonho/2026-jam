// order 289 temp check, branch tend2shot2 only, never merged.
// Follows Assets/Editor/Tests/Ending1Shot.cs (origin/tending1) of this repository.
// call: unity-test <worktree> EditMode Ending2Shot TestName
// The stage is named in full: a second VisualNovelStage lives in the global namespace
// (Assets/Scripts/UI/VisualNovelStage.cs, the Alice sample), and a test class in the global
// namespace binds the bare name to that one before any using directive.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class Ending2Shot
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string ProgressKey = "vn.progress";
    const string EndingName = "second";
    const string BackgroundName = "ending2";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string ShotBg => Folder + "엔딩2_배경.png";
    static string ShotEnd => Folder + "엔딩2_화면.png";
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

    static object Call(object o, string method, params object[] args)
    {
        if (o == null) return null;
        foreach (MethodInfo m in o.GetType().GetMethods(Any))
        {
            if (m.Name != method || m.GetParameters().Length != args.Length) continue;
            Append("call " + o.GetType().FullName + "." + method + (m.IsPublic ? " (public)" : " (not public, by reflection)"));
            try { return m.Invoke(o, args); } catch (Exception e) { Append(method + " threw: " + (e.InnerException ?? e).Message); return null; }
        }
        Append("no method " + method + " on " + o.GetType().FullName);
        return null;
    }

    static object Field(object o, string name)
    {
        if (o == null) return null;
        FieldInfo f = o.GetType().GetField(name, Any);
        return f != null ? f.GetValue(o) : null;
    }

    static bool Prop(object o, string name)
    {
        if (o == null) return false;
        PropertyInfo p = o.GetType().GetProperty(name, Any);
        return p != null && p.GetValue(o) is bool b && b;
    }

    static string RectOf(Image image)
    {
        if (image == null) return "(no image)";
        var rt = image.rectTransform;
        var c = new Vector3[4];
        rt.GetWorldCorners(c);
        Canvas canvas = image.canvas;
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]);
        Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
        return "sprite " + (image.sprite != null ? image.sprite.name + " " + image.sprite.rect.width + "x" + image.sprite.rect.height : "(none)")
            + ", screen rect x " + a.x.ToString("F1") + ".." + b.x.ToString("F1") + " y " + a.y.ToString("F1") + ".." + b.y.ToString("F1")
            + ", local " + rt.rect.width.ToString("F1") + "x" + rt.rect.height.ToString("F1")
            + ", preserveAspect " + image.preserveAspect + ", type " + image.type
            + ", enabled " + image.enabled + ", active " + image.gameObject.activeInHierarchy + ", color " + image.color
            + ", canvas " + (canvas != null ? canvas.name + " " + canvas.renderMode : "(none)");
    }

    static void DumpRoots()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            Append("scene " + s.path + " loaded " + s.isLoaded);
            if (!s.isLoaded) continue;
            foreach (GameObject go in s.GetRootGameObjects())
            {
                var names = new List<string>();
                foreach (Component c in go.GetComponents<Component>()) names.Add(c != null ? c.GetType().FullName : "(missing script)");
                Append("  root " + go.name + " active " + go.activeSelf + ": " + string.Join(", ", names));
            }
        }
    }

    static IEnumerator Capture(string path)
    {
        try { File.Delete(path); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(path);
        double start = EditorApplication.timeSinceStartup;
        while (!File.Exists(path) && EditorApplication.timeSinceStartup - start < 10) yield return null;
        yield return Wait(0.5);
        Append("shot written: " + Path.GetFileName(path) + " " + File.Exists(path));
    }

    static void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(type + ": " + message);
    }

    [UnityTest]
    public IEnumerator Shoot()
    {
        LogAssert.ignoreFailingMessages = true;
        try { File.Delete(ShotBg); File.Delete(ShotEnd); File.Delete(Report); } catch (Exception) { }
        Append(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        ClearProgress();
        errors.Clear();

        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived += OnLog;

        // main menu, at most 15 s
        BeforeJam.VN.VisualNovelStage stage = null;
        Component menu = null;
        double start = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - start < 15)
        {
            if (stage == null)
            {
                var all = UnityEngine.Object.FindObjectsByType<BeforeJam.VN.VisualNovelStage>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (all.Length > 0) stage = all[0];
            }
            if (stage != null && menu == null) menu = stage.GetComponent("VnMainMenu");
            if (Prop(menu, "IsShown")) break;
            yield return null;
        }
        Append("stage found: " + (stage != null) + (stage != null ? " (" + stage.GetType().FullName + " on '" + stage.name + "', active " + stage.gameObject.activeInHierarchy + ", enabled " + stage.enabled + ")" : "")
            + ", menu shown: " + Prop(menu, "IsShown"));
        if (stage == null) DumpRoots();
        yield return Wait(0.5);
        if (menu != null) Call(menu, "StartNew");

        // first line: the runner runs and the menu is gone, then time for the line to appear
        object runner = Field(stage, "runner");
        start = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - start < 10 && !(Prop(runner, "IsDialogueRunning") && !Prop(menu, "IsShown"))) yield return null;
        Append("menu shown after StartNew: " + Prop(menu, "IsShown") + ", dialogue running: " + Prop(runner, "IsDialogueRunning"));
        yield return Wait(2.5);

        // shot 1: the background command's own method
        if (stage != null) Call(stage, "ShowBackground", BackgroundName);
        yield return Wait(1.0);
        Append("shot 1 background name: " + BackgroundName + ", CurrentBackground: " + (stage != null ? stage.CurrentBackground : "(no stage)"));
        Append("shot 1 " + RectOf(Field(stage, "background") as Image));
        Append("screen " + Screen.width + "x" + Screen.height);
        yield return Capture(ShotBg);

        // shot 2: the script has no branch to ending 2 yet, so the stage is asked directly
        if (stage != null) Call(stage, "ShowEnding", EndingName);
        start = EditorApplication.timeSinceStartup;
        while (Field(stage, "endScreen") as GameObject == null && EditorApplication.timeSinceStartup - start < 15) yield return null;
        GameObject screen = Field(stage, "endScreen") as GameObject;
        Append("shot 2 ending name: " + EndingName + ", ending screen built: " + (screen != null) + (screen != null ? " ('" + screen.name + "')" : ""));
        yield return Wait(3.0); // fade in, then the asked second
        if (screen != null)
        {
            foreach (Image image in screen.GetComponentsInChildren<Image>(true))
                Append("shot 2 image '" + image.name + "': " + RectOf(image));
            foreach (TMPro.TMP_Text text in screen.GetComponentsInChildren<TMPro.TMP_Text>(true))
                Append("shot 2 text '" + text.name + "' active " + text.gameObject.activeInHierarchy + ": " + text.text);
        }
        yield return Capture(ShotEnd);

        Application.logMessageReceived -= OnLog;
        Append("Error logs: " + errors.Count);
        foreach (string e in errors) Append("  " + e);

        yield return new ExitPlayMode();
        ClearProgress();
        Assert.IsTrue(File.Exists(ShotBg), "no background screenshot");
        Assert.IsTrue(File.Exists(ShotEnd), "no ending screenshot");
    }
}
