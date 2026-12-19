// 장면 그림을 찍는다(order 290, 1116). 판정은 하지 않고 그림과 기록만 남긴다. 장면마다 시험 하나라 하나가 실패해도 나머지는 찍힌다.
// 바탕: 290_left 의 초안 SceneShots1058.cs(앞 일꾼이 쓰다 멈춘 것)와 develop 의 PortalShot1101.cs(차원문 장면 찾기, 화면 저장, 배경 칸 기록).
// 흐름: VNMain.unity 를 열고 플레이 모드에 들어가 장면을 새로 불러 메인화면을 띄우고, 대본 노드로 건너뛸 때는 메인화면의 Begin(노드)을 부르고
// (없으면 DialogueRunner.StartDialogue), 대사는 DialogueRunner.RequestNextLine 으로 넘긴다. 화면은 플레이 창의 렌더 해상도를 1920x1080 으로 걸어 본다.
// 그림마다 배경 이름, 배경 칸이 그리는 스프라이트, 가운데 인물 칸의 스프라이트, 화자, 이름표 글, 대사 줄 글, 인물 그림의 바닥 높이를 기록.txt 에 남긴다.
// 시험이 쓰는 PlayerPrefs(vn.progress, vn.choice)는 시작 때 적어 두고 끝에 되돌린다.
// call: unity-test <worktree> EditMode SceneShots1116 TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.Core;
using BeforeJam.Flow;
using BeforeJam.HairyBall;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class SceneShots1116
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\shots_1116\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "기록.txt";
    static string ShotPath(string name) => Folder + name + ".png";

    static readonly List<string> failures = new List<string>();
    static readonly Dictionary<string, float[]> opaqueCache = new Dictionary<string, float[]>();
    static int keptProgress;
    static string keptSpot;
    static InputSettings savedSettings;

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

    static TMP_Text Line()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            FieldInfo f = m.GetType().GetField("lineText", Any);
            if (f != null && f.GetValue(m) is TMP_Text text && text != null) return text;
        }
        return null;
    }

    static string LineText()
    {
        TMP_Text t = Line();
        return t == null ? "" : (t.text ?? "");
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

    static Button FindButton(string label)
    {
        foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            TMP_Text text = b.GetComponentInChildren<TMP_Text>(true);
            if (text != null && text.text.Trim() == label) return b;
        }
        return null;
    }

    static bool EndScreen()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        FieldInfo f = stage == null ? null : stage.GetType().GetField("endScreen", Any);
        return f != null && f.GetValue(stage) is GameObject end && end != null && end.activeInHierarchy;
    }

    static string Where()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        return "노드=" + (stage == null ? "(무대 없음)" : stage.CurrentNode) + " 배경=" + (stage == null ? "" : stage.CurrentBackground)
            + " 초상=" + (stage == null ? "" : stage.CurrentPortrait) + " 줄=" + LineText().Replace("\n", "\\n");
    }

    static Image StageImage(string field)
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        FieldInfo f = stage == null ? null : stage.GetType().GetField(field, Any);
        return f == null ? null : f.GetValue(stage) as Image;
    }

    static string SpriteOf(Image image)
    {
        if (image == null) return "(칸 없음)";
        string name = image.sprite == null ? "(스프라이트 없음)" : image.sprite.name;
        return name + (image.isActiveAndEnabled ? "" : " (꺼짐)") + " 알파=" + image.color.a.ToString("0.00");
    }

    static string NameTag()
    {
        foreach (MonoBehaviour p in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (p == null || p.GetType().GetField("lineText", Any) == null) continue;
            object value = null;
            FieldInfo f = p.GetType().GetField("characterNameText", Any);
            if (f != null) value = f.GetValue(p);
            else
            {
                PropertyInfo prop = p.GetType().GetProperty("characterNameText", Any);
                if (prop != null) { try { value = prop.GetValue(p); } catch (Exception) { } }
            }
            if (value is TMP_Text t && t != null) return "'" + (t.text ?? "") + "'" + (t.gameObject.activeInHierarchy ? "" : " (숨김)");
        }
        return "(이름표 없음)";
    }

    // 화자: 줄마다 화자를 받는 VnSpeakerWatch 의 글 필드와 무대가 지금 세운 인물.
    static string Speaker()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        if (stage == null) return "(무대 없음)";
        string watch = "";
        foreach (MonoBehaviour m in stage.GetComponents<MonoBehaviour>())
        {
            if (m == null || m.GetType().Name != "VnSpeakerWatch") continue;
            foreach (FieldInfo f in m.GetType().GetFields(Any))
                if (f.FieldType == typeof(string)) watch += " " + f.Name + "='" + (f.GetValue(m) as string ?? "") + "'";
        }
        FieldInfo who = stage.GetType().GetField("currentWho", Any);
        return "선 인물='" + (who == null ? "?" : (who.GetValue(stage) as string ?? "")) + "'" + (watch.Length > 0 ? " |" + watch : "");
    }

    static string Fill()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        FieldInfo fillField = stage == null ? null : stage.GetType().GetField("backgroundFill", Any);
        if (fillField != null && fillField.GetValue(stage) is VnBackgroundFill f && f != null)
        {
            FieldInfo built = typeof(VnBackgroundFill).GetField("builtFor", Any);
            Sprite s = built == null ? null : built.GetValue(f) as Sprite;
            return "채움 보임=" + f.Shown + " 채움 스프라이트=" + (s == null ? "(없음)" : s.name);
        }
        return "(채움 없음)";
    }

    // 스프라이트의 불투명한 아래 끝과 위 끝(스프라이트 높이의 몫, 아래에서). 읽지 못하면 null.
    static float[] OpaqueSpan(Sprite s)
    {
        if (s == null) return null;
        if (opaqueCache.TryGetValue(s.name, out float[] kept)) return kept;
        float[] span = null;
        RenderTexture prev = RenderTexture.active;
        RenderTexture rt = null;
        try
        {
            Texture2D tex = s.texture;
            Rect tr = s.textureRect;
            rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            int w = Mathf.Max(1, Mathf.RoundToInt(tr.width)), h = Mathf.Max(1, Mathf.RoundToInt(tr.height));
            var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(tr.x, tr.y, w, h), 0, 0);
            read.Apply();
            Color32[] px = read.GetPixels32();
            int bottom = -1, top = -1;
            for (int y = 0; y < h && bottom < 0; y++)
                for (int x = 0; x < w; x++) if (px[y * w + x].a > 25) { bottom = y; break; }
            for (int y = h - 1; y >= 0 && top < 0; y--)
                for (int x = 0; x < w; x++) if (px[y * w + x].a > 25) { top = y; break; }
            UnityEngine.Object.DestroyImmediate(read);
            if (bottom >= 0) span = new[] { bottom / (float)h, (top + 1) / (float)h };
        }
        catch (Exception e) { Append("   불투명 셈 예외: " + e.Message); }
        finally
        {
            RenderTexture.active = prev;
            if (rt != null) RenderTexture.ReleaseTemporary(rt);
        }
        opaqueCache[s.name] = span;
        return span;
    }

    // 가운데 인물 칸: 화면에서의 칸, 그려진 그림의 칸(비율 지킴을 셈), 그림의 불투명한 아래 끝과 위 끝. 화면 아래에서의 픽셀.
    static string Floor()
    {
        Image img = StageImage("portrait");
        if (img == null || img.sprite == null) return "인물 칸: (그림 없음)";
        try
        {
            RectTransform rt = img.rectTransform;
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Canvas canvas = img.canvas != null ? img.canvas.rootCanvas : null;
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 bl = RectTransformUtility.WorldToScreenPoint(cam, c[0]);
            Vector2 tr = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            Rect r = new Rect(bl, tr - bl);
            Rect d = r;
            Rect sr = img.sprite.rect;
            if (img.preserveAspect && sr.height > 0 && r.height > 0)
            {
                float spriteRatio = sr.width / sr.height, rectRatio = r.width / r.height;
                if (rectRatio > spriteRatio) { float old = d.width; d.width = d.height * spriteRatio; d.x += (old - d.width) * rt.pivot.x; }
                else { float old = d.height; d.height = d.width / spriteRatio; d.y += (old - d.height) * rt.pivot.y; }
            }
            float[] span = OpaqueSpan(img.sprite);
            string opaque = span == null ? " 불투명 끝=(못 셈)"
                : " 불투명 아래 끝=" + (d.y + span[0] * d.height).ToString("0") + " 위 끝=" + (d.y + span[1] * d.height).ToString("0")
                  + " 보이는 키=" + ((span[1] - span[0]) * d.height).ToString("0");
            return "인물 칸(" + img.sprite.name + " " + sr.width + "x" + sr.height + " 비율지킴=" + img.preserveAspect + "): 칸 아래=" + r.y.ToString("0") + " 칸 크기="
                + r.width.ToString("0") + "x" + r.height.ToString("0") + " 그린 그림 아래=" + d.y.ToString("0") + " 그린 크기=" + d.width.ToString("0") + "x"
                + d.height.ToString("0") + " 가로 가운데=" + d.center.x.ToString("0") + opaque + " (화면 아래에서, 화면 " + Screen.width + "x" + Screen.height + ")";
        }
        catch (Exception e) { return "인물 칸 셈 예외: " + e.Message; }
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
            set.Invoke(null, new object[] { 1920u, 1080u, "SceneShots1116" });
        }
        catch (Exception e) { Append("   해상도 걸기 예외: " + e.GetType().Name + " " + e.Message); }
    }

    static IEnumerator Enter(string title)
    {
        failures.Clear();
        Append("");
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " SceneShots1116 " + title);
        keptProgress = PlayerPrefs.GetInt(VnContinue.Key, VnContinue.None);
        keptSpot = PlayerPrefs.GetString(VnChoiceSave.Key, "");
        SetResolution();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        savedSettings = InputSystem.settings;
        if (savedSettings != null)
        {
            InputSettings settings = ScriptableObject.Instantiate(savedSettings);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
        }
        Append("   화면 " + Screen.width + "x" + Screen.height);
    }

    static IEnumerator Leave()
    {
        try { if (savedSettings != null) InputSystem.settings = savedSettings; } catch (Exception) { }
        savedSettings = null;
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        PlayerPrefs.SetInt(VnContinue.Key, keptProgress);
        if (string.IsNullOrEmpty(keptSpot)) PlayerPrefs.DeleteKey(VnChoiceSave.Key); else PlayerPrefs.SetString(VnChoiceSave.Key, keptSpot);
        PlayerPrefs.Save();
        foreach (string f in failures) Append("   FAIL " + f);
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    static IEnumerator Take(string name)
    {
        string path = ShotPath(name);
        try { Directory.CreateDirectory(Folder); if (File.Exists(path)) File.Delete(path); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(path);
        for (int w = 0; w < 300 && !File.Exists(path); w++) yield return null;
        yield return Wait(0.5);
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        Append(" " + name + ".png 있음=" + File.Exists(path) + " 화면 " + Screen.width + "x" + Screen.height);
        Append("   노드=" + (stage == null ? "(무대 없음)" : stage.CurrentNode) + " | 배경 이름=" + (stage == null ? "" : stage.CurrentBackground)
            + " | 배경 칸 스프라이트=" + SpriteOf(StageImage("background")) + " | " + Fill());
        Append("   인물 칸 스프라이트=" + SpriteOf(StageImage("portrait")) + " | 얼굴 칸 스프라이트=" + SpriteOf(StageImage("face"))
            + " | 초상=" + (stage == null ? "" : stage.CurrentPortrait));
        Append("   화자: " + Speaker() + " | 이름표=" + NameTag());
        Append("   대사 줄='" + LineText().Replace("\n", "\\n") + "'");
        Append("   " + Floor());
        if (!File.Exists(path)) failures.Add(name + ": 그림 파일이 생기지 않았다");
    }

    static IEnumerator FreshScene()
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
    }

    static IEnumerator BeginAt(string node)
    {
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        MethodInfo begin = menu == null ? null : menu.GetType().GetMethod("Begin", Any, null, new[] { typeof(string) }, null);
        if (begin != null)
        {
            try { begin.Invoke(menu, new object[] { node }); } catch (Exception e) { Append("   Begin 예외: " + e.GetType().Name + " " + (e.InnerException ?? e).Message); }
        }
        else if (Runner() != null)
        {
            Append("   메인화면 Begin 없음, StartDialogue 로 들어감");
            try { Runner().StartDialogue(node); } catch (Exception e) { Append("   StartDialogue 예외: " + e.Message); }
        }
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Wait(1.0);
        Append("   " + node + " 로 들어감: " + Where());
    }

    static IEnumerator StartNewGame()
    {
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        if (menu == null) { failures.Add("메인화면이 없다"); yield break; }
        menu.StartNew();
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Wait(1.5);
    }

    // 대사를 넘기며 stop 이 참이 될 때까지 걷는다. 미니게임은 성공으로 건너뛰고, 선택지는 prefer 에 맞는 것을, 없으면 첫 것을 고른다.
    static IEnumerator WalkUntil(Func<bool> stop, int maxSteps, bool[] reached, Func<string, bool> prefer = null)
    {
        reached[0] = false;
        for (int step = 0; step < maxSteps; step++)
        {
            if (stop()) { reached[0] = true; yield break; }
            if (PuzzleFlow.IsRunning) { yield return Wait(1.5); PuzzleFlow.Finish(true); yield return Wait(2); continue; }
            List<MonoBehaviour> options = Options();
            if (options.Count > 0)
            {
                yield return Wait(1.0);
                MonoBehaviour pick = options[0];
                if (prefer != null) foreach (MonoBehaviour o in options) if (prefer(OptionText(o))) { pick = o; break; }
                Append("   선택: " + OptionText(pick));
                Choose(pick);
                yield return Wait(0.8);
                continue;
            }
            Next();
            yield return Wait(0.5);
        }
        reached[0] = stop();
    }

    static Func<bool> LineHas(string part) { return () => LineText().Contains(part); }

    static bool Untie(string option) { return option.Contains("풀어 준다") && !option.Contains("않"); }

    static bool KeepTied(string option) { return option.Contains("않"); }

    // 1. 고모부가 말하는 첫 줄. 이름표가 고모부인지.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1116_1_UncleNameTag()
    {
        yield return Enter("1 고모부 이름표");
        yield return StartNewGame();
        var reached = new bool[1];
        yield return WalkUntil(() => LineText().Contains("마침 잘 왔다") || (Stage() != null && Stage().CurrentPortrait.StartsWith("점장") && LineText().Length > 0), 60, reached);
        if (!reached[0]) failures.Add("고모부 첫 줄에 닿지 못했다(" + Where() + ")");
        yield return Wait(2.5);
        yield return Take("고모부이름표");
        yield return Leave();
    }

    // 2. 메인 메뉴에서 저장이 있을 때 '처음부터'를 눌러 예/아니오 창이 뜬 때.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1116_2_ConfirmDim()
    {
        yield return Enter("2 확인창 어둡게");
        VnContinue.Save(VnContinue.MinigameCleared);
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        Button fresh = FindButton("처음부터");
        if (menu == null || fresh == null) failures.Add("메인화면이나 '처음부터' 단추가 없다");
        else
        {
            fresh.onClick.Invoke();
            yield return Wait(1.0);
            Append("   확인창 떠 있음=" + menu.IsConfirmShown);
            if (!menu.IsConfirmShown) failures.Add("확인창이 뜨지 않았다");
        }
        yield return Take("확인창_어둡게");
        if (menu != null && menu.IsConfirmShown) menu.ConfirmNo();
        yield return Leave();
    }

    // 3. 이정 독백 '(털이 엉킬수록 성질이 사나워지고, ...)' 줄이 다 나온 때.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1116_3_CommaLine()
    {
        yield return Enter("3 쉼표 줄");
        yield return StartNewGame();
        var reached = new bool[1];
        yield return WalkUntil(LineHas("털이 엉킬수록"), 80, reached);
        if (!reached[0]) failures.Add("쉼표 줄에 닿지 못했다(" + Where() + ")");
        yield return Wait(4.0);
        TMP_Text t = Line();
        if (t != null) { t.ForceMeshUpdate(); Append("   줄 수 " + t.textInfo.lineCount + " 보이는 글자 " + t.maxVisibleCharacters + "/" + t.textInfo.characterCount); }
        yield return Take("쉼표줄");
        yield return Leave();
    }

    // 안내창 글의 첫 줄 가운데 화면 자리. 못 찾으면 null.
    static Vector2? HelpFirstLine(MinigameHelp help)
    {
        string shown = help.ShownText ?? "";
        string first = shown.Split('\n')[0].Trim();
        TMP_Text found = null;
        foreach (TMP_Text t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            if (t == null || !t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.text)) continue;
            if (t.text == shown || (first.Length > 0 && t.text.Contains(first))) { found = t; break; }
        }
        if (found == null) return null;
        found.ForceMeshUpdate();
        TMP_TextInfo info = found.textInfo;
        if (info.lineCount == 0) return null;
        TMP_LineInfo line = info.lineInfo[0];
        Vector3 a = info.characterInfo[line.firstCharacterIndex].bottomLeft;
        Vector3 b = info.characterInfo[line.lastCharacterIndex].topRight;
        Vector3 world = found.transform.TransformPoint((a + b) * 0.5f);
        Canvas c = found.canvas != null ? found.canvas.rootCanvas : null;
        Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
        return RectTransformUtility.WorldToScreenPoint(cam, world);
    }

    static IEnumerator PutMouse(Mouse mouse, Vector2 at)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
        yield return null;
        yield return null;
    }

    // 4. 털 빗기 미니게임 안내창 세 장. 빗 커서를 안내창 첫 줄 위에 두고 찍는다.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1116_4_HelpPages()
    {
        yield return Enter("4 안내창 세 장");
        yield return BeginAt("Floor1_Battle");
        MinigameHelp help = null;
        yield return WaitFor(() => { help = UnityEngine.Object.FindAnyObjectByType<MinigameHelp>(); return help != null && help.IsShowing; }, 15);
        if (help == null || !help.IsShowing) failures.Add("미니게임 안내창이 뜨지 않았다");
        else
        {
            yield return Wait(1.5);
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            for (int page = 1; page <= 3; page++)
            {
                if (!help.IsShowing) { failures.Add("안내창이 " + (page - 1) + "장에서 닫혔다"); break; }
                Vector2? spot = HelpFirstLine(help);
                Vector2 at = spot ?? new Vector2(Screen.width * 0.5f, Screen.height * 0.25f);
                Append("   " + page + "장 쪽 " + help.Page + " 글: " + (help.ShownText ?? "").Replace("\n", " / ") + " | 마우스 " + at + (spot == null ? " (첫 줄을 못 찾아 아래 가운데)" : ""));
                yield return PutMouse(mouse, at);
                yield return Wait(0.5);
                yield return PutMouse(mouse, at);
                yield return Take("안내창_" + page + "장");
                if (page < 3) { help.Advance(); yield return Wait(0.6); }
            }
        }
        yield return Leave();
    }

    // 5. 선택지 앞에서 메인 메뉴로 나가 이어하기로 들어온 직후.
    [UnityTest]
    [Timeout(900000)]
    public IEnumerator SceneShots1116_5_ContinueBackground()
    {
        yield return Enter("5 이어하기 배경");
        VnContinue.Clear();
        yield return StartNewGame();
        var reached = new bool[1];
        yield return WalkUntil(() => Options().Count > 0, 150, reached);
        if (!reached[0]) { failures.Add("선택지에 닿지 못했다(" + Where() + ")"); yield return Leave(); yield break; }
        Append("   나가기 전: " + Where());
        PauseMenu.SetPaused(true);
        yield return Wait(0.5);
        Button toMenu = FindButton("메인화면");
        if (toMenu == null) { failures.Add("일시정지에 '메인화면' 단추가 없다"); yield return Leave(); yield break; }
        toMenu.onClick.Invoke();
        yield return WaitFor(() => ShownMenu() != null && Runner() != null, 20);
        yield return Wait(1);
        Button cont = FindButton("이어하기");
        if (cont == null || !cont.interactable) { failures.Add("메인화면의 '이어하기'가 없거나 꺼져 있다"); yield return Leave(); yield break; }
        cont.onClick.Invoke();
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Take("이어하기_배경");
        yield return Leave();
    }

    // 6. 리본 물음에서 '풀어 주지 않는다' 길의 우는 두 줄과, 그 앞 평소 얼굴 고양이 줄.
    [UnityTest]
    [Timeout(600000)]
    public IEnumerator SceneShots1116_6_CryingCat()
    {
        yield return Enter("6 우는 고양이");
        yield return BeginAt("ContinueBeforeBranch");
        var reached = new bool[1];
        yield return WalkUntil(LineHas("원래 크기로 돌아갈"), 40, reached, KeepTied);
        if (!reached[0]) failures.Add("평소 고양이 줄 '이 리본만 풀리면 원래 크기로'에 닿지 못했다(" + Where() + ")");
        yield return Wait(2.5);
        yield return Take("우는고양이_앞");
        yield return WalkUntil(LineHas("너무하다냥"), 20, reached, KeepTied);
        if (!reached[0]) failures.Add("'흐, 흐아앙~! 너무하다냥!' 줄에 닿지 못했다(" + Where() + ")");
        yield return Wait(2.5);
        yield return Take("우는고양이_1");
        yield return WalkUntil(LineHas("훌쩍"), 10, reached, KeepTied);
        if (!reached[0]) failures.Add("'훌쩍... 그럼 내일 밤에도' 줄에 닿지 못했다(" + Where() + ")");
        yield return Wait(2.5);
        yield return Take("우는고양이_2");
        yield return Leave();
    }

    // Ending 노드의 세 줄: '...어?', '돌아보니…', 242행 ending giant 바로 앞 마지막 줄 '이야~ 상쾌한 아침이다!'.
    static IEnumerator GiantCatLines(string suffix)
    {
        var reached = new bool[1];
        yield return WalkUntil(LineHas("...어?"), 200, reached, Untie);
        if (!reached[0]) { failures.Add("'...어?' 줄에 닿지 못했다(" + Where() + ")"); yield break; }
        yield return Wait(2.5);
        yield return Take("커진고양이_221" + suffix);
        yield return WalkUntil(LineHas("돌아보니"), 10, reached, Untie);
        if (!reached[0]) failures.Add("'돌아보니' 줄에 닿지 못했다(" + Where() + ")");
        yield return Wait(2.5);
        yield return Take("커진고양이_222" + suffix);
        yield return WalkUntil(LineHas("상쾌한 아침이다"), 60, reached, Untie);
        if (!reached[0]) failures.Add("마지막 줄 '이야~ 상쾌한 아침이다!'에 닿지 못했다(" + Where() + ")");
        yield return Wait(2.5);
        yield return Take("커진고양이_끝" + suffix);
    }

    // 7. 풀어 준다 길의 Ending 노드. 차원문 앞 갈림(ContinueBeforeBranch)에서 '풀어 준다'를 고르고 들어간다.
    [UnityTest]
    [Timeout(900000)]
    public IEnumerator SceneShots1116_7_GiantCat()
    {
        yield return Enter("7 커진 고양이");
        yield return BeginAt("ContinueBeforeBranch");
        yield return GiantCatLines("");
        yield return Leave();
    }

    // 7. 같은 세 줄을 이어하기로 들어와서. 저장은 아침 가게 앞 배경(morning)을 든 Ending 안의 옛 저장점과 '엔딩을 봄' 진행값이다.
    [UnityTest]
    [Timeout(900000)]
    public IEnumerator SceneShots1116_7_GiantCatContinue()
    {
        yield return Enter("7 커진 고양이 이어하기");
        var old = new VnChoicePoint
        {
            node = "Ending",
            atLine = true,
            optionIndex = 0,
            lineCount = 2,
            lineId = "line:vn0720_067",
            background = "morning",
            portraitCurrentWho = "주인공",
            portraitCurrentState = "smile",
            bgm = "-",
        };
        old.portraitWho.Add("주인공");
        old.portraitState.Add("smile");
        PlayerPrefs.SetInt(VnContinue.Key, VnContinue.EndingSeen);
        PlayerPrefs.SetString(VnChoiceSave.Key, JsonUtility.ToJson(old));
        PlayerPrefs.Save();
        Append("   옛 저장: " + PlayerPrefs.GetString(VnChoiceSave.Key, "") + " | 진행값=" + PlayerPrefs.GetInt(VnContinue.Key, 0)
            + " | 저장점으로 읽힘=" + (VnChoiceSave.Load() != null));
        yield return FreshScene();
        Button cont = FindButton("이어하기");
        if (cont == null || !cont.interactable) { failures.Add("메인화면의 '이어하기'가 없거나 꺼져 있다"); yield return Leave(); yield break; }
        cont.onClick.Invoke();
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Wait(1.5);
        Append("   이어하기로 들어옴: " + Where());
        yield return GiantCatLines("_이어하기");
        yield return Leave();
    }

    // 8. 엔딩 끝 자막: 올라오는 도중(5초)과 멈춘 뒤(11초).
    [UnityTest]
    [Timeout(900000)]
    public IEnumerator SceneShots1116_8_EndingCredits()
    {
        yield return Enter("8 엔딩 자막");
        yield return BeginAt("Ending");
        var reached = new bool[1];
        yield return WalkUntil(EndScreen, 200, reached, Untie);
        if (!reached[0]) { failures.Add("엔딩 끝 화면에 닿지 못했다(" + Where() + ")"); yield return Leave(); yield break; }
        double shown = Now;
        Append("   끝 화면 뜸");
        while (Now - shown < 5.0) yield return null;
        yield return Take("엔딩자막_5초");
        while (Now - shown < 11.0) yield return null;
        yield return Take("엔딩자막_멈춤");
        yield return Leave();
    }
}
