// order 290 temp check, branch ttimebar only, never merged.
// The way of shooting follows origin/tmpop Assets/Editor/Tests/MeteorFinalShots.cs (commit a518118) of this repository.
// It sets the time left by hand (PlayerHealth.Step with its Update turned off) and shoots the TIME bar green, yellow, red,
// and red while the last-10-seconds blink is at its reddest; then crops the bar from each shot, 4x, into one picture.
// call: unity-test <worktree> EditMode TimeBarShots TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class TimeBarShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const int Zoom = 4;

    static string Report => Folder + "시간막대_look.txt";
    static string Shot(string name) => Folder + "시간막대_" + name + ".png";
    static int errors;

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        errors++;
        if (errors <= 20) Append(type + ": " + condition);
    }

    static string Commit()
    {
        try
        {
            var info = new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short HEAD")
            {
                WorkingDirectory = Path.GetDirectoryName(Application.dataPath),
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using (var p = System.Diagnostics.Process.Start(info))
            {
                string text = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(5000);
                return text;
            }
        }
        catch (Exception e) { return "? (" + e.Message + ")"; }
    }

    static IEnumerator NextFrame()
    {
        int frame = Time.frameCount;
        double from = EditorApplication.timeSinceStartup;
        do { yield return null; } while (Time.frameCount == frame && EditorApplication.timeSinceStartup - from < 2);
    }

    static IEnumerator Take(string name, string what)
    {
        if (File.Exists(Shot(name))) File.Delete(Shot(name));
        ScreenCapture.CaptureScreenshot(Shot(name));
        Append("shot " + name + " asked at frame " + Time.frameCount + " | " + what);
        for (int w = 0; w < 300 && !File.Exists(Shot(name)); w++) yield return null;
        for (int w = 0; w < 5; w++) yield return null;
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " Screen " + Screen.width + "x" + Screen.height);
    }

    // the bar's rectangle in the shot's pixels (bottom-left origin, as Texture2D)
    static RectInt BarPixels(RectTransform rt, int texW, int texH)
    {
        Canvas canvas = rt.GetComponentInParent<Canvas>();
        Camera cam = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
        var c = new Vector3[4];
        rt.GetWorldCorners(c);
        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]);
        Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
        float sx = texW / (float)Mathf.Max(1, Screen.width);
        float sy = texH / (float)Mathf.Max(1, Screen.height);
        int x0 = Mathf.Clamp(Mathf.FloorToInt(a.x * sx), 0, texW - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(a.y * sy), 0, texH - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt(b.x * sx), x0 + 1, texW);
        int y1 = Mathf.Clamp(Mathf.CeilToInt(b.y * sy), y0 + 1, texH);
        return new RectInt(x0, y0, x1 - x0, y1 - y0);
    }

    // a point of the bar picture (1200x227, from its top-left) in the shot
    static Color At(Texture2D tex, RectInt bar, float px, float pyFromTop)
    {
        int x = Mathf.Clamp(bar.x + Mathf.RoundToInt(px / 1200f * bar.width), 0, tex.width - 1);
        int y = Mathf.Clamp(bar.y + Mathf.RoundToInt((1f - pyFromTop / 227f) * bar.height), 0, tex.height - 1);
        return tex.GetPixel(x, y);
    }

    static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

    static Texture2D Load(string path)
    {
        if (!File.Exists(path)) return null;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        return tex.LoadImage(File.ReadAllBytes(path)) ? tex : null;
    }

    static void Measure(string name, RectTransform barRect, float fillAmount)
    {
        Texture2D tex = Load(Shot(name));
        if (tex == null) { Append(name + ": no picture to measure"); return; }
        RectInt bar = BarPixels(barRect, tex.width, tex.height);
        Append(name + ": picture " + tex.width + "x" + tex.height + ", bar at x " + bar.x + " y(from bottom) " + bar.y + " size " + bar.width + "x" + bar.height);
        Append(name + ": fill body (600,140) " + Hex(At(tex, bar, 600, 140)) + ", fill body (420,150) " + Hex(At(tex, bar, 420, 150))
            + ", top line (700,92) " + Hex(At(tex, bar, 700, 92)) + ", empty groove (1100,115) " + Hex(At(tex, bar, 1100, 115))
            + ", number box middle (1020,185) " + Hex(At(tex, bar, 1020, 185)));
        // the fill's right end on the row 120 from the top: the last bar pixel brighter than the dark groove
        int lastBright = -1;
        for (int px = 200; px < 1200; px++)
        {
            Color c = At(tex, bar, px, 120);
            if (Mathf.Max(c.r, Mathf.Max(c.g, c.b)) > 0.55f) lastBright = px;
        }
        Append(name + ": fill right end on row 120 at picture x " + lastBright + " of 1200 (fillAmount " + fillAmount.ToString("0.000") + " = x " + (fillAmount * 1200f).ToString("0") + ")");
        UnityEngine.Object.DestroyImmediate(tex);
    }

    static void Zoomed(List<string> names, RectTransform barRect)
    {
        var crops = new List<Color32[]>();
        int w = 0, h = 0;
        foreach (string name in names)
        {
            Texture2D tex = Load(Shot(name));
            if (tex == null) continue;
            RectInt bar = BarPixels(barRect, tex.width, tex.height);
            int pad = 6;
            int x0 = Mathf.Max(0, bar.x - pad), y0 = Mathf.Max(0, bar.y - pad);
            int x1 = Mathf.Min(tex.width, bar.xMax + pad), y1 = Mathf.Min(tex.height, bar.yMax + pad);
            w = x1 - x0; h = y1 - y0;
            crops.Add(tex.GetPixels32().Length > 0 ? Crop(tex, x0, y0, w, h) : null);
            UnityEngine.Object.DestroyImmediate(tex);
        }
        if (crops.Count == 0 || w <= 0 || h <= 0) { Append("zoom: nothing to crop"); return; }
        int gap = 8;
        int outW = w * Zoom, outH = crops.Count * h * Zoom + (crops.Count - 1) * gap;
        var outTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
        var pixels = new Color32[outW * outH];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
        for (int k = 0; k < crops.Count; k++)
        {
            Color32[] crop = crops[k];
            if (crop == null) continue;
            // first shot on top: texture rows go up, so the k-th crop sits (count-1-k) blocks from the bottom
            int baseY = (crops.Count - 1 - k) * (h * Zoom + gap);
            for (int y = 0; y < h * Zoom; y++)
                for (int x = 0; x < w * Zoom; x++)
                    pixels[(baseY + y) * outW + x] = crop[(y / Zoom) * w + (x / Zoom)];
        }
        outTex.SetPixels32(pixels);
        outTex.Apply();
        File.WriteAllBytes(Shot("확대"), outTex.EncodeToPNG());
        Append("zoom: " + crops.Count + " bars, each " + w + "x" + h + " px x" + Zoom + ", top to bottom " + string.Join(", ", names) + ", written " + File.Exists(Shot("확대")));
        UnityEngine.Object.DestroyImmediate(outTex);
    }

    static Color32[] Crop(Texture2D tex, int x0, int y0, int w, int h)
    {
        Color32[] all = tex.GetPixels32();
        var crop = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                crop[y * w + x] = all[(y0 + y) * tex.width + x0 + x];
        return crop;
    }

    [UnityTest]
    public IEnumerator Shots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("run: commit " + Commit() + " at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        errors = 0;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        Append("in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name);
        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1 || Time.frameCount - f0 < 40)
        {
            if (EditorApplication.timeSinceStartup - t0 > 60) { Append("frames do not advance: " + (Time.frameCount - f0)); break; }
            yield return null;
        }

        PlayerHealth player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
        HairyBallBrush brush = UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        GameObject barObject = GameObject.Find("PlayerHealthBar");
        Append("player=" + (player != null) + " brush=" + (brush != null) + " bar=" + (barObject != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (player != null && brush != null && barObject != null)
        {
            HairyBallSettings s = brush.Settings;
            Append("settings " + s.name + ": limit " + s.timeLimitSeconds + " enabled " + s.warpHealthEnabled + " yellowBelow " + s.timeBarYellowBelow + " redBelow " + s.timeBarRedBelow
                + " warn " + s.timeWarnSeconds + " green " + Hex(s.timeBarGreen) + " yellow " + Hex(s.timeBarYellow) + " red " + Hex(s.timeBarRed));
            var barRect = (RectTransform)barObject.transform;
            var fill = barObject.transform.Find("Fill") != null ? barObject.transform.Find("Fill").GetComponent<UnityEngine.UI.Image>() : null;
            var number = barObject.transform.Find("Seconds") != null ? barObject.transform.Find("Seconds").GetComponent<TMPro.TMP_Text>() : null;

            player.enabled = false; // its Update would set started back to false; the time is driven here alone
            var shots = new (string name, float left)[] { ("1", 50f), ("2", 25f), ("3", 11f), ("깜빡임", 8f) };
            var names = new List<string>();
            foreach (var shot in shots)
            {
                float step = Mathf.Max(0f, player.Health - shot.left);
                player.Step(step, true, false);
                for (int w = 0; w < 4; w++) yield return NextFrame();
                float amount = fill != null ? fill.fillAmount : -1f;
                string what = "left " + player.Health.ToString("0.00") + "s fraction " + player.Fraction.ToString("0.000") + " color " + Hex(player.BarColor)
                    + " fill color " + (fill != null ? Hex(fill.color) : "?") + " fillAmount " + amount.ToString("0.000")
                    + " warning " + player.IsWarning + " phase " + player.WarnPhase.ToString("0.000") + " number '" + (number != null ? number.text : "?") + "'";
                yield return Take(shot.name, what);
                Measure(shot.name, barRect, amount);
                names.Add(shot.name);
            }
            if (number != null)
            {
                var nr = number.rectTransform;
                Append("number rect " + nr.rect.width.ToString("0") + "x" + nr.rect.height.ToString("0") + ", text size " + number.preferredWidth.ToString("0") + "x" + number.preferredHeight.ToString("0") + ", font " + (number.font != null ? number.font.name : "none") + " size " + number.fontSize);
            }
            Zoomed(names, barRect);
        }
        Append("Error and Exception logs: " + errors);
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
