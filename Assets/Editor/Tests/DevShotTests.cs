// 주문 278의 temp 확인(tface2). 임시 가지에만 둔다. develop에 합치지 않는다.
// 찍는 방식(EditMode [UnityTest] 안에서 씬을 열고 Play 에 들어가 ScreenCapture 로 찍는다, LogAssert.ignoreFailingMessages)은
// origin/tdev0245 826e086 의 이 파일(DevShotTests)을 따랐다. PlayerHealth 의 Step 은 부르지 않고 컴포넌트를 꺼 둔다.
// BallCatSandbox 에서 공을 OrbitCamera 와 같은 식(화면의 위쪽 축과 오른쪽 축으로 돌리기)으로 돌려 얼굴을 찍는다.
// 부르는 줄: unity-test <worktree> EditMode FaceShotTests TestName
using System;
using System.Collections;
using System.IO;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class FaceShotTests
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "얼굴덩어리";
    const string CatScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const float RotateSpeed = 0.25f; // OrbitCamera.rotateSpeed 의 기본값(끌기 한 픽셀에 도는 각)

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    // OrbitCamera.LateUpdate 의 돌리기 식 그대로: 끌기 (dx, dy) 픽셀.
    static void Drag(Transform ball, Quaternion view, float dx, float dy)
    {
        Quaternion spin = Quaternion.AngleAxis(-dx * RotateSpeed, view * Vector3.up)
            * Quaternion.AngleAxis(dy * RotateSpeed, view * Vector3.right);
        ball.rotation = spin * ball.rotation;
    }

    static void Describe(string name, Transform ball, Camera cam)
    {
        try
        {
            BallFaceLogic.Frame(ball.rotation, 0f, out Vector3 right, out Vector3 up, out Vector3 front);
            Vector3 toCam = (cam.transform.position - ball.position).normalized;
            Append(name + " face front to camera " + Vector3.Angle(front, toCam).ToString("0.0") + " deg, ball euler " + ball.rotation.eulerAngles);
            Vector3 r2 = cam.WorldToScreenPoint(ball.position + front * 1.14f + right * 0.1f) - cam.WorldToScreenPoint(ball.position + front * 1.14f);
            Append(name + " face right on screen at " + (Mathf.Atan2(r2.y, r2.x) * Mathf.Rad2Deg).ToString("0.0") + " deg from screen right");
            BallFaceLayer layer = UnityEngine.Object.FindFirstObjectByType<BallFaceLayer>();
            if (layer == null) { Append(name + " no BallFaceLayer"); return; }
            foreach (BallFaceSpot s in layer.Spots)
            {
                Vector3 p = cam.WorldToScreenPoint(s.world);
                Append(name + " " + s.part + " visible " + s.visible + " screen (" + p.x.ToString("0") + ", " + p.y.ToString("0") + ")");
            }
        }
        catch (Exception ex) { Append(name + " describe exception: " + ex.Message); }
    }

    static IEnumerator Take(string name, Transform ball, Camera cam)
    {
        for (int i = 0; i < 6; i++) yield return null;
        Describe(name, ball, cam);
        try { if (File.Exists(Shot(name))) File.Delete(Shot(name)); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(Shot(name));
        for (int i = 0; i < 300 && !File.Exists(Shot(name)); i++) yield return null;
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " frame " + Time.frameCount);
        for (int i = 0; i < 6; i++) yield return null;
    }

    [UnityTest]
    public IEnumerator FaceShots()
    {
        // 도메인이 다시 실린 뒤 틀이 이 앞부분을 다시 돌려도 Play 안에서는 장면을 다시 열지 않는다.
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(CatScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Append("in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name);
        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1 || Time.frameCount - f0 < 15)
        {
            if (EditorApplication.timeSinceStartup - t0 > 60) break;
            yield return null;
        }
        Append("waited frames " + (Time.frameCount - f0) + " Screen " + Screen.width + "x" + Screen.height);

        foreach (PlayerHealth h in UnityEngine.Object.FindObjectsByType<PlayerHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            h.enabled = false; // 체력이 줄어 씬이 닫히지 않게 꺼 둔다. Step 은 부르지 않는다.

        HairyBallBrush brush = UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        Camera cam = Camera.main;
        Append("brush=" + (brush != null) + " camera=" + (cam != null) + " orbit=" + (UnityEngine.Object.FindFirstObjectByType<OrbitCamera>() != null));
        if (brush != null && cam != null)
        {
            Transform ball = brush.transform;
            Quaternion start = ball.rotation;
            Quaternion view = cam.transform.rotation;
            Append("camera euler " + view.eulerAngles + " ball start euler " + start.eulerAngles);
            IEnumerator e;

            e = Take("0", ball, cam);
            while (e.MoveNext()) yield return null;

            ball.rotation = start;
            Drag(ball, view, 180f, 0f); // 좌우 45도
            e = Take("좌우45", ball, cam);
            while (e.MoveNext()) yield return null;

            ball.rotation = start;
            Drag(ball, view, 280f, 0f); // 좌우 70도(덤: 가장자리에서 눕혀 보이는 모습)
            e = Take("좌우70", ball, cam);
            while (e.MoveNext()) yield return null;

            ball.rotation = start;
            Drag(ball, view, 360f, 0f); // 좌우 90도
            e = Take("좌우90", ball, cam);
            while (e.MoveNext()) yield return null;

            ball.rotation = start;
            Drag(ball, view, 0f, 120f); // 위아래 30도
            e = Take("끄덕", ball, cam);
            while (e.MoveNext()) yield return null;

            // 좌우와 위아래 끌기를 번갈아 섞는다: 오른쪽, 위, 왼쪽, 아래를 40도씩 두 바퀴. 제자리로 오지 않고 얼굴이 옆으로 기운다.
            ball.rotation = start;
            for (int loop = 0; loop < 2; loop++)
            {
                Drag(ball, view, 160f, 0f);
                Drag(ball, view, 0f, 160f);
                Drag(ball, view, -160f, 0f);
                Drag(ball, view, 0f, -160f);
            }
            e = Take("섞음", ball, cam);
            while (e.MoveNext()) yield return null;

            ball.rotation = start;
        }
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
        foreach (string n in new[] { "0", "좌우45", "좌우70", "좌우90", "끄덕", "섞음" })
            Append(n + " file " + (File.Exists(Shot(n)) ? new FileInfo(Shot(n)).Length + " bytes" : "missing"));
        Assert.IsTrue(File.Exists(Shot("0")));
    }
}
