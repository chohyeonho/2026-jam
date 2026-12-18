// order 278 의 temp 확인(tturn2). 임시 가지에만 둔다. develop에 합치지 않는다.
// 찍는 방식(EditMode [UnityTest] 안에서 씬을 열고 Play 에 들어가 ScreenCapture 로 찍는다, LogAssert.ignoreFailingMessages, PlayerHealth 는 꺼 두고 Step 은 부르지 않는다)은
// origin/tchk0500 a9e06cc 의 이 파일(FaceMarkShotTests)을 따랐다. 공은 OrbitCamera 의 실제 끌기 길 Turn(픽셀)으로만 굴린다(처음 모습으로 되돌릴 때만 SetTurn).
// 부르는 줄: unity-test <worktree> EditMode TurnShotTests TestName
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

public class TurnShotTests
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string CatScenePath = "Assets/Scenes/BallCatSandbox.unity";

    static string Report => Folder + "돌리기_look.txt";
    static string Shot(string name) => Folder + name + ".png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static string V(Vector3 v) => "(" + v.x.ToString("0.00") + ", " + v.y.ToString("0.00") + ", " + v.z.ToString("0.00") + ")";

    static float BallRadius(Transform ball)
    {
        SphereCollider c = ball.GetComponent<SphereCollider>();
        if (c == null) c = ball.GetComponentInChildren<SphereCollider>();
        return c != null ? c.radius * c.transform.lossyScale.x : 1f;
    }

    static void Describe(string name, string dragged, Transform ball, Camera cam)
    {
        try
        {
            Vector3 center = cam.WorldToScreenPoint(ball.position);
            float radius = BallRadius(ball);
            float radiusPx = (cam.WorldToScreenPoint(ball.position + cam.transform.up * radius) - center).magnitude;
            Vector3 faceWorld = ball.TransformDirection(-BallFaceLogic.TailDirection).normalized;
            Vector3 facePx = cam.WorldToScreenPoint(ball.position + faceWorld * radius);
            Vector3 inCam = cam.transform.InverseTransformDirection(faceWorld);
            Append(name + ": dragged " + dragged + "; ball euler " + V(ball.rotation.eulerAngles) + "; ball center px (" + center.x.ToString("0") + ", " + center.y.ToString("0") + ") radius " + radiusPx.ToString("0") + " px; Screen " + Screen.width + "x" + Screen.height);
            Append(name + ": face center px (" + facePx.x.ToString("0") + ", " + facePx.y.ToString("0") + ") = from ball center (" + (facePx.x - center.x).ToString("0") + " right, " + (facePx.y - center.y).ToString("0") + " up) px; face in camera (right, up, away) " + V(inCam) + (inCam.z < 0f ? " front side (visible)" : " back side (hidden, tail side faces camera)"));
        }
        catch (Exception ex) { Append(name + " describe exception: " + ex.Message); }
    }

    static IEnumerator Take(string name, string dragged, Transform ball, Camera cam)
    {
        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1.5 || Time.frameCount - f0 < 40)
        {
            if (EditorApplication.timeSinceStartup - t0 > 30) break;
            yield return null;
        }
        Describe(name, dragged, ball, cam);
        try { if (File.Exists(Shot(name))) File.Delete(Shot(name)); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(Shot(name));
        for (int i = 0; i < 300 && !File.Exists(Shot(name)); i++) yield return null;
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " frame " + Time.frameCount);
        for (int i = 0; i < 6; i++) yield return null;
    }

    [UnityTest]
    public IEnumerator TurnShots()
    {
        // 도메인이 다시 실린 뒤 틀이 이 앞부분을 다시 돌려도 Play 안에서는 장면을 다시 열지 않는다.
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " tturn2");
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

        foreach (PlayerHealth h in UnityEngine.Object.FindObjectsByType<PlayerHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            h.enabled = false; // 체력이 줄어 씬이 닫히지 않게 꺼 둔다. Step 은 부르지 않는다.

        HairyBallBrush brush = UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        Camera cam = Camera.main;
        OrbitCamera orbit = UnityEngine.Object.FindFirstObjectByType<OrbitCamera>();
        Append("brush=" + (brush != null) + " camera=" + (cam != null) + " orbit=" + (orbit != null));
        if (brush != null && cam != null && orbit != null)
        {
            Transform ball = brush.transform;
            Quaternion start = ball.rotation;
            Append("camera euler " + V(cam.transform.rotation.eulerAngles) + " ball start euler " + V(start.eulerAngles) + " orbit target is ball " + (orbit.Target == ball));

            // 끌기 한 픽셀에 도는 각을 한 번 끌어 보고 잰 뒤 처음으로 되돌린다.
            orbit.Turn(new Vector2(0f, 8f));
            float perPixel = Quaternion.Angle(start, ball.rotation) / 8f;
            orbit.SetTurn(start);
            Append("degrees per pixel " + perPixel.ToString("0.000"));
            if (perPixel < 1e-4f) perPixel = 0.25f;
            IEnumerator e;

            e = Take("돌리기_처음", "nothing", ball, cam);
            while (e.MoveNext()) yield return null;

            float px40 = 40f / perPixel;
            orbit.Turn(new Vector2(0f, px40));
            e = Take("돌리기_위로끌기", "up " + px40.ToString("0") + " px (40 deg) from start", ball, cam);
            while (e.MoveNext()) yield return null;

            orbit.SetTurn(start);
            orbit.Turn(new Vector2(px40, 0f));
            e = Take("돌리기_오른쪽끌기", "right " + px40.ToString("0") + " px (40 deg) from start", ball, cam);
            while (e.MoveNext()) yield return null;

            // 위로만 20도씩 27번, 모두 540도. 끌 때마다 돌림이 바뀌는지 적는다.
            orbit.SetTurn(start);
            float px20 = 20f / perPixel;
            int moved = 0;
            float least = 999f;
            for (int i = 0; i < 27; i++)
            {
                Quaternion before = ball.rotation;
                orbit.Turn(new Vector2(0f, px20));
                float step = Quaternion.Angle(before, ball.rotation);
                if (step > 1f) moved++;
                if (step < least) least = step;
            }
            Append("up 27 drags of 20 deg: drags that turned the ball " + moved + " of 27, smallest step " + least.ToString("0.0") + " deg");
            e = Take("돌리기_위로_한바퀴반", "up " + (px20 * 27f).ToString("0") + " px (540 deg) from start, 27 drags", ball, cam);
            while (e.MoveNext()) yield return null;
            orbit.SetTurn(start);
        }
        Append("end " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        yield return new ExitPlayMode();
        Assert.Pass("shots written, see " + Report);
    }
}
