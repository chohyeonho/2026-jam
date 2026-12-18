// order 280 temp check, branch tspark only, never merged.
// The way of shooting follows origin/tbg-d (eb0523b) Assets/Editor/Tests/BgDBackdropShots.cs and BgDStrokeShots.cs of this repository.
// call: unity-test <worktree> EditMode CombSparkShots TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using Jam.Core.Effects;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CombSparkShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "빗질효과_올린뒤";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const float CloseDistance = 2.9f;
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => name == "빗는중" ? Folder + Tag + ".png" : Folder + Tag + "_" + name + ".png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static IEnumerator NextFrame()
    {
        int frame = Time.frameCount;
        double from = EditorApplication.timeSinceStartup;
        do { yield return null; } while (Time.frameCount == frame && EditorApplication.timeSinceStartup - from < 2);
    }

    static void LookSparks(string when, CombSpark spark, Camera cam)
    {
        Append(when + ": Emitted " + (spark != null ? spark.Emitted : -1) + " Active " + (spark != null ? spark.Active : -1));
        foreach (PixelFxPlayer p in UnityEngine.Object.FindObjectsByType<PixelFxPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SpriteRenderer r = p.GetComponent<SpriteRenderer>();
            Vector3 s = cam != null ? cam.WorldToScreenPoint(p.transform.position) : Vector3.zero;
            Append(when + " player " + p.name + ": playing " + p.IsPlaying + " frame " + p.Frame + " renderer " + (r != null && r.enabled)
                + " sprite " + (r != null && r.sprite != null ? r.sprite.name : "none") + " material " + (r != null && r.sharedMaterial != null ? r.sharedMaterial.shader.name : "none")
                + " screen " + s.ToString("0.0") + " scale " + p.transform.lossyScale.x.ToString("0.0000") + " layer " + p.gameObject.layer + " hue " + p.HueShift);
        }
    }

    // Drags the comb along a screen line, 2 cells a frame, and shoots once the spark count reaches shootAt, the players paused meanwhile.
    static IEnumerator DragAndShoot(string name, HairyBallBrush brush, CombCursor cursor, CombSpark spark, Camera cam, Transform fieldTransform,
        Vector2 from, Vector2 to, int shootAt)
    {
        FieldInfo draggingField = typeof(HairyBallBrush).GetField("dragging", Any);
        FieldInfo lastLocalField = typeof(HairyBallBrush).GetField("lastLocal", Any);
        float cell = cam.pixelWidth / 240f;
        int frames = Mathf.Max(2, Mathf.CeilToInt((to - from).magnitude / (cell * 2f)));
        int start = spark.Emitted;
        bool shot = false, hasPrevious = false;
        Vector3 previous = Vector3.zero;
        brush.enabled = false;
        cursor.PlaceForCheck(from, to - from);
        for (int i = 0; i <= frames; i++)
        {
            Vector2 at = Vector2.Lerp(from, to, i / (float)frames);
            cursor.PinnedScreenPosition = at;
            Ray ray = cam.ScreenPointToRay(new Vector3(at.x, at.y, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, 100f) && fieldTransform.InverseTransformPoint(hit.point).sqrMagnitude >= 1e-12f)
            {
                Vector3 local = fieldTransform.InverseTransformPoint(hit.point).normalized;
                if (hasPrevious) brush.Stroke(previous, local);
                previous = local;
                hasPrevious = true;
                if (lastLocalField != null) lastLocalField.SetValue(brush, local);
                if (draggingField != null) draggingField.SetValue(brush, true);
            }
            yield return NextFrame();
            if (!shot && spark.Emitted - start >= shootAt)
            {
                shot = true;
                PixelFxPlayer[] players = UnityEngine.Object.FindObjectsByType<PixelFxPlayer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                foreach (PixelFxPlayer p in players) if (p.IsPlaying) p.Pause();
                LookSparks(name + " at move " + i + " of " + frames + " comb " + at.ToString("0"), spark, cam);
                if (File.Exists(Shot(name))) File.Delete(Shot(name));
                ScreenCapture.CaptureScreenshot(Shot(name));
                for (int w = 0; w < 300 && !File.Exists(Shot(name)); w++) yield return null;
                Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " frame " + Time.frameCount + " Screen " + Screen.width + "x" + Screen.height);
                for (int w = 0; w < 4; w++) yield return null;
                foreach (PixelFxPlayer p in players) if (p != null) p.Resume();
            }
        }
        if (draggingField != null) draggingField.SetValue(brush, false);
        brush.enabled = true;
        Append(name + " drag end: emitted in this drag " + (spark.Emitted - start) + " shot " + shot + " FieldChanges " + brush.FieldChanges);
    }

    [UnityTest]
    public IEnumerator SparkShots()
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
        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1 || Time.frameCount - f0 < 15)
        {
            if (EditorApplication.timeSinceStartup - t0 > 60) { Append("frames do not advance: " + (Time.frameCount - f0)); break; }
            yield return null;
        }

        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        HairyBallBrush brush = cursor != null ? cursor.Brush : null;
        Camera cam = brush != null ? CombCursor.ViewCamera(brush) : null;
        CombSpark spark = UnityEngine.Object.FindFirstObjectByType<CombSpark>();
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " camera=" + (cam != null) + " spark=" + (spark != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (cursor != null && brush != null && cam != null && spark != null)
        {
            HairyBallSettings settings = brush.Settings;
            Append("settings " + (settings != null ? settings.name + " enabled " + settings.combSparkEnabled + " every " + settings.combSparkEveryCells + " max " + settings.combSparkMax
                + " cells " + settings.combSparkCells + " effect " + (settings.combSparkEffect != null ? settings.combSparkEffect.name : "none") + " hue " + settings.combSparkHueShift + " speed " + settings.combSparkSpeed : "none"));
            FieldInfo f = typeof(HairyBallBrush).GetField("field", Any);
            var sphere = f != null ? f.GetValue(brush) as Component : null;
            Transform fieldTransform = sphere != null ? sphere.transform : brush.transform;
            Vector3 c = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
            Vector2 center = new Vector2(c.x, c.y);
            float d = CombCursor.BallScreenDiameter(brush);
            Append("camera pixels " + cam.pixelWidth + "x" + cam.pixelHeight + " hdr " + cam.allowHDR + " ball center " + center.ToString("0") + " diameter " + d.ToString("0.0") + " Achievement " + (goal != null ? goal.Achievement.ToString("0.000") : "-"));

            yield return DragAndShoot("빗는중", brush, cursor, spark, cam, fieldTransform, center + new Vector2(-0.36f * d, 0.12f * d), center + new Vector2(0.36f * d, 0.12f * d), 3);
            Append("after first drag: Achievement " + (goal != null ? goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared : "-"));
            double t1 = EditorApplication.timeSinceStartup;
            while (EditorApplication.timeSinceStartup - t1 < 1) yield return null;
            LookSparks("one second after the drag", spark, cam);

            MonoBehaviour orbit = null;
            foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (m != null && m.GetType().Name == "OrbitCamera") orbit = m;
            FieldInfo distanceField = orbit != null ? orbit.GetType().GetField("distance", Any) : null;
            if (distanceField != null) distanceField.SetValue(orbit, CloseDistance);
            else
            {
                Vector3 ballWorld = CombCursor.BallCenter(brush);
                cam.transform.position = ballWorld + (cam.transform.position - ballWorld).normalized * CloseDistance;
            }
            Append("close: OrbitCamera distance field " + (distanceField != null));
            double t2 = EditorApplication.timeSinceStartup;
            while (EditorApplication.timeSinceStartup - t2 < 0.5) yield return null;
            c = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
            center = new Vector2(c.x, c.y);
            d = CombCursor.BallScreenDiameter(brush);
            Append("close: ball center " + center.ToString("0") + " diameter " + d.ToString("0.0"));
            yield return DragAndShoot("가까이", brush, cursor, spark, cam, fieldTransform, center + new Vector2(0.3f * d, -0.1f * d), center + new Vector2(-0.3f * d, 0.15f * d), 2);
        }
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
