// order 289 temp check, branch tstartopt only, never merged.
// Follows Assets/Editor/Tests/FlowCheckShots.cs (origin/tgameover) of this repository.
// call: unity-test <worktree> EditMode StartOptionShots TestName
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
using Yarn.Unity;

public class StartOptionShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    // 고치기 전 커밋에서 돌릴 때는 이 이름만 바꾼다.
    const string Tag = "선택지_초반_전";
    static string Report => Folder + Tag + "_기록.txt";
    static string Shot => Folder + Tag + ".png";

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

    static string CurrentNode()
    {
        return Get(Get(UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(), "Dialogue"), "CurrentNode") as string;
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

    static List<OptionItem> Items()
    {
        var list = new List<OptionItem>();
        foreach (OptionItem i in UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None))
        {
            if (i != null && i.gameObject.activeInHierarchy && Get(i, "_option") != null) list.Add(i);
        }
        list.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        return list;
    }

    static void Advance()
    {
        LineAdvancer a = UnityEngine.Object.FindFirstObjectByType<LineAdvancer>();
        if (a != null) { try { a.RequestNextLine(); } catch (Exception e) { Append("advance: " + e.Message); } }
    }

    [UnityTest]
    public IEnumerator StartOptions()
    {
        LogAssert.ignoreFailingMessages = true;
        try { File.Delete(Report); File.Delete(Shot); } catch (Exception) { }
        Append(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        PlayerPrefs.DeleteKey("vn.progress");
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;

        double t0 = EditorApplication.timeSinceStartup;
        while (ShownMenu() == null && EditorApplication.timeSinceStartup - t0 < 15) yield return null;
        VnMainMenu menu = ShownMenu();
        Append("메인화면: " + (menu != null ? "뜸" : "안 뜸"));
        if (menu != null) menu.StartNew();
        yield return Wait(1.0);

        // 선택지가 뜰 때까지 줄을 넘긴다.
        t0 = EditorApplication.timeSinceStartup;
        string last = null;
        while (Items().Count == 0 && EditorApplication.timeSinceStartup - t0 < 90)
        {
            string now = LineText();
            if (now != last) { last = now; }
            Advance();
            yield return Wait(0.35);
        }
        yield return Wait(1.5);
        List<OptionItem> items = Items();
        Append("노드: " + CurrentNode() + ", 선택지 바로 앞 줄: " + LineText());
        Append("선택지 단추 수: " + items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            OptionItem item = items[i];
            TMP_Text own = Get(item, "text") as TMP_Text;
            object line = Get(Get(item, "_option"), "Line");
            Append("단추 " + (i + 1) + " (" + item.name + ") 화면 글: [" + (own != null ? own.text : "(글 객체 없음)") + "] 글 객체 id " + (own != null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(own).ToString() : "-"));
            Append("  대본 줄 id: " + Get(line, "TextID") + ", 원문: [" + Get(line, "RawText") + "], 이름: [" + Get(line, "CharacterName") + "]");
            foreach (TMP_Text t in item.GetComponentsInChildren<TMP_Text>(true))
                Append("  자식 글 " + t.name + (t.gameObject.activeInHierarchy ? "" : " (꺼짐)") + ": [" + t.text + "]");
        }

        ScreenCapture.CaptureScreenshot(Shot);
        t0 = EditorApplication.timeSinceStartup;
        while (!File.Exists(Shot) && EditorApplication.timeSinceStartup - t0 < 6) yield return null;
        Append("그림: " + (File.Exists(Shot) ? "찍힘" : "안 찍힘"));

        // 둘째 선택지를 고른다.
        if (items.Count >= 2)
        {
            OptionItem second = items[1];
            MethodInfo pick = typeof(OptionItem).GetMethod("InvokeOptionSelected", Any);
            if (pick != null) { pick.Invoke(second, null); Append("둘째 선택지를 골랐다"); }
            else Append("고르는 길(InvokeOptionSelected)이 없다");
        }
        else Append("선택지가 둘이 안 돼 고르지 못했다");

        // 그 뒤의 줄들을 Floor1 까지 적는다.
        t0 = EditorApplication.timeSinceStartup;
        last = LineText();
        int n = 0;
        bool floor1 = false;
        while (EditorApplication.timeSinceStartup - t0 < 60)
        {
            yield return Wait(0.6);
            string now = LineText();
            string node = CurrentNode();
            if (now != last)
            {
                last = now;
                n++;
                Append("고른 뒤 줄 " + n + " (" + node + "): " + now);
            }
            if (node == "Floor1" || (node != null && node.StartsWith("Floor1"))) { floor1 = true; break; }
            Advance();
        }
        Append("Floor1 로 이어짐: " + (floor1 ? "예" : "아니오") + " (마지막 노드 " + CurrentNode() + ")");

        yield return new ExitPlayMode();
        PlayerPrefs.DeleteKey("vn.progress");
        PlayerPrefs.Save();
        Append("끝");
    }
}
