// order 289 temp check, branch tmenu only, never merged.
// Follows Assets/Editor/Tests/ContinueRun.cs of origin/tcontinue of this repository.
// call: unity-test <worktree> EditMode MenuShots TestName
using System;
using System.Collections;
using System.IO;
using BeforeJam.Core;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MenuShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string OldKey = "menushots.old";
    static string Report => Folder + "가게앞_밤_look.txt";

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

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
        {
            if (m != null && m.IsShown) return m;
        }
        return null;
    }

    static string ScreenRect(RectTransform rect)
    {
        var c = new Vector3[4];
        rect.GetWorldCorners(c);
        // overlay canvas: world corners are screen pixels, origin bottom left
        return "x " + c[0].x.ToString("0") + ".." + c[2].x.ToString("0") + " y " + c[0].y.ToString("0") + ".." + c[2].y.ToString("0")
            + " (from bottom left)";
    }

    static void Look(string when)
    {
        VnMainMenu menu = ShownMenu();
        Append(when + " menu shown=" + (menu != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (menu == null) return;
        Append(when + " CanContinue=" + menu.CanContinue + " Selected=" + menu.Selected);
        foreach (RectTransform r in menu.GetComponentsInChildren<RectTransform>(true))
        {
            string n = r.gameObject.name;
            if (n == "Title" || n == "처음부터" || n == "이어하기" || n == "설정" || n == "Picture" || n == "Left Shade")
            {
                string extra = "";
                Button b = r.GetComponent<Button>();
                if (b != null) extra += " interactable=" + b.interactable;
                Image img = r.GetComponent<Image>();
                if (img != null && n == "Picture") extra += " sprite=" + (img.sprite != null ? img.sprite.name : "none");
                Append(when + " rect " + n + ": " + ScreenRect(r) + extra);
            }
        }
        foreach (TMP_Text t in menu.GetComponentsInChildren<TMP_Text>(true))
        {
            t.ForceMeshUpdate();
            string missing = "";
            if (t.font != null)
            {
                foreach (char ch in t.text)
                {
                    if (ch == ' ') continue;
                    if (!t.font.HasCharacter(ch, true)) missing += ch;
                }
            }
            Bounds tb = t.textBounds;
            Append(when + " text '" + t.text + "' on " + t.transform.parent.name + "/" + t.name + " font=" + (t.font != null ? t.font.name : "none")
                + " size=" + t.fontSize + " color=" + t.color + " bounds(local) " + tb.size.x.ToString("0") + "x" + tb.size.y.ToString("0")
                + " missing='" + missing + "'");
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
    public IEnumerator Shots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if (File.Exists(Report)) File.Delete(Report);
            Append(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            // keep the save value this machine had, clear it for the run, put it back at the end
            SessionState.SetInt(OldKey, PlayerPrefs.GetInt(VnContinue.Key, VnContinue.None));
            VnContinue.Clear();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        yield return Wait(2);

        Look("first");
        yield return Snap("메인화면_밤하늘뒤.png");
        for (int w = 0; w < 4; w++) yield return null;

        // 메뉴는 StartNew 로 넘기고, 무대는 global::BeforeJam.VN.VisualNovelStage 로 찾는다.
        VnMainMenu menu = ShownMenu();
        Append("menu for StartNew " + (menu != null));
        if (menu != null) menu.StartNew();
        global::BeforeJam.VN.VisualNovelStage stage = null;
        string bg = null;
        double until = EditorApplication.timeSinceStartup + 20;
        while (EditorApplication.timeSinceStartup < until)
        {
            stage = UnityEngine.Object.FindFirstObjectByType<global::BeforeJam.VN.VisualNovelStage>();
            if (stage != null)
            {
                var p = typeof(global::BeforeJam.VN.VisualNovelStage).GetProperty("CurrentBackground", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static);
                bg = p != null ? p.GetValue(p.GetGetMethod(true).IsStatic ? null : stage) as string : "no property";
                if (bg == "opening") break;
            }
            yield return null;
        }
        Append("stage " + (stage != null) + " background " + bg);
        yield return Wait(1.5);
        VnSkyLayer sky = stage != null ? stage.GetComponent<VnSkyLayer>() : null;
        Append("sky layer " + (sky != null) + (sky != null ? " shown=" + sky.Shown + " sky=" + (sky.Sky != null && sky.Sky.sprite != null ? sky.Sky.sprite.name : "none") + " amplitude=" + VnSkyLayerSettings.Amplitude : ""));
        yield return Snap("가게앞_밤_1.png");
        yield return Wait(2);
        yield return Snap("가게앞_밤_2.png");
        for (int w = 0; w < 4; w++) yield return null;

        int old = SessionState.GetInt(OldKey, VnContinue.None);
        VnContinue.Clear();
        if (old != VnContinue.None)
        {
            PlayerPrefs.SetInt(VnContinue.Key, old);
            PlayerPrefs.Save();
        }
        Append("save value put back to " + old);
        yield return new ExitPlayMode();
        Append("end");
    }
}
