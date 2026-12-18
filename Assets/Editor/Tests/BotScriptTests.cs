// 임시 재기(order 290): 지금의 값 자산(BallCatSettings)으로 봇이 털난 공을 정리 끝까지 빗을 수 있는지 대본 넷으로 잰다. 실패시키지 않고 숫자만 낸다.
// 값 자산은 복사본(Object.Instantiate)만 고친다. 자산 파일은 바뀌지 않는다.
using System;
using System.Collections.Generic;
using System.Text;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class BotScriptTests
{
    const int DragLimit = 1200;
    const float HalfDegrees = 15f;
    const float SecondsPerDrag = 0.5f;
    const string SettingsPath = "Assets/ScriptableObjects/HairyBall/BallCatSettings.asset";
    const string OutPath = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\봇대본_0400.txt";

    enum Script { Next, FarFirst, MidFirst, NearFirst }

    static string NameOf(Script s) =>
        s == Script.Next ? "(가) 느낌표 따라" : s == Script.FarFirst ? "(나) 먼 띠부터" : s == Script.MidFirst ? "(다) 가운데 띠부터" : "(라) 가까운 띠부터";

    static Vector3 OnBall(Vector3 tail, float theta, float phi)
    {
        Vector3 side = Vector3.Cross(tail, Vector3.up).normalized;
        Vector3 other = Vector3.Cross(tail, side).normalized;
        float t = theta * Mathf.Deg2Rad, p = phi * Mathf.Deg2Rad;
        return (tail * Mathf.Cos(t) + (side * Mathf.Cos(p) + other * Mathf.Sin(p)) * Mathf.Sin(t)).normalized;
    }

    // TailGatherTests.Drag 와 같다: 방위 phi에서 꼬리 쪽으로 thetaFrom에서 thetaTo까지, 붓 반지름 절반 간격으로 Stroke.
    static void Drag(HairyBallBrush brush, HairyBallGoal goal, HairyBallSettings settings, float thetaFrom, float thetaTo, float phi)
    {
        Vector3 tail = goal.TailDirection;
        Vector3 a = OnBall(tail, Mathf.Clamp(thetaFrom, 2f, 178f), phi);
        Vector3 b = OnBall(tail, Mathf.Clamp(thetaTo, 2f, 178f), phi);
        float angle = Vector3.Angle(a, b) * Mathf.Deg2Rad;
        int steps = Mathf.Max(1, Mathf.CeilToInt(angle / Mathf.Max(settings.brushRadius * 0.5f, 1e-3f)));
        Vector3 previous = a;
        for (int i = 1; i <= steps; i++)
        {
            Vector3 current = Vector3.Slerp(a, b, i / (float)steps).normalized;
            brush.Stroke(previous, current);
            previous = current;
        }
        goal.Recount();
    }

    class Run
    {
        public HairyBallSettings settings;
        public HairyBallBrush brush;
        public HairyBallGoal goal;
        public int drags;
        public float health, level;
        public int deadAt = -1;
        public float healthAtClear = -1f;
        public List<float> every100 = new List<float>();

        public bool Going => !goal.IsCleared && drags < DragLimit;

        public void One(float theta, float phi)
        {
            Drag(brush, goal, settings, theta + HalfDegrees, theta - HalfDegrees, phi);
            drags++;
            float raw = WarpLevelLogic.Raw(settings.warpByProgress, goal.Achievement, true, goal.IsCleared, settings.warpHealthEnabled);
            level = WarpLevelLogic.Follow(level, raw, settings.warpFollowSeconds, SecondsPerDrag);
            health = PlayerHealthLogic.Drain(health, level, settings.warpDrainPerSecond, SecondsPerDrag);
            if (health <= 0f && deadAt < 0) deadAt = drags;
            if (goal.IsCleared && healthAtClear < 0f) healthAtClear = health;
            if (drags % 100 == 0) every100.Add(goal.Achievement);
        }
    }

    static HairyBallSettings LoadCopy(out bool fromAsset)
    {
        var asset = AssetDatabase.LoadAssetAtPath<HairyBallSettings>(SettingsPath);
        fromAsset = asset != null;
        return fromAsset ? UnityEngine.Object.Instantiate(asset) : ScriptableObject.CreateInstance<HairyBallSettings>();
    }

    static string RunScript(Script script, Action<HairyBallSettings> change, out bool cleared, out int drags)
    {
        HairyBallSettings settings = LoadCopy(out _);
        change?.Invoke(settings);
        var ball = new GameObject("BotScriptTests Ball");
        var sb = new StringBuilder();
        cleared = false;
        drags = 0;
        try
        {
            var field = ball.AddComponent<SphereField>();
            var brush = ball.AddComponent<HairyBallBrush>();
            var goal = ball.AddComponent<HairyBallGoal>();
            field.Init(settings);
            brush.Init(field, settings, null, null);
            goal.Init(field, null, null, settings);
            Vector3 tail = goal.TailDirection;
            float bandStep = settings.brushRadius * Mathf.Rad2Deg;
            var run = new Run { settings = settings, brush = brush, goal = goal, health = settings.playerHealthTotal };

            if (script == Script.Next)
            {
                int lastRegion = -1, repeats = 0;
                while (run.Going && goal.TryGetNextRegion(out Vector3 center))
                {
                    repeats = goal.NextRegion == lastRegion ? repeats + 1 : 0;
                    lastRegion = goal.NextRegion;
                    float theta = Vector3.Angle(center, tail);
                    Vector3 side = Vector3.Cross(tail, Vector3.up).normalized;
                    Vector3 other = Vector3.Cross(tail, side).normalized;
                    float phi = Mathf.Atan2(Vector3.Dot(center, other), Vector3.Dot(center, side)) * Mathf.Rad2Deg;
                    float shift = repeats % 3 == 1 ? 10f : repeats % 3 == 2 ? -10f : 0f;
                    phi += shift / Mathf.Max(Mathf.Sin(theta * Mathf.Deg2Rad), 0.2f);
                    run.One(theta, phi);
                }
            }
            else
            {
                var bands = new List<float>();
                for (float theta = 180f - bandStep; theta > bandStep * 0.5f; theta -= bandStep) bands.Add(theta);
                if (script == Script.NearFirst) bands.Reverse();
                else if (script == Script.MidFirst) bands.Sort((x, y) => Mathf.Abs(x - 90f).CompareTo(Mathf.Abs(y - 90f)));
                for (int pass = 0; run.Going; pass++)
                {
                    foreach (float theta in bands)
                    {
                        int around = Mathf.Max(1, Mathf.CeilToInt(360f * Mathf.Sin(theta * Mathf.Deg2Rad) / bandStep));
                        for (int k = 0; k < around && run.Going; k++)
                            run.One(theta, 360f * (k + (pass % 2) * 0.5f) / around);
                        if (!run.Going) break;
                    }
                }
            }

            cleared = goal.IsCleared;
            drags = run.drags;
            int left = 0;
            float lowest = 1f;
            var leftList = new StringBuilder();
            if (!cleared)
                for (int r = 0; r < goal.RegionCount; r++)
                    if (!goal.IsRegionCombed(r))
                    {
                        left++;
                        lowest = Mathf.Min(lowest, goal.RegionShare(r));
                        leftList.Append(" [구역 " + r + " 비율 " + goal.RegionShare(r).ToString("0.000") + " 꼬리에서 " + Vector3.Angle(goal.RegionCenter(r), tail).ToString("0") + "도]");
                    }
            sb.Append(NameOf(script) + ": " + (cleared ? "클리어" : "못 끝냄") + ", 빗질 " + run.drags + "번, 달성도 " + goal.Achievement.ToString("0.000"));
            if (!cleared) sb.Append(", 못 넘은 구역 " + left + "개(가장 낮은 비율 " + lowest.ToString("0.000") + "):" + leftList);
            sb.Append("\n    100번마다 달성도:");
            foreach (float a in run.every100) sb.Append(" " + a.ToString("0.000"));
            sb.Append("\n    체력(빗질 한 번 0.5초): ");
            if (run.deadAt >= 0) sb.Append("빗질 " + run.deadAt + "번째에 0" + (cleared ? " (클리어는 " + run.drags + "번째라 그 전에 게임오버)" : ""));
            else sb.Append("끝에 " + run.health.ToString("0.0") + " 남음 / " + settings.playerHealthTotal.ToString("0"));
        }
        catch (Exception e)
        {
            sb.Append(NameOf(script) + ": 예외 " + e);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(ball);
            UnityEngine.Object.DestroyImmediate(settings);
        }
        return sb.ToString();
    }

    [Test]
    public void Bot_FourScripts_SpillOnAndOff()
    {
        var report = new StringBuilder();
        HairyBallSettings probe = LoadCopy(out bool fromAsset);
        report.AppendLine("봇 대본 재기. 값: " + (fromAsset ? SettingsPath : "자산 못 읽음, 코드 기본값")
            + " combSpill " + probe.combSpill + " reach " + probe.combSpillReach + " strength " + probe.combSpillStrength + " side " + probe.combSpillSideRatio
            + " brushRadius " + probe.brushRadius + " brushStrength " + probe.brushStrength + " regionShare " + probe.gatherRegionShare
            + " regionCount " + probe.gatherRegionCount + " angle " + probe.gatherAngleDegrees + " tangleTie " + probe.gatherTangleTie
            + " subdiv " + probe.icosphereSubdivisions + " health " + probe.playerHealthTotal + " drain " + probe.warpDrainPerSecond + " warpHealth " + probe.warpHealthEnabled);
        UnityEngine.Object.DestroyImmediate(probe);
        var all = new[] { Script.Next, Script.FarFirst, Script.MidFirst, Script.NearFirst };
        try
        {
            report.AppendLine("== 번짐 켬 ==");
            foreach (Script s in all) report.AppendLine(RunScript(s, x => x.combSpill = true, out _, out _));
            report.AppendLine("== 번짐 끔 ==");
            foreach (Script s in all) report.AppendLine(RunScript(s, x => x.combSpill = false, out _, out _));

            var variants = new List<KeyValuePair<string, Action<HairyBallSettings>>>
            {
                new KeyValuePair<string, Action<HairyBallSettings>>("combSpillStrength 0.15", x => { x.combSpill = true; x.combSpillStrength = 0.15f; }),
                new KeyValuePair<string, Action<HairyBallSettings>>("combSpillReach 1.0", x => { x.combSpill = true; x.combSpillReach = 1f; }),
                new KeyValuePair<string, Action<HairyBallSettings>>("gatherRegionShare 0.5", x => { x.combSpill = true; x.gatherRegionShare = 0.5f; }),
                new KeyValuePair<string, Action<HairyBallSettings>>("gatherRegionShare 0.55", x => { x.combSpill = true; x.gatherRegionShare = 0.55f; }),
                new KeyValuePair<string, Action<HairyBallSettings>>("combSpillStrength 0.2", x => { x.combSpill = true; x.combSpillStrength = 0.2f; }),
                new KeyValuePair<string, Action<HairyBallSettings>>("combSpillSideRatio 0.25", x => { x.combSpill = true; x.combSpillSideRatio = 0.25f; }),
            };
            foreach (var v in variants)
            {
                report.AppendLine("== 번짐 켬, " + v.Key + " ==");
                report.AppendLine(RunScript(Script.Next, v.Value, out _, out _));
                report.AppendLine(RunScript(Script.FarFirst, v.Value, out _, out _));
            }
        }
        finally
        {
            string text = report.ToString();
            Debug.Log(text);
            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(OutPath));
                System.IO.File.WriteAllText(OutPath, text, new UTF8Encoding(false));
            }
            catch (Exception e)
            {
                Debug.Log("봇대본 파일 못 씀: " + e.Message);
            }
        }
        Assert.Pass();
    }
}
