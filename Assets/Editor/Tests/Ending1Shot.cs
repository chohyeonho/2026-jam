// order 289 temp check, branch tending1 only, never merged.
// Follows Assets/Editor/Tests/FlowCheckShots.cs (origin/tgameover) of this repository.
// call: unity-test <worktree> EditMode Ending1Shot TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.VN;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class Ending1Shot
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string ProgressKey = "vn.progress";
    static string Shot => Folder + "엔딩1_화면.png";
    static string Report => Folder + "엔딩1_look.txt";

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
        try { VnContinue.Clear(); } catch (Exception) { }
        PlayerPrefs.DeleteKey(ProgressKey);
        PlayerPrefs.Save();
    }

    static GameObject EndScreen()
    {
        VisualNovelStage stage = UnityEngine.Object.FindFirstObjectByType<VisualNovelStage>();
        if (stage == null) return null;
        Transform t = stage.transform.Find("Ending Screen");
        return t != null ? t.gameObject : null;
    }

    static void Call(object o, string method)
    {
        if (o == null) return;
        MethodInfo m = o.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
        if (m != null) { try { m.Invoke(o, null); } catch (Exception) { } }
    }

    [UnityTest]
    public IEnumerator Shoot()
    {
        LogAssert.ignoreFailingMessages = true;
        try { File.Delete(Shot); File.Delete(Report); } catch (Exception) { }
        Append(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        ClearProgress();

        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;

        // main menu, at most 15 s
        VnMainMenu menu = null;
        double start = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - start < 15)
        {
            menu = UnityEngine.Object.FindFirstObjectByType<VnMainMenu>();
            if (menu != null && menu.IsShown) break;
            yield return null;
        }
        Append("menu shown: " + (menu != null && menu.IsShown));

        DialogueRunner runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        VisualNovelStage stage = UnityEngine.Object.FindFirstObjectByType<VisualNovelStage>();
        string how = "menu StartNew with runner.startNode = Ending, lines advanced by RequestNextLine";
        if (runner != null) runner.startNode = "Ending";
        yield return Wait(0.5);
        if (menu != null) menu.StartNew();
        Append("started node: " + (menu != null ? menu.StartedNode : "(no menu)"));

        // advance the lines of the Ending node until the ending screen is built, at most 60 s
        start = EditorApplication.timeSinceStartup;
        while (EndScreen() == null && EditorApplication.timeSinceStartup - start < 60)
        {
            Call(runner, "RequestNextLine");
            yield return Wait(0.3);
        }
        if (EndScreen() == null && stage != null)
        {
            how = "FALLBACK: the node did not reach <<ending main>> in 60 s, so VisualNovelStage.ShowEnding(\"main\") was called directly";
            Call(runner, "Stop");
            yield return Wait(0.5);
            MethodInfo show = stage.GetType().GetMethod("ShowEnding", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (show != null) { try { show.Invoke(stage, new object[] { "main" }); } catch (Exception) { } }
            else how += " (no ShowEnding method found)";
            start = EditorApplication.timeSinceStartup;
            while (EndScreen() == null && EditorApplication.timeSinceStartup - start < 15) yield return null;
        }
        Append("how: " + how);
        yield return Wait(2.5); // fade in

        GameObject screen = EndScreen();
        Append("ending screen: " + (screen != null));
        Append("screen size: " + Screen.width + "x" + Screen.height);
        if (screen != null)
        {
            Transform pic = screen.transform.Find("Picture");
            if (pic != null)
            {
                Image image = pic.GetComponent<Image>();
                Sprite s = image != null ? image.sprite : null;
                Append("picture: " + (s != null ? s.name + " (texture " + s.texture.name + ", " + s.rect.width + "x" + s.rect.height + ", " + AssetDatabase.GetAssetPath(s) + ")" : "(no sprite)"));
                var corners = new Vector3[4];
                ((RectTransform)pic).GetWorldCorners(corners);
                Append("picture rect on screen (pixels, origin bottom left): x " + corners[0].x.ToString("0.#") + ".." + corners[2].x.ToString("0.#")
                    + ", y " + corners[0].y.ToString("0.#") + ".." + corners[2].y.ToString("0.#"));
                Append("picture top at screen top: " + (Mathf.Abs(corners[2].y - Screen.height) < 1f)
                    + ", covers width: " + (corners[0].x <= 0.5f && corners[2].x >= Screen.width - 0.5f)
                    + ", covers height: " + (corners[0].y <= 0.5f && corners[2].y >= Screen.height - 0.5f));
                Append("preserveAspect: " + (image != null && image.preserveAspect) + ", fitter: " + (pic.GetComponent<AspectRatioFitter>() != null));
            }
            else Append("picture: (none)");
            Transform text = screen.transform.Find("Text");
            Append("text written over: " + (text != null ? "yes: " + text.GetComponent<TMPro.TMP_Text>()?.text : "no"));
        }

        ScreenCapture.CaptureScreenshot(Shot);
        start = EditorApplication.timeSinceStartup;
        while (!File.Exists(Shot) && EditorApplication.timeSinceStartup - start < 10) yield return null;
        yield return Wait(0.5);
        Append("shot written: " + File.Exists(Shot));

        yield return new ExitPlayMode();
        ClearProgress();
        Assert.IsTrue(File.Exists(Shot), "no shot");
    }
}
