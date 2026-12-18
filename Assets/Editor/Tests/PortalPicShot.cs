// order 289 temp check, branch tportalpic only, never merged.
// The way of shooting follows origin/tcatline (1d01941) Assets/Editor/Tests/CatLineShot.cs of this repository.
// call: unity-test <worktree> EditMode PortalPicShot TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class PortalPicShot
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    static string Report => Folder + "차원문그림_look.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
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
            string missing = "";
            if (t.font != null)
                foreach (char ch in t.text)
                    if (ch > ' ' && !t.font.HasCharacter(ch, true, true)) missing += ch;
            Append(when + " text " + t.name + ": [" + t.text + "] font " + (t.font != null ? t.font.name : "none") + " visible " + t.maxVisibleCharacters + " alpha " + t.alpha.ToString("0.00") + " missing [" + missing + "]");
        }
        return found;
    }

    static void LookBackground(string when)
    {
        foreach (Image i in UnityEngine.Object.FindObjectsByType<Image>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (i.sprite == null || !(i.sprite.name.StartsWith("Bg_") )) continue;
            Rect r = i.rectTransform.rect;
            Append(when + " image " + i.name + " sprite " + i.sprite.name + " rect " + r.width.ToString("0") + "x" + r.height.ToString("0") + " parent " + ((RectTransform)i.transform.parent).rect.size);
        }
    }

    static IEnumerator Shoot(DialogueRunner runner, string node, string target, string file, double firstWait, int maxAdvance)
    {
        string path = Folder + file;
        runner.Stop();
        for (int i = 0; i < 300 && runner.IsDialogueRunning; i++) yield return null;
        yield return Wait(0.5);
        runner.StartDialogue(node);
        Append("started " + node);
        yield return Wait(firstWait);
        bool found = LookTexts(node + " first", target);
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        Append(node + " RequestNextLine found=" + (next != null));
        for (int a = 0; a < maxAdvance && !found && next != null; a++)
        {
            next.Invoke(runner, null);
            yield return Wait(2.5);
            found = LookTexts(node + " advance " + (a + 1), target);
        }
        Append(node + " target [" + target + "] found=" + found + " running=" + runner.IsDialogueRunning);
        if (!found && maxAdvance > 0) { Append(node + " skipped: no shot"); yield break; }
        yield return Wait(2);
        LookTexts(node + " line", target);
        LookBackground(node);
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        for (int w = 0; w < 300 && !File.Exists(path); w++) yield return null;
        Append(node + " shot: exists " + File.Exists(path) + " Screen " + Screen.width + "x" + Screen.height);
        for (int w = 0; w < 4; w++) yield return null;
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
        Append("runner=" + (runner != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (runner != null)
        {
            yield return Shoot(runner, "Floor1_After", "차원문이 열렸다냥", "차원문그림_대사.png", 4, 0);
            yield return Shoot(runner, "Floor1", "털이 엉켜서", "고양이대사_Floor1.png", 7, 8);
            yield return Shoot(runner, "Floor2", "빗질은 살살", "고양이대사_Floor2.png", 7, 8);
        }
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
