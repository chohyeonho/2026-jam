// order 290 temp check, branch tshadow only, never merged.
// Follows Assets/Editor/Tests/FlowCheckShots.cs (origin/tstaging cd44493) and the PortalSuckShot of order 289 of this repository.
// call: unity-test <worktree> EditMode ShadowDimShot TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class ShadowDimShot
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "초상_그림자_기록.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static IEnumerator Wait(double seconds)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < seconds) yield return null;
    }

    static bool LineHas(string target)
    {
        foreach (TMP_Text t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (!string.IsNullOrEmpty(t.text) && t.text.Contains(target)) return true;
        return false;
    }

    static void LookState(string when)
    {
        var stage = UnityEngine.Object.FindFirstObjectByType<BeforeJam.VN.VisualNovelStage>();
        var backdrop = UnityEngine.Object.FindFirstObjectByType<BeforeJam.VN.VnPortraitBackdrop>();
        Append(when + " stage=" + (stage != null) + " background=" + (stage != null ? stage.CurrentBackground : "")
            + " portrait=" + (stage != null ? stage.CurrentPortrait : "") + " backdrop=" + (backdrop != null)
            + " dim=" + (backdrop != null ? backdrop.Dim.ToString("0.00") : "-"));
        foreach (Image i in UnityEngine.Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!i.name.StartsWith("Portrait Shadow") && !i.name.StartsWith("Background ") && !i.name.StartsWith("Speaker ")) continue;
            Append(when + " " + i.name + " enabled=" + i.enabled + " active=" + i.gameObject.activeInHierarchy + " color=" + i.color
                + " sprite=" + (i.sprite != null ? i.sprite.name : "none") + " pos=" + i.rectTransform.anchoredPosition + " scale=" + i.rectTransform.localScale);
        }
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
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        yield return Wait(2);

        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "VnMainMenu") continue;
            MethodInfo start = m.GetType().GetMethod("StartNew", Any, null, Type.EmptyTypes, null);
            Append("main menu StartNew=" + (start != null));
            if (start != null) start.Invoke(m, null);
        }
        yield return Wait(2);

        DialogueRunner runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        Append("runner=" + (runner != null));
        if (runner != null)
        {
            const string target = "여긴 어디지";
            runner.Stop();
            for (int i = 0; i < 300 && runner.IsDialogueRunning; i++) yield return null;
            yield return Wait(0.5);
            runner.StartDialogue("Floor1");
            yield return Wait(3);
            var stage = UnityEngine.Object.FindFirstObjectByType<BeforeJam.VN.VisualNovelStage>();
            MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
            bool leeDone = false, catDone = false;
            for (int a = 0; a < 40 && !(leeDone && catDone) && runner.IsDialogueRunning; a++)
            {
                string who = stage != null ? stage.CurrentPortrait : "";
                if (!leeDone && LineHas(target))
                {
                    yield return Wait(1.5);
                    LookState("lee");
                    yield return Snap("초상_그림자2_이정.png");
                    leeDone = true;
                }
                else if (!catDone && who.StartsWith("고양이"))
                {
                    yield return Wait(1.5);
                    LookState("cat");
                    yield return Snap("초상_그림자2_고양이.png");
                    catDone = true;
                }
                if (next == null) break;
                next.Invoke(runner, null);
                yield return Wait(2.5);
            }
            Append("lee=" + leeDone + " cat=" + catDone);
            for (int w = 0; w < 4; w++) yield return null;
        }
        yield return new ExitPlayMode();
        Append("end");
    }
}
