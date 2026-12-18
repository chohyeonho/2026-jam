// temp: 주문 174 확인용 PlayMode 시험. 끝에 지운다.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class Order174PlayCheck
{
    const string Dir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\order174_temp\";
    readonly StringBuilder log = new StringBuilder();
    int problems;

    void Log(string s) { log.AppendLine(s); Debug.Log("[o174] " + s); }

    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies()
        .Select(a => a.GetType(name, false)).FirstOrDefault(t => t != null);

    static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;

    static Component[] All(Scene s, Type t) => s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren(t, true)).ToArray();

    IEnumerator WaitScene(string name)
    {
        for (int i = 0; i < 600 && SceneManager.GetActiveScene().name != name; i++) yield return null;
        Assert.AreEqual(name, SceneManager.GetActiveScene().name, name + "로 넘어가지 않음");
        for (int i = 0; i < 10; i++) yield return null;
    }

    IEnumerator Report(string expectSceneTitleFont)
    {
        var scene = SceneManager.GetActiveScene();
        var texts = All(scene, typeof(TMP_Text)).Cast<TMP_Text>().ToArray();
        var legacy = All(scene, typeof(Text)).Length;
        Log($"[{scene.name}] uGUI Text {legacy}개, TMP {texts.Length}개");
        if (legacy > 0) problems++;
        foreach (var c in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Canvas>(true)).Where(c => c.isRootCanvas))
        {
            var cs = c.GetComponent<CanvasScaler>();
            Log($"  캔버스 {PathOf(c.transform)}: renderMode {c.renderMode}, scaleFactor {c.scaleFactor}, 화면 {Screen.width}x{Screen.height}" + (cs ? $", Scaler {cs.uiScaleMode} 기준 {cs.referenceResolution} match {cs.matchWidthOrHeight}" : ""));
        }
        foreach (var t in texts)
        {
            t.ForceMeshUpdate();
            var info = t.textInfo;
            int missing = 0, fallback = 0;
            var per = new StringBuilder();
            for (int i = 0; i < info.characterCount; i++)
            {
                var ci = info.characterInfo[i];
                if (char.IsWhiteSpace(ci.character)) continue;
                var fname = ci.fontAsset ? ci.fontAsset.name : "없음";
                if (ci.character == 9633 || ci.character == 0 || ci.fontAsset == null) missing++;
                else if (ci.fontAsset != t.font) fallback++;
                per.Append($"{ci.character}<{fname}> ");
            }
            bool hasAll = t.font.HasCharacters(t.text, out var miss, false, true);
            var scale = t.transform.lossyScale.x;
            Log($"  {PathOf(t.transform)} '{t.text}': 부품 {t.GetType().Name}, 글꼴 {t.font.name}, 재질 {t.fontSharedMaterial?.name}, 크기 {t.fontSize}, lossyScale {scale}, 화면 위 크기 {t.fontSize * scale}, 빠진 글자 {missing}, 대체 글꼴로 그린 글자 {fallback}, 글꼴에 없는 글자 {(miss == null ? 0 : miss.Length)}, 정점 {info.meshInfo[0].vertexCount}; {per}");
            bool title = t.name == "SceneTitle" || t.transform.parent?.GetComponent<Button>() != null;
            var want = title ? "NeoDunggeunmo Raster" : "Galmuri11 Raster";
            if (t.font.name != want) { problems++; Log($"    글꼴이 {want}가 아님"); }
            if (missing > 0 || fallback > 0 || !hasAll) problems++;
        }
        yield return new WaitForEndOfFrame();
        try
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            var png = tex.EncodeToPNG();
            File.WriteAllBytes(Dir + $"o174_{scene.name}.png", png);
            Log($"  스크린샷 {Dir}o174_{scene.name}.png ({tex.width}x{tex.height})");
            UnityEngine.Object.Destroy(tex);
        }
        catch (Exception e) { Log("  스크린샷 못 함: " + e.Message); }
    }

    void Click(string next)
    {
        var loaderType = Find("SceneLoader");
        var scene = SceneManager.GetActiveScene();
        var loader = All(scene, loaderType).FirstOrDefault(l =>
        {
            var p = loaderType.GetProperty("NextScene", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return p != null && (string)p.GetValue(l) == next;
        });
        Assert.IsNotNull(loader, $"{scene.name}에 {next}로 가는 SceneLoader 없음");
        var b = loader.GetComponent<Button>();
        int calls = b ? b.onClick.GetPersistentEventCount() : 0;
        Log($"  {PathOf(loader.transform)} 단추 누름(연결 {calls}개)");
        if (calls > 0) b.onClick.Invoke();
        else loaderType.GetMethod("Load").Invoke(loader, null);
    }

    [UnityTest]
    public IEnumerator TitleGameResultWithPixelFonts()
    {
        try
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Title.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return WaitScene("Title");
            Log($"TMP 기본 글꼴: {TMP_Settings.defaultFontAsset?.name}");
            yield return Report("");
            Click("Game");
            yield return WaitScene("Game");
            yield return Report("");
            var ls = Find("LastScore");
            ls.GetMethod("Set", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { 1234 });
            Log("  LastScore.Set(1234)");
            Click("Result");
            yield return WaitScene("Result");
            var score = All(SceneManager.GetActiveScene(), Find("LastScoreText")).FirstOrDefault();
            var st = score ? score.GetComponent<TMP_Text>() : null;
            var val = ls.GetProperty("Value", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            bool ok = st != null && st.text.Contains("1234");
            Log($"[Result] LastScore.Value {val}, 점수 글자 '{st?.text}', 1234 들어감 {ok}");
            if (!ok) problems++;
            yield return Report("");
            Log($"문제 {problems}개");
        }
        finally
        {
            File.WriteAllText(Dir + "verify174.txt", log.ToString(), Encoding.UTF8);
        }
        Assert.AreEqual(0, problems, log.ToString());
    }
}
