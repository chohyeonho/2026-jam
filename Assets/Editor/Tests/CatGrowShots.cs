// order 278 temp check, branch tgrow only, never merged.
// The way of shooting follows origin/tspark3 (fe8d951) Assets/Editor/Tests/CombSparkShots.cs of this repository.
// call: unity-test <worktree> EditMode CatGrowShots TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class CatGrowShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "커지기";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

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

    static void SetProgress(HairyBallGoal goal, float v)
    {
        PropertyInfo p = typeof(HairyBallGoal).GetProperty("Progress", Any);
        MethodInfo set = p != null ? p.GetSetMethod(true) : null;
        if (set != null) set.Invoke(goal, new object[] { v });
        try
        {
            FieldInfo e = typeof(HairyBallGoal).GetField("ProgressChanged", Any);
            Action<float> d = e != null ? e.GetValue(goal) as Action<float> : null;
            if (d != null) d(v);
        }
        catch (Exception) { }
    }

    static bool Local(Camera cam, Transform fieldTransform, Vector2 at, out Vector3 local)
    {
        local = Vector3.zero;
        Ray ray = cam.ScreenPointToRay(new Vector3(at.x, at.y, 0f));
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f)) return false;
        Vector3 p = fieldTransform.InverseTransformPoint(hit.point);
        if (p.sqrMagnitude < 1e-12f) return false;
        local = p.normalized;
        return true;
    }

    [UnityTest]
    public IEnumerator GrowShots()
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
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        OrbitCamera orbit = UnityEngine.Object.FindFirstObjectByType<OrbitCamera>();
        SpikeExclaim exclaim = UnityEngine.Object.FindFirstObjectByType<SpikeExclaim>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " camera=" + (cam != null) + " goal=" + (goal != null) + " orbit=" + (orbit != null)
            + " exclaim=" + (exclaim != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (cursor != null && brush != null && cam != null && goal != null)
        {
            HairyBallSettings settings = brush.Settings;
            Append("settings " + settings.name + " catGrowEnabled " + settings.catGrowEnabled + " full " + settings.catGrowFullScale + " steepness " + settings.catGrowSteepness
                + " brushRadius(rad on the ball) " + settings.brushRadius.ToString("0.0000"));
            FieldInfo f = typeof(HairyBallBrush).GetField("field", Any);
            Component sphere = f != null ? f.GetValue(brush) as Component : null;
            Transform fieldTransform = sphere != null ? sphere.transform : brush.transform;
            Vector2 comb = new Vector2(Mathf.Round(Screen.width * 0.40f), Mathf.Round(Screen.height * 0.58f));
            const float DragPixels = 200f;

            string[] names = { "0", "50", "90", "100" };
            float[] values = { 0f, 0.5f, 0.9f, 1f };
            for (int s = 0; s < names.Length; s++)
            {
                float want = CatGrowLogic.Scale(values[s], settings.catGrowEnabled, settings.catGrowFullScale, settings.catGrowSteepness);
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        SetProgress(goal, values[s]);
                        cursor.PlaceForCheck(comb, Vector2.zero);
                        yield return NextFrame();
                    }
                    float got = orbit != null ? orbit.GrowScale : -1f;
                    if (Mathf.Abs(got - want) <= 0.01f) break;
                    Append(names[s] + ": GrowScale " + got.ToString("0.000") + " is not " + want.ToString("0.000") + " (the goal counts again each frame), so the goal component is turned off and the value set again");
                    goal.enabled = false;
                }
                SetProgress(goal, values[s]);
                cursor.PlaceForCheck(comb, Vector2.zero);
                yield return NextFrame();

                Vector3 c = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
                float d = CombCursor.BallScreenDiameter(brush);
                Vector2 combSize = cursor.CombRect != null ? cursor.CombRect.sizeDelta : Vector2.zero;
                Vector2 combAt = cursor.CombRect != null ? cursor.CombRect.anchoredPosition : Vector2.zero;
                Image mark = exclaim != null ? exclaim.GetComponentInChildren<Image>(true) : null;
                Append("shot " + names[s] + ": Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared
                    + " | scale(GrowScale) " + (orbit != null ? orbit.GrowScale.ToString("0.000") : "-") + " expected " + want.ToString("0.000")
                    + " | ball screen radius px " + (d * 0.5f).ToString("0.0") + " center " + new Vector2(c.x, c.y).ToString("0")
                    + " camera to ball " + (cam.transform.position - CombCursor.BallCenter(brush)).magnitude.ToString("0.000")
                    + " | comb picture px " + combSize.ToString("0") + " PixelScale " + cursor.PixelScale + " at " + combAt.ToString("0")
                    + " | exclaim " + (mark != null ? "shown " + mark.enabled + " px " + mark.rectTransform.sizeDelta.ToString("0") : "none"));

                // The same screen drag (DragPixels to the right from the comb) and what it covers on the cat's body (unit ball).
                if (Local(cam, fieldTransform, comb, out Vector3 a) && Local(cam, fieldTransform, comb + new Vector2(DragPixels, 0f), out Vector3 b))
                {
                    float theta = Vector3.Angle(a, b) * Mathf.Deg2Rad;
                    float rho = settings.brushRadius;
                    float cap = 2f * Mathf.PI * (1f - Mathf.Cos(rho));
                    float swept = 2f * Mathf.Sin(rho) * theta + cap;
                    Append("drag " + names[s] + ": " + DragPixels.ToString("0") + " px on screen = " + (theta * Mathf.Rad2Deg).ToString("0.00") + " deg on the body"
                        + " | one stroke covers (brush cap, body area on the unit ball) " + cap.ToString("0.0000")
                        + " | the whole drag covers " + swept.ToString("0.0000")
                        + " | px needed for 30 deg on the body " + (theta > 1e-5f ? (DragPixels * 30f * Mathf.Deg2Rad / theta).ToString("0") : "-"));
                }
                else Append("drag " + names[s] + ": the comb or the drag end is off the ball");

                if (File.Exists(Shot(names[s]))) File.Delete(Shot(names[s]));
                ScreenCapture.CaptureScreenshot(Shot(names[s]));
                for (int w = 0; w < 300 && !File.Exists(Shot(names[s])); w++) yield return null;
                Append("shot " + names[s] + ": exists " + File.Exists(Shot(names[s])) + " frame " + Time.frameCount + " Screen " + Screen.width + "x" + Screen.height);
                for (int w = 0; w < 4; w++) yield return null;
            }
        }
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
