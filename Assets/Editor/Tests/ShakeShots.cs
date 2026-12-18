// order 289 temp check, branch tshake only, never merged.
// Follows 289_PortalSuckShot.cs.txt (this repository's own temp shot test of origin/tportal3).
// call: unity-test <worktree> EditMode ShakeShots TestName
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

public class ShakeShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    static string Report => Folder + "떨림_look.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static string Head()
    {
        try
        {
            string git = Path.Combine(Directory.GetCurrentDirectory(), ".git");
            string dir = git;
            if (File.Exists(git))
            {
                string text = File.ReadAllText(git).Trim();
                if (text.StartsWith("gitdir:")) dir = text.Substring(7).Trim();
            }
            string head = File.ReadAllText(Path.Combine(dir, "HEAD")).Trim();
            return head.Length >= 40 && !head.StartsWith("ref:") ? head.Substring(0, 7) : head;
        }
        catch (Exception e) { return "head unread " + e.Message; }
    }

    static IEnumerator Wait(double seconds)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < seconds) yield return null;
    }

    static bool Found(string target)
    {
        foreach (TMP_Text t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!string.IsNullOrEmpty(t.text) && t.text.Contains(target)) return true;
        }
        return false;
    }

    static void Look(string when, BeforeJam.VN.VisualNovelStage stage, Image portrait, float since)
    {
        string line = when + " since shake " + since.ToString("0.000") + " offset " + stage.ShakeOffsetX.ToString("0.##");
        if (portrait != null)
        {
            var c = new Vector3[4];
            portrait.rectTransform.GetWorldCorners(c);
            line += " portrait anchoredPosition.x " + portrait.rectTransform.anchoredPosition.x.ToString("0.##")
                + " y " + portrait.rectTransform.anchoredPosition.y.ToString("0.##")
                + " screen left " + c[0].x.ToString("0.##") + " enabled " + portrait.enabled + " alpha " + portrait.color.a.ToString("0.00")
                + " Screen " + Screen.width + "x" + Screen.height;
        }
        Append(line);
    }

    static IEnumerator Snap(string file)
    {
        string path = Folder + file;
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        for (int w = 0; w < 300 && !File.Exists(path); w++) yield return null;
        Append(file + " exists " + File.Exists(path));
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception) Append("log " + type + ": " + condition);
    }

    [UnityTest]
    public IEnumerator Shot()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { File.WriteAllText(Report, Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n"); } catch (Exception) { }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived += OnLog;
        yield return Wait(2);

        DialogueRunner runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        BeforeJam.VN.VisualNovelStage stage = UnityEngine.Object.FindFirstObjectByType<BeforeJam.VN.VisualNovelStage>();
        Append("runner=" + (runner != null) + " stage=" + (stage != null));
        if (runner != null && stage != null)
        {
            const string target = "가족만 아니었어도";
            BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo rectField = typeof(BeforeJam.VN.VisualNovelStage).GetField("shakeRect", hidden);
            Image portrait = typeof(BeforeJam.VN.VisualNovelStage).GetField("portrait", hidden).GetValue(stage) as Image;
            runner.Stop();
            for (int i = 0; i < 300 && runner.IsDialogueRunning; i++) yield return null;
            yield return Wait(0.5);
            runner.StartDialogue("Start");
            yield return Wait(3);
            Look("before", stage, portrait, 0f);
            MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
            bool shaking = false;
            float startedAt = 0f;
            for (int a = 0; a < 45 && !shaking && next != null; a++)
            {
                next.Invoke(runner, null);
                double t = EditorApplication.timeSinceStartup;
                while (EditorApplication.timeSinceStartup - t < 2.5)
                {
                    if ((rectField.GetValue(stage) as RectTransform) != null)
                    {
                        shaking = true;
                        startedAt = Time.time;
                        Append("shake began after advance " + (a + 1) + " on " + (rectField.GetValue(stage) as RectTransform).name);
                        break;
                    }
                    yield return null;
                }
            }
            Append("shaking=" + shaking);
            if (shaking)
            {
                while (Time.time - startedAt < 0.1f) yield return null;
                Look("shot 1", stage, portrait, Time.time - startedAt);
                yield return Snap("떨림_1.png");
                while (Time.time - startedAt < 0.2f) yield return null;
                Look("shot 2", stage, portrait, Time.time - startedAt);
                yield return Snap("떨림_2.png");
                // 떨리는 동안의 자리를 프레임마다 적는다.
                string trace = "trace";
                while (Time.time - startedAt < 0.7f)
                {
                    trace += " " + (Time.time - startedAt).ToString("0.00") + ":" + stage.ShakeOffsetX.ToString("0.##");
                    yield return null;
                }
                Append(trace);
                while (Time.time - startedAt < 1.0f) yield return null;
                yield return Wait(1.5);
                Look("shot end", stage, portrait, Time.time - startedAt);
                Append("line found=" + Found(target));
                yield return Snap("떨림_끝.png");
                for (int w = 0; w < 4; w++) yield return null;
            }
        }
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Append("end");
    }
}
