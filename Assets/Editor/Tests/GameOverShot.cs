// order 290 temp check, branch tgoshot only, never merged.
// Follows Assets/Editor/Tests/FlowCheckShots.cs (origin/tflow3 cba196f) and MeteorShots.cs (origin/tmeteor) of this repository.
// call: unity-test <worktree> EditMode GameOverShot TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class GameOverShot
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string StageName = "BeforeJam.VN.VisualNovelStage";
    const string MenuName = "BeforeJam.VN.VnMainMenu";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "게임오버_화면_기록.txt";
    static string ShotPath => Folder + "게임오버_화면.png";
    static int errors;

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        errors++;
        if (errors <= 20) Append("LOG " + type + ": " + condition);
    }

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

    static MonoBehaviour FindByName(string fullName)
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m != null && m.GetType().FullName == fullName) return m;
        }
        return null;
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

    static string Rect(RectTransform rt)
    {
        if (rt == null) return "(no rect)";
        var c = new Vector3[4];
        rt.GetWorldCorners(c);
        return "screen rect x " + c[0].x.ToString("0.0") + ".." + c[2].x.ToString("0.0") + " y " + c[0].y.ToString("0.0") + ".." + c[2].y.ToString("0.0");
    }

    [UnityTest]
    public IEnumerator Shot()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            try { if (File.Exists(ShotPath)) File.Delete(ShotPath); } catch (Exception) { }
            Append("run: commit " + Commit() + " at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        errors = 0;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        yield return Wait(2);

        MonoBehaviour menu = FindByName(MenuName);
        Append("menu found: " + (menu != null) + ", shown: " + Get(menu, "IsShown"));
        if (menu != null && Get(menu, "IsShown") is bool shown && shown)
        {
            MethodInfo start = menu.GetType().GetMethod("StartNew", Any, null, Type.EmptyTypes, null);
            Append("call " + MenuName + ".StartNew: " + (start != null));
            start?.Invoke(menu, null);
            yield return Wait(2);
            Append("menu shown after StartNew: " + Get(menu, "IsShown"));
        }

        MonoBehaviour stage = FindByName(StageName);
        Append("stage found: " + (stage != null) + (stage != null ? " on '" + stage.gameObject.name + "'" : ""));
        Assert.IsNotNull(stage, "no " + StageName);

        MethodInfo show = stage.GetType().GetMethod("ShowGameOverScreen", Any, null, new[] { typeof(string) }, null);
        Append("ShowGameOverScreen found: " + (show != null));
        Assert.IsNotNull(show, "no ShowGameOverScreen(string)");
        show.Invoke(stage, new object[] { "게임 오버" });
        yield return Wait(4);

        GameObject endScreen = Get(stage, "endScreen") as GameObject;
        Append("IsGameOverShown: " + Get(stage, "IsGameOverShown") + ", end screen: " + (endScreen != null ? endScreen.name : "(none)"));
        if (endScreen != null)
        {
            foreach (Image image in endScreen.GetComponentsInChildren<Image>(true))
            {
                Sprite s = image.sprite;
                Append("image '" + image.gameObject.name + "': sprite " + (s != null ? s.name + " " + s.rect.width + "x" + s.rect.height : "(none)")
                    + ", " + Rect(image.rectTransform) + ", preserveAspect " + image.preserveAspect + ", active " + image.gameObject.activeInHierarchy + ", color " + image.color);
            }
            foreach (Text t in endScreen.GetComponentsInChildren<Text>(true))
                Append("text '" + t.gameObject.name + "': " + t.text);
            foreach (TMPro.TMP_Text t in endScreen.GetComponentsInChildren<TMPro.TMP_Text>(true))
                Append("tmp text '" + t.gameObject.name + "': " + t.text + ", " + Rect(t.rectTransform));
        }
        Append("screen " + Screen.width + "x" + Screen.height);

        ScreenCapture.CaptureScreenshot(ShotPath);
        for (int w = 0; w < 300 && !File.Exists(ShotPath); w++) yield return null;
        Append("shot written: " + File.Exists(ShotPath));
        Append("Error logs: " + errors);
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Assert.IsTrue(File.Exists(ShotPath), "shot not written");
    }
}
