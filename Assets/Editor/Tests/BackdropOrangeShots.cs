// order 290 temp check, branch tbackorange only, never merged.
// Modelled on origin/tspot3 (0c04ca5) Assets/Editor/Tests/MarkSpotShots.cs of this repository (scene, play mode, report file).
// NOT the progress filled by combing: the backdrop warp component is switched off and the tint the pixel shader reads
// (_HairyBackdropTint) is set by hand to the value that progress gives (warp level x backdropTintMax). So the room is not
// distorted and the cat is not grown in these shots; they show only which palette the room goes toward.
// call: unity-test <worktree> EditMode BackdropOrangeShots TestName
using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class BackdropOrangeShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "배경주황";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";
    static string Report => Folder + Tag + "_look.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static string Commit()
    {
        try
        {
            var info = new ProcessStartInfo("git", "rev-parse --short HEAD")
            {
                WorkingDirectory = Directory.GetCurrentDirectory(),
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using (Process p = Process.Start(info))
            {
                string text = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(5000);
                return text;
            }
        }
        catch (Exception e) { return "? (" + e.Message + ")"; }
    }

    static IEnumerator Settle(double seconds, int frames)
    {
        double w0 = EditorApplication.timeSinceStartup;
        int wf = Time.frameCount;
        while (EditorApplication.timeSinceStartup - w0 < seconds || Time.frameCount - wf < frames)
        {
            if (EditorApplication.timeSinceStartup - w0 > 20) break;
            yield return null;
        }
    }

    static string Shoot(Camera cam, string path)
    {
        const int W = 1280, H = 720;
        RenderTexture rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
        RenderTexture before = cam.targetTexture;
        RenderTexture active = RenderTexture.active;
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply(false, false);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            return "camera render " + W + "x" + H;
        }
        catch (Exception e)
        {
            ScreenCapture.CaptureScreenshot(path);
            return "camera render failed (" + e.Message + "), asked ScreenCapture instead";
        }
        finally
        {
            cam.targetTexture = before;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    [UnityTest]
    public IEnumerator Shots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("run: commit " + Commit() + " at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (tint set by hand, warp component off: no distortion, cat not grown)");
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
            yield return new EnterPlayMode();
        }
        LogAssert.ignoreFailingMessages = true;
        yield return Settle(3.0, 60);

        BallBackdropWarp warp = UnityEngine.Object.FindFirstObjectByType<BallBackdropWarp>();
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        HairyBallSettings settings = goal != null ? goal.Settings : null;
        Camera cam = Camera.main != null ? Camera.main : UnityEngine.Object.FindFirstObjectByType<Camera>();
        Append("playing=" + EditorApplication.isPlaying + " warp=" + (warp != null) + " goal=" + (goal != null) + " settings=" + (settings != null ? settings.name : "none") + " camera=" + (cam != null ? cam.name : "none"));
        if (settings != null)
        {
            Append("settings: backdropTintMax " + settings.backdropTintMax.ToString("0.00") + " backdropTintByWarp " + settings.backdropTintByWarp + " backdropRamp " + (settings.backdropRamp != null ? settings.backdropRamp.Length : 0) + " colours, furRamp " + (settings.furRamp != null ? settings.furRamp.Length : 0) + " colours");
            if (settings.backdropRamp != null)
                foreach (Color c in settings.backdropRamp) Append("  backdropRamp " + ColorUtility.ToHtmlStringRGB(c));
        }
        Append("global _HairyBackdropCount " + Shader.GetGlobalFloat("_HairyBackdropCount").ToString("0") + " _HairyPixelCount " + Shader.GetGlobalFloat("_HairyPixelCount").ToString("0"));

        if (cam != null)
        {
            // warp level by progress as the explanation document tells it: 0 at 0%, 1.0 at 50% (top of the hill), 0.45 at 90% (the flat step).
            string[] names = { "0", "50", "90" };
            float[] levels = { 0f, 1f, 0.45f };
            float max = settings != null ? Mathf.Clamp01(settings.backdropTintMax) : 0.8f;
            if (warp != null) warp.enabled = false;
            for (int s = 0; s < names.Length; s++)
            {
                float tint = levels[s] * max;
                Shader.SetGlobalFloat(BallBackdropWarp.TintProperty, tint);
                yield return Settle(0.5, 10);
                Shader.SetGlobalFloat(BallBackdropWarp.TintProperty, tint);
                string path = Folder + Tag + "_" + names[s] + ".png";
                string how = Shoot(cam, path);
                yield return Settle(0.3, 5);
                Append("shot " + Tag + "_" + names[s] + ".png: progress " + names[s] + "% stands for warp level " + levels[s].ToString("0.00") + ", tint set " + tint.ToString("0.00") + ", goal.Achievement really " + (goal != null ? goal.Achievement.ToString("0.000") : "?") + " | " + how + " | file " + File.Exists(path));
            }
            Shader.SetGlobalFloat(BallBackdropWarp.TintProperty, 0f);
            if (warp != null) warp.enabled = true;
        }
        Append("done");
        yield return new ExitPlayMode();
        Assert.IsTrue(File.Exists(Report));
    }
}
