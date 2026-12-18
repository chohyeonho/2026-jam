// <<portalwarp>>(차원문을 빠져나가는 일렁이는 전환)를 VNMain 씬에서 직접 불러, 시작 직후와 가장 흐린 때와 끝난 뒤를 찍는다.
// 메인화면은 '처음부터'(VnMainMenu.StartNew)로 넘기고, 배경을 차원문 그림(cat_portal_enter, 대본 Floor1_After 의 이름)으로 둔 뒤 ending2 로 바꾼다.
// 찍은 그림과 기록(끝난 뒤 배경 이름, 걸린 시간)은 OutDir 에 둔다.
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class PortalWarpShots
{
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string OutDir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
    const string PortalBackground = "cat_portal_enter";
    const string EndingBackground = "ending2";

    [UnityTest]
    public IEnumerator PortalWarpShots_BeforeMiddleAfter()
    {
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();

        var log = new StringBuilder();
        global::BeforeJam.VN.VisualNovelStage stage = null;
        float until = Time.realtimeSinceStartup + 10f;
        while (stage == null && Time.realtimeSinceStartup < until)
        {
            stage = Object.FindFirstObjectByType<global::BeforeJam.VN.VisualNovelStage>();
            yield return null;
        }
        Assert.IsNotNull(stage, "VisualNovelStage 가 씬에 없다");

        // 메인화면을 '처음부터'로 넘긴다.
        Component menu = stage.GetComponent("VnMainMenu");
        if (menu != null)
        {
            MethodInfo startNew = menu.GetType().GetMethod("StartNew", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(startNew, "VnMainMenu.StartNew 가 없다");
            startNew.Invoke(menu, null);
            log.AppendLine("메인메뉴: StartNew 부름");
        }
        else
        {
            log.AppendLine("메인메뉴: 없음");
        }
        yield return Frames(2.5f);

        stage.ShowBackground(PortalBackground);
        log.AppendLine("전환 전 배경: " + stage.CurrentBackground);
        yield return Frames(0.6f);

        Directory.CreateDirectory(OutDir);
        string before = Path.Combine(OutDir, "차원문전환2_앞.png");
        string middle = Path.Combine(OutDir, "차원문전환2_가운데.png");
        string after = Path.Combine(OutDir, "차원문전환2_뒤.png");
        foreach (string p in new[] { before, middle, after })
            if (File.Exists(p)) File.Delete(p);

        float calledAt = Time.realtimeSinceStartup;
        _ = stage.PortalWarp(EndingBackground);
        global::BeforeJam.VN.VnPortalWarp warp = stage.PortalWarpEffect;
        Assert.IsNotNull(warp, "전환이 만들어지지 않았다");
        Assert.IsTrue(warp.Running, "전환이 시작되지 않았다(셰이더가 없으면 배경만 바뀐다)");

        // 시작 직후: 일렁임이 막 드는 때.
        until = Time.realtimeSinceStartup + 5f;
        while (warp.Running && warp.Strength < 0.12f && Time.realtimeSinceStartup < until) yield return null;
        ScreenCapture.CaptureScreenshot(before);
        log.AppendLine($"앞: {Time.realtimeSinceStartup - calledAt:0.000}초, 세기 {warp.Strength:0.00}");

        // 가운데: 가장 흐린 때(배경을 바꾸기 직전).
        while (warp.Running && warp.Strength < 0.97f && !warp.Swapped && Time.realtimeSinceStartup < until) yield return null;
        ScreenCapture.CaptureScreenshot(middle);
        log.AppendLine($"가운데: {Time.realtimeSinceStartup - calledAt:0.000}초, 세기 {warp.Strength:0.00}, 바꿈 {warp.Swapped}");

        while (warp.Running && Time.realtimeSinceStartup < until) yield return null;
        float took = Time.realtimeSinceStartup - calledAt;
        Assert.IsFalse(warp.Running, "전환이 5초 안에 끝나지 않았다");
        yield return Frames(0.2f);
        ScreenCapture.CaptureScreenshot(after);
        yield return Frames(1f);

        string background = stage.CurrentBackground;
        log.AppendLine("전환 뒤 배경: " + background);
        log.AppendLine($"걸린 시간(부름부터 끝까지, 시험이 잰 것): {took:0.000}초");
        log.AppendLine($"걸린 시간(전환이 잰 것): {warp.LastSeconds:0.000}초");
        foreach (string p in new[] { before, middle, after })
            log.AppendLine(Path.GetFileName(p) + ": " + (File.Exists(p) ? "찍힘" : "안 찍힘"));
        File.WriteAllText(Path.Combine(OutDir, "차원문전환2_기록.txt"), log.ToString(), new UTF8Encoding(false));

        yield return new ExitPlayMode();

        Assert.AreEqual(EndingBackground, background, "전환 뒤 배경이 ending2 가 아니다");
        Assert.That(took, Is.InRange(0.9f, 2.0f), "걸린 시간이 1초 남짓이 아니다");
    }

    static IEnumerator Frames(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until) yield return null;
    }
}
