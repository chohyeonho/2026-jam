// order 289 temp check, branch tportal6 only, never merged (taken from tportal5 of this repository, output names 빨려듦5_).
// order 289 temp check, branch tportal5 only, never merged. Two shots 0.4 s apart (taken from tportal4 of this repository).
// Taken from the earlier worker's PortalSuckShot (branch tportal3) of this repository; three shots 0.3 s apart and the look file's first line names the commit.
// call: unity-test <worktree> EditMode PortalSuckShot TestName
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
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class PortalSuckShot
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    static string Report => Folder + "빨려듦5_look.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static string Commit()
    {
        try
        {
            string git = Path.Combine(Directory.GetCurrentDirectory(), ".git");
            string dir = git;
            if (File.Exists(git))
            {
                string text = File.ReadAllText(git).Trim();
                if (!text.StartsWith("gitdir:")) return "커밋 모름";
                dir = text.Substring("gitdir:".Length).Trim();
                if (!Path.IsPathRooted(dir)) dir = Path.Combine(Directory.GetCurrentDirectory(), dir);
            }
            string head = File.ReadAllText(Path.Combine(dir, "HEAD")).Trim();
            if (head.StartsWith("ref:")) return head;
            return head.Length >= 7 ? head.Substring(0, 7) : "커밋 모름";
        }
        catch (Exception) { return "커밋 모름"; }
    }

    static IEnumerator Wait(double seconds)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < seconds) yield return null;
    }

    static bool LookTexts(string when, string target)
    {
        bool found = false;
        foreach (TMP_Text t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (string.IsNullOrEmpty(t.text)) continue;
            if (t.text.Contains(target)) found = true;
        }
        Append(when + " found=" + found);
        return found;
    }

    static void LookFx(string when)
    {
        PortalSuckFx fx = UnityEngine.Object.FindFirstObjectByType<PortalSuckFx>();
        if (fx == null) { Append(when + " fx none"); return; }
        var rect = (RectTransform)fx.transform;
        var c = new Vector3[4];
        rect.GetWorldCorners(c);
        Append(when + " fx motes " + fx.MoteCount + " children " + fx.transform.childCount + " clock " + fx.Clock.ToString("0.00") + " parent " + fx.transform.parent.name
            + " world corners " + c[0] + " " + c[2] + " Screen " + Screen.width + "x" + Screen.height);
    }

    static IEnumerator Snap(string file)
    {
        string path = Folder + file;
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        for (int w = 0; w < 300 && !File.Exists(path); w++) yield return null;
        Append(file + " exists " + File.Exists(path));
    }

    [UnityTest]
    public IEnumerator Shot()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { File.WriteAllText(Report, Commit() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n"); } catch (Exception) { }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        yield return Wait(2);

        DialogueRunner runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        Append("runner=" + (runner != null));
        if (runner != null)
        {
            const string node = "Floor1_After";
            const string target = "차원문이 열렸다냥";
            runner.Stop();
            for (int i = 0; i < 300 && runner.IsDialogueRunning; i++) yield return null;
            yield return Wait(0.5);
            runner.StartDialogue(node);
            yield return Wait(4);
            bool found = LookTexts("first", target);
            MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
            for (int a = 0; a < 14 && !found && next != null; a++)
            {
                next.Invoke(runner, null);
                yield return Wait(2.5);
                found = LookTexts("advance " + (a + 1), target);
            }
            if (found)
            {
                yield return Wait(3);
                LookFx("shot a");
                yield return Snap("빨려듦5_a.png");
                yield return Wait(0.4);
                LookFx("shot b");
                yield return Snap("빨려듦5_b.png");
                for (int w = 0; w < 4; w++) yield return null;
            }
        }
        yield return new ExitPlayMode();
        Append("end " + DateTime.Now.ToString("HH:mm:ss"));
    }
}
