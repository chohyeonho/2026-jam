// order 289 temp check, branch tportal2 only, never merged.
// The way of shooting (VNMain in Play, DialogueRunner on Floor1_After, ScreenCapture) follows origin/tcatline (1d01941) Assets/Editor/Tests/CatLineShot.cs of this repository.
// call: unity-test <worktree> EditMode PortalSuckFxShots TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.VN;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class PortalSuckFxShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Attachment = @"C:\Users\robor\Documents\GitHub\DJ\tmp\attachments\031839_orca-paste-1797617914351-9aeb3581-679c-4dd6-b21a-597338f6e927.png";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    static string Report => Folder + "차원문효과_look.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static IEnumerator Wait(double seconds)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < seconds) yield return null;
    }

    static IEnumerator Shoot(string name)
    {
        string path = Folder + name + ".png";
        if (File.Exists(path)) File.Delete(path);
        PortalSuckFx fx = UnityEngine.Object.FindFirstObjectByType<PortalSuckFx>();
        ScreenCapture.CaptureScreenshot(path);
        for (int w = 0; w < 300 && !File.Exists(path); w++) yield return null;
        string line = "shot " + name + ": exists " + File.Exists(path) + " Screen " + Screen.width + "x" + Screen.height + " fx " + (fx != null);
        if (fx != null)
        {
            int shown = 0;
            foreach (Image image in fx.GetComponentsInChildren<Image>())
                if (image.enabled) shown++;
            var fxRect = (RectTransform)fx.transform;
            var bgRect = (RectTransform)fx.transform.parent;
            line += " clock " + fx.Clock.ToString("0.00") + " motes " + fx.MoteCount + " shown " + shown
                + " background rect " + bgRect.rect.size.ToString("0") + " fx rect " + fxRect.rect.size.ToString("0");
        }
        Append(line);
        for (int w = 0; w < 3; w++) yield return null;
    }

    [UnityTest]
    public IEnumerator Shots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Append("in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name);
        yield return Wait(2);

        DialogueRunner runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        VisualNovelStage stage = UnityEngine.Object.FindFirstObjectByType<VisualNovelStage>(FindObjectsInactive.Include);
        Append("runner=" + (runner != null) + " stage=" + (stage != null) + " settings="
            + (Resources.Load<PortalSuckFxSettings>(PortalSuckFxSettings.ResourcePath) != null));
        if (runner != null)
        {
            runner.Stop();
            for (int i = 0; i < 300 && runner.IsDialogueRunning; i++) yield return null;
            yield return Wait(0.5);
            runner.StartDialogue("Floor1_After");
            Append("started Floor1_After");
        }
        PortalSuckFx fx = null;
        double t0 = EditorApplication.timeSinceStartup;
        while (fx == null && EditorApplication.timeSinceStartup - t0 < 8)
        {
            yield return null;
            fx = UnityEngine.Object.FindFirstObjectByType<PortalSuckFx>();
        }
        Append("fx after Floor1_After: " + (fx != null) + " background " + (stage != null ? stage.CurrentBackground : "?"));
        yield return Wait(1.5);
        // 게임이 지금 저장소의 차원문 그림으로 띄우는 모습
        yield return Shoot("차원문효과_게임_1");
        yield return Wait(0.6);
        yield return Shoot("차원문효과_게임_2");

        if (stage != null)
        {
            var background = (Image)typeof(VisualNovelStage).GetField("background", Any).GetValue(stage);
            var list = (List<VisualNovelStage.NamedSprite>)typeof(VisualNovelStage).GetField("backgrounds", Any).GetValue(stage);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(Attachment));
            int x0 = Mathf.RoundToInt(tex.width * 706f / 2421f), x1 = Mathf.RoundToInt(tex.width * 1714f / 2421f);
            Sprite real = Sprite.Create(tex, new Rect(x0, 0, x1 - x0, tex.height), new Vector2(0.5f, 0.5f), 100f);
            real.name = "Bg_CatPortalEnter_real";
            list.Add(new VisualNovelStage.NamedSprite { name = "tportal_real", sprite = real });
            stage.ShowBackground("tportal_real");
            Append("real art " + tex.width + "x" + tex.height + " crop " + x0 + ".." + x1 + " current " + stage.CurrentBackground);
            yield return Wait(1.2);
            // 게임이 지금 띄우는 방식(화면을 꽉 채우고 넘치는 쪽을 자른다)
            yield return Shoot("차원문효과_채움_1");
            yield return Wait(0.6);
            yield return Shoot("차원문효과_채움_2");
            // 그림 전체가 보이게(화면 높이에 맞춤): 타원 밖으로 새는지 보는 그림
            var fitter = background.GetComponent<AspectRatioFitter>();
            Append("fitter " + (fitter != null) + (fitter != null ? " mode " + fitter.aspectMode + " ratio " + fitter.aspectRatio : ""));
            if (fitter != null) fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            yield return Wait(0.6);
            yield return Shoot("차원문효과_1");
            yield return Wait(0.6);
            yield return Shoot("차원문효과_2");
        }
        Append("end");
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
