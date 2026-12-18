// order 290 의 temp 확인(tchk0500). 임시 가지에만 둔다. develop에 합치지 않는다.
// 찍는 방식(EditMode [UnityTest] 안에서 씬을 열고 Play 에 들어가 ScreenCapture 로 찍는다, LogAssert.ignoreFailingMessages, PlayerHealth 는 꺼 두고 Step 은 부르지 않는다)은
// origin/tface2 23a4fd3 의 이 파일(FaceShotTests)을 따랐다. 공은 OrbitCamera 의 공개 길(Turn, SetTurn, BallYaw, BallPitch)로만 돌린다.
// 부르는 줄: unity-test <worktree> EditMode FaceMarkShotTests TestName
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

public class FaceMarkShotTests
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string CatScenePath = "Assets/Scenes/BallCatSandbox.unity";

    static string Report => Folder + "얼굴느낌표_look.txt";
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

    static void Describe(string name, OrbitCamera orbit, Transform ball, Camera cam, HairyBallGoal goal)
    {
        try
        {
            Vector3 center = cam.WorldToScreenPoint(ball.position);
            Vector3 upTip = cam.WorldToScreenPoint(ball.position + ball.up * 0.5f) - center;
            float roll = Mathf.Atan2(upTip.x, upTip.y) * Mathf.Rad2Deg;
            float radius = BallRadius(ball);
            float radiusPx = (cam.WorldToScreenPoint(ball.position + cam.transform.up * radius) - center).magnitude;
            Append(name + ": yaw " + orbit.BallYaw.ToString("0.0") + " pitch " + orbit.BallPitch.ToString("0.0") + " ball euler " + V(ball.rotation.eulerAngles)
                + " ball up on screen " + roll.ToString("0.0") + " deg from screen up, ball center px (" + center.x.ToString("0") + ", " + center.y.ToString("0") + ") radius " + radius.ToString("0.00") + " = " + radiusPx.ToString("0") + " px");
            if (goal != null)
            {
                bool has = goal.TryGetNextRegion(out Vector3 local);
                Vector3 world = ball.TransformDirection(local).normalized;
                Vector3 inCam = cam.transform.InverseTransformDirection(world);
                Append(name + ": NextRegion " + goal.NextRegion + " has " + has + " local " + V(local) + " in camera (right, up, away) " + V(inCam) + (inCam.z < 0f ? " front side" : " back side")
                    + " achievement " + goal.Achievement.ToString("0.000"));
            }
            SpikeExclaim mark = UnityEngine.Object.FindFirstObjectByType<SpikeExclaim>();
            if (mark == null) { Append(name + ": no SpikeExclaim in scene"); return; }
            Transform t = mark.transform.Find("Exclaim");
            string where = "no Exclaim child";
            if (t != null)
            {
                Vector3 p = t.position;
                Vector3 s = t.lossyScale;
                Vector2 mid = new Vector2(p.x + SpikeExclaim.ArtWidth * s.x * 0.5f, p.y + SpikeExclaim.ArtHeight * s.y * 0.5f);
                float far = (mid - new Vector2(center.x, center.y)).magnitude;
                float ang = Mathf.Atan2(mid.y - center.y, mid.x - center.x) * Mathf.Rad2Deg;
                where = "mark bottom-left px (" + p.x.ToString("0") + ", " + p.y.ToString("0") + ") scale " + s.x.ToString("0.0") + " middle px (" + mid.x.ToString("0") + ", " + mid.y.ToString("0")
                    + ") from ball center " + far.ToString("0") + " px = " + (far / Mathf.Max(radiusPx, 1f)).ToString("0.00") + " radius, direction " + ang.ToString("0") + " deg (0 right, 90 up)";
            }
            Append(name + ": mark Showing " + mark.Showing + " VisibleMarks " + mark.VisibleMarks + " AtRim " + mark.AtRim + " " + where);
        }
        catch (Exception ex) { Append(name + " describe exception: " + ex.Message); }
    }

    static IEnumerator Take(string name, OrbitCamera orbit, Transform ball, Camera cam, HairyBallGoal goal)
    {
        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1.5 || Time.frameCount - f0 < 40)
        {
            if (EditorApplication.timeSinceStartup - t0 > 30) break;
            yield return null;
        }
        Describe(name, orbit, ball, cam, goal);
        try { if (File.Exists(Shot(name))) File.Delete(Shot(name)); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(Shot(name));
        for (int i = 0; i < 300 && !File.Exists(Shot(name)); i++) yield return null;
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " frame " + Time.frameCount);
        for (int i = 0; i < 6; i++) yield return null;
    }

    // 끌기(Turn)만으로 좌우 돌기를 yawWant 로, 끄덕임을 0 가까이로 가져간다. 끌기 한 픽셀의 방향과 크기는 한 번 끌어 보고 잰다.
    static void DragTo(OrbitCamera orbit, float yawWant)
    {
        for (int round = 0; round < 3; round++)
        {
            float y0 = orbit.BallYaw, p0 = orbit.BallPitch;
            orbit.Turn(new Vector2(8f, 0f));
            float perX = Mathf.DeltaAngle(y0, orbit.BallYaw) / 8f;
            orbit.Turn(new Vector2(0f, 8f));
            float perY = (orbit.BallPitch - p0) / 8f;
            if (Mathf.Abs(perY) < 1e-4f)
            {
                orbit.Turn(new Vector2(0f, -16f));
                perY = (orbit.BallPitch - p0) / -8f;
            }
            float dx = Mathf.Abs(perX) > 1e-4f ? Mathf.DeltaAngle(orbit.BallYaw, yawWant) / perX : 0f;
            float dy = Mathf.Abs(perY) > 1e-4f ? (0f - orbit.BallPitch) / perY : 0f;
            orbit.Turn(new Vector2(dx, dy));
        }
    }

    // SetTurn 으로 두 값을 훑어, 구역 가운데(local)가 카메라에서 본 방향 want(세계)에 가장 가까워지는 두 값을 놓는다.
    static void Aim(OrbitCamera orbit, Transform ball, Vector3 local, Vector3 want)
    {
        float best = -2f, bestYaw = 0f, bestPitch = 0f;
        for (float yaw = -180f; yaw < 180f; yaw += 5f)
            for (float pitch = -60f; pitch <= 60f; pitch += 5f)
            {
                orbit.SetTurn(yaw, pitch);
                float d = Vector3.Dot(ball.TransformDirection(local).normalized, want);
                if (d > best) { best = d; bestYaw = yaw; bestPitch = pitch; }
            }
        orbit.SetTurn(bestYaw, bestPitch);
        Append("aim: want " + V(want) + " best dot " + best.ToString("0.000") + " at yaw " + bestYaw + " pitch " + bestPitch);
    }

    [UnityTest]
    public IEnumerator FaceMarkShots()
    {
        // 도메인이 다시 실린 뒤 틀이 이 앞부분을 다시 돌려도 Play 안에서는 장면을 다시 열지 않는다.
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " tchk0500");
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
        OrbitCamera orbit = UnityEngine.Object.FindFirstObjectByType<OrbitCamera>();
        Append("brush=" + (brush != null) + " camera=" + (cam != null) + " orbit=" + (orbit != null) + " exclaim=" + (UnityEngine.Object.FindFirstObjectByType<SpikeExclaim>() != null));
        if (brush != null && cam != null && orbit != null)
        {
            Transform ball = brush.transform;
            HairyBallGoal goal = brush.GetComponent<HairyBallGoal>();
            if (goal == null) goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
            Append("camera euler " + V(cam.transform.rotation.eulerAngles) + " ball start euler " + V(ball.rotation.eulerAngles) + " orbit target is ball " + (orbit.Target == ball) + " goal=" + (goal != null));
            IEnumerator e;

            // 위아래와 좌우 끌기를 여러 번 섞는다.
            Vector2[] mix = { new Vector2(120f, 200f), new Vector2(-300f, -150f), new Vector2(77f, 333f), new Vector2(-50f, -400f), new Vector2(200f, 90f), new Vector2(-410f, 260f), new Vector2(33f, -175f) };
            foreach (Vector2 d in mix) orbit.Turn(d);
            Append("after mixed drags: yaw " + orbit.BallYaw.ToString("0.0") + " pitch " + orbit.BallPitch.ToString("0.0"));
            DragTo(orbit, 90f);
            e = Take("얼굴_돌림90", orbit, ball, cam, goal);
            while (e.MoveNext()) yield return null;

            foreach (Vector2 d in mix) orbit.Turn(-d);
            DragTo(orbit, 180f);
            e = Take("얼굴_돌림180", orbit, ball, cam, goal);
            while (e.MoveNext()) yield return null;

            if (goal != null && goal.TryGetNextRegion(out Vector3 local))
            {
                Vector3 toCam = -cam.transform.forward, right = cam.transform.right, up = cam.transform.up;
                Aim(orbit, ball, local, toCam);
                e = Take("느낌표_앞", orbit, ball, cam, goal);
                while (e.MoveNext()) yield return null;

                Aim(orbit, ball, local, (-right * 0.6f - toCam * 0.8f).normalized);
                e = Take("느낌표_뒤왼쪽", orbit, ball, cam, goal);
                while (e.MoveNext()) yield return null;

                Aim(orbit, ball, local, (up * 0.6f - toCam * 0.8f).normalized);
                e = Take("느낌표_뒤위", orbit, ball, cam, goal);
                while (e.MoveNext()) yield return null;
            }
            else Append("no next region: mark shots skipped");
        }
        Append("end " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        yield return new ExitPlayMode();
        Assert.Pass("shots written, see " + Report);
    }
}
