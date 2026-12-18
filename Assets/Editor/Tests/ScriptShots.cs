// order 289 temp check, branch tscript only, never merged.
// Follows 289_PortalSuckShot.cs.txt (origin/tportal3 of this repository): runs nodes Start and Ending line by line, writes each line and the glyphs its font lacks, and takes three shots.
// call: unity-test <worktree> EditMode ScriptShots TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

public class ScriptShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "대본_돌린줄.txt";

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

    static IEnumerator Snap(string file)
    {
        string path = Folder + file;
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        for (int w = 0; w < 300 && !File.Exists(path); w++) yield return null;
        Append("  shot " + file + " exists " + File.Exists(path));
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

    static string CurrentNode(DialogueRunner runner)
    {
        object d = Get(runner, "Dialogue");
        return Get(d, "CurrentNode") as string;
    }

    static string NodeExists(DialogueRunner runner, string node)
    {
        try
        {
            object d = Get(runner, "Dialogue");
            if (d == null) return "no Dialogue";
            MethodInfo m = d.GetType().GetMethod("NodeExists", new[] { typeof(string) });
            return m == null ? "no NodeExists" : m.Invoke(d, new object[] { node }).ToString();
        }
        catch (Exception e) { return "NodeExists threw " + (e.InnerException ?? e).Message; }
    }

    static MonoBehaviour FindPresenter()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            if (Get(m, "lineText") is TMP_Text) return m;
        }
        return null;
    }

    static List<MonoBehaviour> Options()
    {
        var list = new List<MonoBehaviour>();
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (m != null && m.GetType().Name == "OptionItem") list.Add(m);
        return list.OrderBy(m => m.transform.GetSiblingIndex()).ToList();
    }

    static string Plain(string s) => s == null ? "" : Regex.Replace(s, "<[^>]*>", "");

    static string Missing(TMP_Text label, string text)
    {
        if (label == null || label.font == null) return "font none";
        var miss = new List<string>();
        foreach (char c in text.Distinct())
        {
            if (char.IsWhiteSpace(c)) continue;
            bool has = false;
            try { has = label.font.HasCharacter(c, true, true); } catch (Exception) { }
            if (!has) miss.Add(c + "(U+" + ((int)c).ToString("X4") + ")");
        }
        return miss.Count == 0 ? "" : string.Join(" ", miss);
    }

    static void FontLine(string what, TMP_Text label)
    {
        if (label == null) { Append(what + " label none"); return; }
        TMP_FontAsset f = label.font;
        if (f == null) { Append(what + " font none"); return; }
        string fb = f.fallbackFontAssetTable == null ? "" : string.Join(", ", f.fallbackFontAssetTable.Where(x => x != null).Select(x => x.name + "/" + x.atlasPopulationMode));
        string gfb = TMP_Settings.fallbackFontAssets == null ? "" : string.Join(", ", TMP_Settings.fallbackFontAssets.Where(x => x != null).Select(x => x.name));
        Append(what + " font " + f.name + "/" + f.atlasPopulationMode + " fallbacks [" + fb + "] settings fallbacks [" + gfb + "]");
    }

    static IEnumerator Run(DialogueRunner runner, string node, string endText, string[] targets, string[] files)
    {
        Append("== node " + node + " exists=" + NodeExists(runner, node));
        MethodInfo nextEarly = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        Append("running before stop " + runner.IsDialogueRunning + " node " + CurrentNode(runner));
        for (int s = 0; s < 8 && runner.IsDialogueRunning; s++)
        {
            runner.Stop();
            yield return Wait(0.7);
            if (runner.IsDialogueRunning && nextEarly != null) { try { nextEarly.Invoke(runner, null); } catch (Exception) { } yield return Wait(0.3); }
        }
        Append("running after stop " + runner.IsDialogueRunning);
        yield return Wait(0.5);
        try { runner.StartDialogue(node); }
        catch (Exception e) { Append("StartDialogue threw " + e); yield break; }
        yield return Wait(2);

        MonoBehaviour presenter = FindPresenter();
        TMP_Text lineText = Get(presenter, "lineText") as TMP_Text;
        TMP_Text nameText = Get(presenter, "characterNameText") as TMP_Text;
        Append("presenter " + (presenter == null ? "none" : presenter.GetType().FullName));
        FontLine("line", lineText);
        FontLine("name", nameText);
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        Append("RequestNextLine " + (next != null));
        if (lineText == null || next == null) yield break;

        string prev = "";
        int lines = 0, idle = 0;
        var done = new bool[targets.Length];
        for (int a = 0; a < 140; a++)
        {
            yield return Wait(1.0);
            string cn = CurrentNode(runner);
            if (!runner.IsDialogueRunning) { Append("-- stopped: dialogue not running after " + lines + " lines"); break; }
            if (cn != null && cn != node) { Append("-- left node " + node + " for " + cn + " after " + lines + " lines"); break; }

            List<MonoBehaviour> options = Options();
            if (options.Count > 0)
            {
                Append("  options " + options.Count + ": " + string.Join(" / ", options.Select(o => Plain(o.GetComponentInChildren<TMP_Text>() != null ? o.GetComponentInChildren<TMP_Text>().text : "?"))));
                MonoBehaviour first = options[0];
                MethodInfo pick = first.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
                if (pick != null) { pick.Invoke(first, null); Append("  picked first by InvokeOptionSelected"); }
                else
                {
                    bool ok = ExecuteEvents.Execute(first.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                    Append("  picked first by submit " + ok);
                    if (!ok) { Append("-- no way to pick an option, stopped before the options"); break; }
                }
                yield return Wait(1.5);
                idle = 0;
                continue;
            }

            string text = lineText.gameObject.activeInHierarchy ? Plain(lineText.text) : "";
            string who = nameText != null && nameText.gameObject.activeInHierarchy ? Plain(nameText.text) : "";
            string cur = who + "|" + text;
            if (text.Length > 0 && cur != prev)
            {
                prev = cur;
                idle = 0;
                lines++;
                string miss = Missing(lineText, text);
                string missName = who.Length > 0 ? Missing(nameText, who) : "";
                Append(lines + ". [" + who + "] " + text + (miss.Length > 0 ? "   <<글꼴에 없음: " + miss + ">>" : "") + (missName.Length > 0 ? "   <<이름 글꼴에 없음: " + missName + ">>" : ""));
                for (int t = 0; t < targets.Length; t++)
                {
                    if (done[t] || !text.Contains(targets[t])) continue;
                    done[t] = true;
                    yield return Wait(3.5);
                    Append("  visible " + lineText.maxVisibleCharacters + " of " + lineText.textInfo.characterCount);
                    yield return Snap(files[t]);
                    for (int w = 0; w < 4; w++) yield return null;
                }
                if (endText != null && text.Contains(endText)) { Append("-- reached the last line of " + node + " after " + lines + " lines"); break; }
            }
            else
            {
                idle++;
                if (idle == 25) { Append("-- stuck: no new line for 25 tries after " + lines + " lines"); break; }
            }
            try { next.Invoke(runner, null); } catch (Exception e) { Append("RequestNextLine threw " + (e.InnerException ?? e).Message); }
        }
        for (int t = 0; t < targets.Length; t++) if (!done[t]) Append("  target not seen: " + targets[t]);
        runner.Stop();
        for (int i = 0; i < 300 && runner.IsDialogueRunning; i++) yield return null;
    }

    [UnityTest]
    [Timeout(1200000)]
    public IEnumerator Shot()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("commit " + Head() + " begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Application.logMessageReceived += OnLog;
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        yield return Wait(2);

        DialogueRunner runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        Append("runner=" + (runner != null) + " scene " + SceneManager.GetActiveScene().name);
        if (runner != null)
        {
            yield return Run(runner, "Start", null, new[] { "가족만 아니었어도" }, new[] { "대본_Start_부들부들.png" });
            Application.logMessageReceived -= OnLog;
            yield return new ExitPlayMode();
            yield return Wait(1);
            Application.logMessageReceived += OnLog;
            yield return new EnterPlayMode();
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            yield return Wait(2);
            runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
            Append("second play runner=" + (runner != null));
            if (runner != null)
            yield return Run(runner, "Ending", "상쾌한 아침이다", new[] { "저 인간을 진짜", "무슨 일이" }, new[] { "대본_Ending_부들부들.png", "대본_줄표.png" });
        }
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Append("end " + DateTime.Now.ToString("HH:mm:ss"));
    }
}
