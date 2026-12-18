// order 289 temp, branch tmgrshot only, never merged.
// Follows Assets/Editor/Tests/FlowCheckShots.cs (origin/tflow2) of this repository.
// call: unity-test <worktree> EditMode ManagerShots TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class ManagerShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "초상네모_점장_look.txt";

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

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            Append("LOG " + type + ": " + condition);
    }

    static IEnumerator Wait(double seconds)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < seconds) yield return null;
    }

    static IEnumerator WaitFor(Func<bool> done, double max)
    {
        double began = EditorApplication.timeSinceStartup;
        while (!done() && EditorApplication.timeSinceStartup - began < max) yield return null;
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

    static DialogueRunner Runner() { return UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); }
    // FindFirstObjectByType<VisualNovelStage>() found none in the earlier flow check (stage=False), so the stage is found by its type's name.
    static MonoBehaviour Stage()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m != null && m.GetType().Name == "VisualNovelStage") return m;
        }
        return null;
    }

    static string LineText()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            if (Get(m, "lineText") is TMP_Text text)
            {
                string who = (Get(m, "characterNameText") as TMP_Text)?.text;
                return (string.IsNullOrEmpty(who) ? "" : who + ": ") + text.text;
            }
        }
        return "(no line presenter)";
    }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
        {
            if (m != null && m.IsShown) return m;
        }
        return null;
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "OptionItem" || !m.gameObject.activeInHierarchy) continue;
            MethodInfo pick = m.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
            if (pick != null) { try { pick.Invoke(m, null); } catch (Exception) { } }
            return;
        }
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception) { } }
    }

    static string PortraitInfo()
    {
        Image p = Get(Stage(), "portrait") as Image;
        if (p == null) return "(no portrait image)";
        var c = new Vector3[4];
        p.rectTransform.GetWorldCorners(c);
        return "sprite=" + (p.sprite != null ? p.sprite.name + " " + p.sprite.rect.width + "x" + p.sprite.rect.height : "(none)")
            + " enabled=" + p.enabled + " alpha=" + p.color.a.ToString("0.00") + " preserveAspect=" + p.preserveAspect
            + " rect(px) x " + c[0].x.ToString("0") + ".." + c[2].x.ToString("0") + " y " + c[0].y.ToString("0") + ".." + c[2].y.ToString("0")
            + " screen=" + Screen.width + "x" + Screen.height;
    }

    static IEnumerator Shot(string file)
    {
        string shot = Folder + file;
        try { if (File.Exists(shot)) File.Delete(shot); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(shot);
        for (int w = 0; w < 300 && !File.Exists(shot); w++) yield return null;
        yield return Wait(0.3);
        Append("   shot " + file + " exists " + File.Exists(shot));
    }

    // Four shots, each at half size, in one picture.
    static void Sheet(string[] files)
    {
        try
        {
            int cw = 0, ch = 0;
            Color32[] sheet = null;
            for (int i = 0; i < files.Length; i++)
            {
                if (!File.Exists(Folder + files[i])) continue;
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                t.LoadImage(File.ReadAllBytes(Folder + files[i]));
                Color32[] px = t.GetPixels32();
                if (sheet == null)
                {
                    cw = t.width / 2; ch = t.height / 2;
                    sheet = new Color32[cw * 2 * ch * 2];
                }
                int ox = (i % 2) * cw, oy = (1 - i / 2) * ch;
                for (int y = 0; y < ch && y * 2 < t.height; y++)
                    for (int x = 0; x < cw && x * 2 < t.width; x++)
                        sheet[(oy + y) * cw * 2 + ox + x] = px[y * 2 * t.width + x * 2];
                UnityEngine.Object.DestroyImmediate(t);
            }
            if (sheet == null) return;
            var s = new Texture2D(cw * 2, ch * 2, TextureFormat.RGBA32, false);
            s.SetPixels32(sheet);
            s.Apply();
            File.WriteAllBytes(Folder + "초상네모_점장_모아보기.png", s.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(s);
            Append("sheet 점장_모아보기.png: top left " + files[0] + ", top right " + files[1] + ", bottom left " + files[2] + ", bottom right " + files[3]);
        }
        catch (Exception e) { Append("sheet failed: " + e.Message); }
    }

    [UnityTest]
    [Timeout(600000)]
    public IEnumerator ManagerFaces()
    {
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);

        VnMainMenu menu = ShownMenu();
        if (Runner() == null || menu == null)
        {
            Append("STOP: no runner or no main menu");
            Application.logMessageReceived -= OnLog;
            yield return new ExitPlayMode();
            Assert.Fail("no runner or no main menu");
        }
        menu.StartNew();
        yield return Wait(3);

        var want = new Dictionary<string, string>
        {
            { "점장 normal", "초상네모_점장_평상시.png" },
            { "점장 smirk", "초상네모_점장_썩소.png" },
            { "점장 sad", "초상네모_점장_시무룩.png" },
        };
        var done = new HashSet<string>();
        bool heroShot = false;
        double began = EditorApplication.timeSinceStartup;
        while (done.Count < want.Count && EditorApplication.timeSinceStartup - began < 150)
        {
            yield return Wait(0.5);
            string cur = Get(Stage(), "CurrentPortrait") as string ?? "";
            string file = null;
            if (want.ContainsKey(cur) && !done.Contains(cur)) file = want[cur];
            else if (!heroShot && cur.StartsWith("주인공")) file = "초상네모_주인공.png";
            if (file != null)
            {
                yield return Wait(2.0);
                Append("portrait '" + cur + "' line: " + LineText());
                Append("   " + PortraitInfo());
                yield return Shot(file);
                if (want.ContainsKey(cur)) done.Add(cur); else heroShot = true;
            }
            Next();
        }
        Append("shot " + done.Count + " of " + want.Count + " manager faces, hero shot " + heroShot
            + ", seconds " + (EditorApplication.timeSinceStartup - began).ToString("0.0"));
        Sheet(new[] { "초상네모_점장_평상시.png", "초상네모_점장_썩소.png", "초상네모_점장_시무룩.png", "초상네모_주인공.png" });

        Application.logMessageReceived -= OnLog;
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        yield return new ExitPlayMode();
        Assert.AreEqual(want.Count, done.Count, "not every manager face was shot");
    }
}
