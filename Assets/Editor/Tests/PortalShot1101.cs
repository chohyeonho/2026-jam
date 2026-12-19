// 차원문 장면 그림 두 장을 찍는다(1101 생산 쪽지). 판정은 하지 않고 그림과 기록만 남긴다.
// 흐름은 SceneShots1040(290_left 의 초안)을 따른다: VNMain.unity 를 열고 플레이 모드에 들어가 장면을 새로 불러 메인화면을 띄우고,
// 메인화면의 Begin(노드)으로 ContinueBeforeBranch 에 들어가 대사를 넘기다가 리본 물음에서 '풀어 준다'를 고른다.
// 그림마다 배경 이름, 흐린 채움이 쓰는 스프라이트, 원형 빛이 켜졌는지, 화면 여러 자리의 픽셀 색을 기록.txt 에 남긴다.
// call: unity-test <worktree> EditMode PortalShot1101 TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.Core;
using BeforeJam.Flow;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

public class PortalShot1101
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\shots_1101\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "기록.txt";
    static string ShotPath(string name) => Folder + name + ".png";

    static readonly List<string> failures = new List<string>();
    static int keptProgress;
    static string keptSpot;

    static void Append(string line)
    {
        try { Directory.CreateDirectory(Folder); File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Append("   CONSOLE " + type + ": " + condition);
    }

    static double Now => EditorApplication.timeSinceStartup;

    static IEnumerator Wait(double seconds)
    {
        double t = Now;
        while (Now - t < seconds) yield return null;
    }

    static IEnumerator WaitFor(Func<bool> done, double max)
    {
        double began = Now;
        while (!done() && Now - began < max) yield return null;
    }

    static DialogueRunner Runner() { return UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); }

    static global::BeforeJam.VN.VisualNovelStage Stage() { return UnityEngine.Object.FindFirstObjectByType<global::BeforeJam.VN.VisualNovelStage>(); }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
            if (m != null && m.IsShown) return m;
        return null;
    }

    static string LineText()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            FieldInfo f = m.GetType().GetField("lineText", Any);
            if (f != null && f.GetValue(m) is TMP_Text text && text != null) return text.text ?? "";
        }
        return "";
    }

    static List<MonoBehaviour> Options()
    {
        var list = new List<MonoBehaviour>();
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "OptionItem" || !m.gameObject.activeInHierarchy) continue;
            list.Add(m);
        }
        list.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        return list;
    }

    static string OptionText(MonoBehaviour option)
    {
        TMP_Text text = option == null ? null : option.GetComponentInChildren<TMP_Text>(true);
        return text == null ? "" : text.text;
    }

    static void Choose(MonoBehaviour option)
    {
        MethodInfo choose = option.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
        if (choose != null) { try { choose.Invoke(option, null); } catch (Exception e) { Append("   선택 예외: " + e.Message); } }
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception e) { Append("   RequestNextLine 예외: " + e.Message); } }
    }

    static string Where()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        return "노드=" + (stage == null ? "(무대 없음)" : stage.CurrentNode) + " 배경=" + (stage == null ? "" : stage.CurrentBackground)
            + " 초상=" + (stage == null ? "" : stage.CurrentPortrait) + " 줄=" + LineText().Replace("\n", "\\n");
    }

    static void SetResolution()
    {
        try
        {
            Type t = Type.GetType("UnityEditor.PlayModeWindow, UnityEditor");
            MethodInfo set = null;
            if (t != null)
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Static | BindingFlags.Public))
                    if (m.Name == "SetCustomRenderingResolution" && m.GetParameters().Length == 3) set = m;
            if (set == null) { Append("   PlayModeWindow.SetCustomRenderingResolution 없음"); return; }
            set.Invoke(null, new object[] { 1920u, 1080u, "PortalShot1101" });
        }
        catch (Exception e) { Append("   해상도 걸기 예외: " + e.GetType().Name + " " + e.Message); }
    }

    // 배경 그림, 흐린 채움, 원형 빛이 지금 어떤지.
    static string Layers()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        if (stage == null) return "(무대 없음)";
        string bg = "";
        FieldInfo bgField = stage.GetType().GetField("background", Any);
        if (bgField != null && bgField.GetValue(stage) is UnityEngine.UI.Image image && image != null && image.sprite != null) bg = image.sprite.name;
        string fill = "(채움 없음)";
        FieldInfo fillField = stage.GetType().GetField("backgroundFill", Any);
        if (fillField != null && fillField.GetValue(stage) is VnBackgroundFill f && f != null)
        {
            FieldInfo built = typeof(VnBackgroundFill).GetField("builtFor", Any);
            Sprite s = built == null ? null : built.GetValue(f) as Sprite;
            fill = "채움 보임=" + f.Shown + " 채움 스프라이트=" + (s == null ? "(없음)" : s.name);
        }
        string glow = stage.PortalGlow == null ? "원형 빛 없음" : "원형 빛 켜짐=" + stage.PortalGlow.isActiveAndEnabled;
        return "배경 스프라이트=" + bg + " | " + fill + " | " + glow;
    }

    static string Pixel(Texture2D tex, string label, int x, int yFromTop)
    {
        x = Mathf.Clamp(x, 0, tex.width - 1);
        int y = Mathf.Clamp(tex.height - 1 - yFromTop, 0, tex.height - 1);
        Color32 c = tex.GetPixel(x, y);
        return label + "(" + x + "," + yFromTop + ")=" + c.r + "," + c.g + "," + c.b;
    }

    static void RecordPixels(string path)
    {
        try
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(path))) { Append("   픽셀: 그림을 못 읽음"); return; }
            int w = tex.width, h = tex.height;
            Append("   그림 크기 " + w + "x" + h);
            Append("   픽셀 " + Pixel(tex, "좌상", 4, 4) + " | " + Pixel(tex, "우상", w - 5, 4) + " | " + Pixel(tex, "좌하", 4, h - 5) + " | " + Pixel(tex, "우하", w - 5, h - 5));
            Append("   픽셀 " + Pixel(tex, "가운데위", w / 2, 40) + " | " + Pixel(tex, "차원문왼옆", w / 2 - Mathf.RoundToInt(w * 0.17f), h / 2)
                + " | " + Pixel(tex, "차원문오른옆", w / 2 + Mathf.RoundToInt(w * 0.17f), h / 2));
            Append("   픽셀 " + Pixel(tex, "왼끝가운데", 30, h / 2) + " | " + Pixel(tex, "그림칸왼끝안", w / 2 - Mathf.RoundToInt(h * 0.8f) + 10, h / 3)
                + " | " + Pixel(tex, "그림칸왼끝밖", w / 2 - Mathf.RoundToInt(h * 0.8f) - 10, h / 3));
            // 양옆 띠와 가운데의 경계 좌우(x 80/110, x 1810/1840), y 300 과 y 700.
            foreach (int y in new[] { 300, 700 })
                Append("   경계 y" + y + " " + Pixel(tex, "왼띠", 80, y) + " | " + Pixel(tex, "왼안", 110, y)
                    + " | " + Pixel(tex, "오른안", 1810, y) + " | " + Pixel(tex, "오른띠", 1840, y));
            UnityEngine.Object.DestroyImmediate(tex);
        }
        catch (Exception e) { Append("   픽셀 예외: " + e.Message); }
    }

    static IEnumerator Take(string name)
    {
        string path = ShotPath(name);
        try { Directory.CreateDirectory(Folder); if (File.Exists(path)) File.Delete(path); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(path);
        for (int w = 0; w < 300 && !File.Exists(path); w++) yield return null;
        yield return Wait(0.5);
        Append(" " + name + ".png 있음=" + File.Exists(path) + " 화면 " + Screen.width + "x" + Screen.height);
        Append("   " + Where());
        Append("   " + Layers());
        if (File.Exists(path)) RecordPixels(path);
        else failures.Add(name + ": 그림 파일이 생기지 않았다");
    }

    // 대사를 넘기다가 done 이 참이 되면 멈춘다. 선택지가 뜨면 '풀어'가 든 것을, 없으면 첫 것을 고른다.
    static IEnumerator WalkUntil(Func<bool> done, int max, bool[] reached)
    {
        for (int i = 0; i < max; i++)
        {
            yield return Wait(0.5);
            if (done()) { reached[0] = true; yield break; }
            List<MonoBehaviour> options = Options();
            if (options.Count > 0)
            {
                MonoBehaviour pick = options[0];
                foreach (MonoBehaviour o in options) if (OptionText(o).Contains("풀어")) { pick = o; break; }
                Append("   선택: " + OptionText(pick));
                Choose(pick);
                yield return Wait(0.8);
                continue;
            }
            Next();
        }
        reached[0] = done();
    }

    [UnityTest]
    [Timeout(600000)]
    public IEnumerator PortalShot1101_PortalGlow()
    {
        failures.Clear();
        Append("");
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " PortalShot1101 차원문 원형 빛");
        keptProgress = PlayerPrefs.GetInt(VnContinue.Key, VnContinue.None);
        keptSpot = PlayerPrefs.GetString(VnChoiceSave.Key, "");
        SetResolution();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;

        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
        VnMainMenu menu = ShownMenu();
        MethodInfo begin = menu == null ? null : menu.GetType().GetMethod("Begin", Any, null, new[] { typeof(string) }, null);
        if (begin != null)
        {
            try { begin.Invoke(menu, new object[] { "ContinueBeforeBranch" }); } catch (Exception e) { Append("   Begin 예외: " + (e.InnerException ?? e).Message); }
        }
        else if (Runner() != null)
        {
            Append("   메인화면 Begin 없음, StartDialogue 로 들어감");
            try { Runner().StartDialogue("ContinueBeforeBranch"); } catch (Exception e) { Append("   StartDialogue 예외: " + e.Message); }
        }
        yield return Wait(1.5);

        var reached = new bool[1];
        yield return WalkUntil(() => LineText().Contains("차원문이 열렸다냥")
            || (Stage() != null && (Stage().CurrentBackground ?? "").Contains("portal") && LineText().Length > 0), 80, reached);
        if (!reached[0]) failures.Add("'차원문이 열렸다냥!' 줄에 닿지 못했다(" + Where() + ")");
        yield return Wait(2.0);
        yield return Take("차원문_대사");

        // 고양이가 선 순간: 초상이 떠 있는 동안 한 줄 넘긴 뒤 찍는다.
        yield return WaitFor(() => Stage() != null && !string.IsNullOrEmpty(Stage().CurrentPortrait), 5);
        Next();
        yield return Wait(2.0);
        yield return Take("차원문_고양이");

        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        PlayerPrefs.SetInt(VnContinue.Key, keptProgress);
        if (string.IsNullOrEmpty(keptSpot)) PlayerPrefs.DeleteKey(VnChoiceSave.Key); else PlayerPrefs.SetString(VnChoiceSave.Key, keptSpot);
        PlayerPrefs.Save();
        foreach (string f in failures) Append("   FAIL " + f);
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }
}
