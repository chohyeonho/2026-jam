// order 289 temp, branch twrap only, never merged.
// Follows Assets/Editor/Tests/ManagerShots.cs (origin/tmgrshot) of this repository.
// call: unity-test <worktree> EditMode WrapShots TestName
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
using UnityEngine.TestTools;
using Yarn.Unity;

public class WrapShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const string Long = "그 고양이 녀석이 어젯밤에 백화점 일층부터 삼층까지 온 매장을 돌아다니면서 진열해 둔 장난감을 하나도 남김없이 죄다 바닥에 떨어뜨려 놓았더구나.";
    static string Report => Folder + "대사줄바꿈_look.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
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
            FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
            if (f != null) return f.GetValue(o);
            t = t.BaseType;
        }
        return null;
    }

    static DialogueRunner Runner() { return UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); }

    static TMP_Text Line()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            if (Get(m, "lineText") is TMP_Text text) return text;
        }
        return null;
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

    static void SetModern(bool on)
    {
        FieldInfo f = typeof(TMP_Settings).GetField("m_UseModernHangulLineBreakingRules", Any);
        if (f != null) f.SetValue(TMP_Settings.instance, on);
        else Append("no field m_UseModernHangulLineBreakingRules");
    }

    static bool Modern()
    {
        FieldInfo f = typeof(TMP_Settings).GetField("m_UseModernHangulLineBreakingRules", Any);
        return f != null && (bool)f.GetValue(TMP_Settings.instance);
    }

    static string Lines(TMP_Text text)
    {
        text.ForceMeshUpdate();
        TMP_TextInfo info = text.textInfo;
        string s = "lines=" + info.lineCount + " chars=" + info.characterCount + " visible=" + text.maxVisibleCharacters
            + " width=" + text.rectTransform.rect.width.ToString("0") + " modern=" + Modern()
            + " wrapComponent=" + (text.GetComponent<DialogueSentenceWrap>() != null && text.GetComponent<DialogueSentenceWrap>().enabled);
        for (int i = 0; i < info.lineCount; i++)
        {
            TMP_LineInfo line = info.lineInfo[i];
            string part = "";
            for (int c = line.firstCharacterIndex; c <= line.lastCharacterIndex && c < info.characterCount; c++)
            {
                char ch = info.characterInfo[c].character;
                part += ch == '\n' ? "" : ch.ToString();
            }
            s += "\n      line " + (i + 1) + ": [" + part + "]";
        }
        return s;
    }

    static IEnumerator Shot(string file, TMP_Text text)
    {
        yield return Wait(0.5);
        Append(file + ": text=" + text.text.Replace("\n", "\\n"));
        Append("   " + Lines(text));
        string shot = Folder + file;
        try { if (File.Exists(shot)) File.Delete(shot); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(shot);
        for (int w = 0; w < 300 && !File.Exists(shot); w++) yield return null;
        yield return Wait(0.3);
        Append("   shot " + file + " exists " + File.Exists(shot));
    }

    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SentenceWrap()
    {
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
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

        TMP_Text text = null;
        bool found = false;
        double began = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - began < 150)
        {
            text = Line();
            if (text != null && text.text.Contains("마침 잘 왔다")) { found = true; break; }
            Next();
            yield return Wait(0.6);
        }
        Append("found manager line: " + found + (text != null ? " last=" + text.text.Replace("\n", "\\n") : " (no line text)"));

        bool modernWas = Modern();
        Append("TMP Settings modern hangul rule as loaded: " + modernWas);
        if (found)
        {
            // after: the code of this branch as it runs. Wait for the typewriter to end.
            // Halfway through the typewriter: the lines must already be those of the finished text.
            Append("while typing: " + Lines(text).Replace("\n", " "));
            yield return WaitFor(() => text.maxVisibleCharacters >= text.textInfo.characterCount, 8);
            yield return Shot("대사줄바꿈_뒤.png", text);
            string wrapped = text.text;

            // before: the same line as origin/develop draws it: no sentence wrap, the modern hangul rule off.
            DialogueSentenceWrap wrap = text.GetComponent<DialogueSentenceWrap>();
            if (wrap != null) wrap.enabled = false;
            SetModern(false);
            text.text = wrapped.Replace('\n', ' ');
            text.maxVisibleCharacters = 99999;
            text.ForceMeshUpdate();
            yield return Shot("대사줄바꿈_앞.png", text);

            // long: one sentence longer than a line, put into the line text directly (not from the script).
            SetModern(true);
            if (wrap != null) wrap.enabled = true;
            text.text = Long;
            text.maxVisibleCharacters = 99999;
            text.ForceMeshUpdate();
            yield return Shot("대사줄바꿈_긴문장.png", text);
        }
        SetModern(modernWas);
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Assert.IsTrue(found, "manager line not found");
    }
}
