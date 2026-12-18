// 주문 188 확인용 임시 PlayMode 시험. 확인이 끝나면 저장소에서 지운다.
// 기록과 스크린샷: C:\Users\robor\Documents\GitHub\DJ\tmp\order188_temp
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

public class Order188Check
{
    const string Dir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\order188_temp";
    const string ScenePath = "Assets/Scenes/Samples/RasterRenderers.unity";
    readonly List<string> log = new List<string>();
    Texture2D shot;

    [UnityTest]
    public IEnumerator RasterRenderersFontAndSwitch()
    {
        Directory.CreateDirectory(Dir);
        log.Add("Order188Check " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        for (int i = 0; i < 5; i++) yield return null;
        log.Add("screen " + Screen.width + "x" + Screen.height);

        // 1. 글꼴과 빠진 글자
        TMP_Text[] texts = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int missingTotal = 0;
        foreach (TMP_Text t in texts)
        {
            t.ForceMeshUpdate();
            TMP_FontAsset fa = t.font;
            fa.HasCharacters(t.text, out uint[] missing, false, true);
            int notInFont = missing?.Length ?? 0;
            t.ForceMeshUpdate();
            int invisible = 0, substituted = 0;
            TMP_TextInfo ti = t.textInfo;
            for (int c = 0; c < ti.characterCount; c++)
            {
                TMP_CharacterInfo ci = ti.characterInfo[c];
                if (char.IsWhiteSpace(ci.character)) continue;
                if (!ci.isVisible) invisible++;
                if (ci.textElement == null || ci.textElement.unicode != ci.character) substituted++;
            }
            int miss = Math.Max(notInFont, Math.Max(invisible, substituted));
            missingTotal += miss;
            Canvas canvas = t.canvas;
            CanvasScaler scaler = canvas != null ? canvas.GetComponent<CanvasScaler>() : null;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            log.Add("글자 '" + t.name + "' text=\"" + t.text + "\" 글자수 " + ti.characterCount + " font=" + fa.name
                + " size=" + t.fontSize + " pointSize=" + fa.faceInfo.pointSize + " 배율(size/pt)=" + (t.fontSize / fa.faceInfo.pointSize)
                + " canvas=" + (canvas != null ? canvas.renderMode.ToString() : "없음") + " scaleFactor=" + scale
                + " 화면배율=" + (t.fontSize * scale / fa.faceInfo.pointSize)
                + " scaler=" + (scaler != null ? scaler.uiScaleMode + " ref " + scaler.referenceResolution : "없음")
                + " 빠짐: 글꼴에없음 " + notInFont + " 안보임 " + invisible + " 대체 " + substituted
                + " atlas " + fa.atlasTexture.width + "x" + fa.atlasTexture.height + " filter " + fa.atlasTexture.filterMode
                + " renderMode " + fa.atlasRenderMode + " shader " + t.fontSharedMaterial.shader.name
                + (notInFont > 0 ? " 없는 글자 " + string.Join(",", missing.Select(u => ((char)u).ToString())) : ""));
        }
        log.Add("빠진 글자 합계 " + missingTotal);
        log.Add("TMP 기본 글꼴 " + (TMP_Settings.defaultFontAsset != null ? TMP_Settings.defaultFontAsset.name : "없음"));
        TMP_Text main = texts.Where(t => t.isActiveAndEnabled).OrderByDescending(t => t.text.Length).FirstOrDefault();
        Assert.IsNotNull(main, "켜진 TMP 글자가 없다");
        RectInt rect = ScreenRect(main);
        log.Add("글자 화면 칸 " + rect);

        // 2. 전환
        MonoBehaviour sw = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "RasterRendererSwitch");
        Type st = sw.GetType();
        MethodInfo showNumber = st.GetMethod("ShowNumber");
        Type ft = st.Assembly.GetType("Core.RasterCellsRendererFeature");
        IEnumerable loaded = (IEnumerable)ft.GetProperty("Loaded").GetValue(null);
        Func<string> state = () => string.Join("; ", loaded.Cast<object>().Select(f => ((UnityEngine.Object)f).name
            + " active=" + ft.GetProperty("isActive").GetValue(f) + " mode=" + ft.GetProperty("Mode").GetValue(f)));
        log.Add("시작 상태 " + state());

        showNumber.Invoke(sw, new object[] { 0 });
        main.enabled = false;
        yield return Frames(2);
        yield return Capture("00_none_no_text");
        Texture2D bg = shot;
        main.enabled = true;
        yield return Frames(2);
        yield return Capture("01_none");
        Texture2D none = shot;
        var white = new List<int>();
        int blend = 0, empty = 0;
        for (int y = rect.yMin; y < rect.yMax; y++)
            for (int x = rect.xMin; x < rect.xMax; x++)
            {
                Color32 c = none.GetPixel(x, y), b = bg.GetPixel(x, y);
                if (c.r == 255 && c.g == 255 && c.b == 255) white.Add(y * none.width + x);
                else if (Near(c, b, 0)) empty++;
                else blend++;
            }
        log.Add("흐림 판정(None): 글자 흰 화소 " + white.Count + ", 바탕 그대로 " + empty + ", 섞인 화소(흐림) " + blend);

        string[] names = { "", "dither", "pixel", "clay_ascii" };
        for (int n = 1; n <= 3; n++)
        {
            showNumber.Invoke(sw, new object[] { n });
            yield return Frames(2);
            yield return Capture("0" + (n + 1) + "_" + names[n]);
            int stay = white.Count(i => { Color32 c = shot.GetPixel(i % shot.width, i / shot.width); return c.r == 255 && c.g == 255 && c.b == 255; });
            log.Add("렌더러 " + names[n] + ": 화면 바뀐 비율 " + Changed(none, shot).ToString("P1") + ", 글자 흰 화소 남음 " + stay + "/" + white.Count + " | " + state());
        }

        // 3. 428f: 껐다 켜기
        showNumber.Invoke(sw, new object[] { 2 });
        yield return Frames(2);
        yield return Capture("05_pixel_before_off");
        Texture2D before = shot;
        sw.enabled = false;
        yield return Capture("06_switch_off");
        log.Add("끈 뒤 첫 프레임: None과 다른 비율 " + Changed(none, shot).ToString("P1") + " | " + state());
        yield return Frames(2);
        sw.enabled = true;
        showNumber.Invoke(sw, new object[] { 2 });
        yield return Capture("07_switch_on_first_frame");
        log.Add("다시 켠 첫 프레임: 끄기 전 pixel과 다른 비율 " + Changed(before, shot).ToString("P1") + ", None과 다른 비율 " + Changed(none, shot).ToString("P1") + " | " + state());
        yield return Frames(2);
        yield return Capture("08_switch_on_later");
        log.Add("다시 켠 뒤 2프레임: 끄기 전 pixel과 다른 비율 " + Changed(before, shot).ToString("P1"));
        showNumber.Invoke(sw, new object[] { 0 });
        yield return null;
        log.Add("끝 상태 " + state());

        File.WriteAllLines(Path.Combine(Dir, "check_log.txt"), log);
        Debug.Log(string.Join("\n", log));
        Assert.AreEqual(0, missingTotal, "빠진 글자가 있다");
    }

    static IEnumerator Frames(int n)
    {
        for (int i = 0; i < n; i++) yield return null;
    }

    IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();
        shot = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), shot.EncodeToPNG());
    }

    static bool Near(Color32 a, Color32 b, int d) =>
        Math.Abs(a.r - b.r) <= d && Math.Abs(a.g - b.g) <= d && Math.Abs(a.b - b.b) <= d;

    static float Changed(Texture2D a, Texture2D b)
    {
        Color32[] pa = a.GetPixels32(), pb = b.GetPixels32();
        int n = Math.Min(pa.Length, pb.Length), diff = 0;
        for (int i = 0; i < n; i++) if (!Near(pa[i], pb[i], 8)) diff++;
        return n == 0 ? 0f : (float)diff / n;
    }

    // Overlay 캔버스의 글자는 월드 좌표가 화면 화소다.
    static RectInt ScreenRect(TMP_Text t)
    {
        Bounds b = t.textBounds;
        Vector3 min = t.rectTransform.TransformPoint(b.min), max = t.rectTransform.TransformPoint(b.max);
        int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(min.x, max.x)) - 2, 0, Screen.width - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(min.y, max.y)) - 2, 0, Screen.height - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(min.x, max.x)) + 2, x0 + 1, Screen.width);
        int y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(min.y, max.y)) + 2, y0 + 1, Screen.height);
        return new RectInt(x0, y0, x1 - x0, y1 - y0);
    }
}
