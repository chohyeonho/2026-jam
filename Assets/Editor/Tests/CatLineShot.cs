// order 289 temp check, branch tcatline only, never merged.
// The way of shooting follows origin/tspark3 (fe8d951) Assets/Editor/Tests/CombSparkShots.cs of this repository.
// call: unity-test <worktree> EditMode CatLineShot TestName
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

public class CatLineShot
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    static string Report => Folder + "고양이대사_look.txt";
    static string ShotPath => Folder + "고양이대사_창.png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static IEnumerator Wait(double seconds)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < seconds) yield return null;
    }

    static void LookTexts(string when)
    {
        foreach (TMP_Text t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (string.IsNullOrEmpty(t.text)) continue;
            string missing = "";
            if (t.font != null)
                foreach (char ch in t.text)
                    if (ch > ' ' && !t.font.HasCharacter(ch, true, true)) missing += ch;
            Append(when + " text " + t.name + ": [" + t.text + "] font " + (t.font != null ? t.font.name : "none") + " visible " + t.maxVisibleCharacters + " alpha " + t.alpha.ToString("0.00") + " missing [" + missing + "]");
        }
    }

    [UnityTest]
    public IEnumerator Shot()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Append("in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name);
        yield return Wait(2);

        DialogueRunner runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        Append("runner=" + (runner != null) + " running=" + (runner != null && runner.IsDialogueRunning) + " Screen " + Screen.width + "x" + Screen.height);
        if (runner != null)
        {
            LookTexts("before");
            runner.Stop();
            for (int i = 0; i < 300 && runner.IsDialogueRunning; i++) yield return null;
            Append("stopped: running=" + runner.IsDialogueRunning);
            yield return Wait(0.5);
            runner.StartDialogue("Floor1_After");
            Append("started Floor1_After");
            yield return Wait(4);
            Append("after 4s: running=" + runner.IsDialogueRunning);
            LookTexts("line");
            if (File.Exists(ShotPath)) File.Delete(ShotPath);
            ScreenCapture.CaptureScreenshot(ShotPath);
            for (int w = 0; w < 300 && !File.Exists(ShotPath); w++) yield return null;
            Append("shot: exists " + File.Exists(ShotPath) + " Screen " + Screen.width + "x" + Screen.height);
            for (int w = 0; w < 4; w++) yield return null;
        }
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
