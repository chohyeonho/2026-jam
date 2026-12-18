// 느낌표 길 안내(ExclaimGuideLogic)를 확인한다: 길의 획 수와 첫 획이 꼬리에서 먼 쪽인지, 판정이 맞는 빗질만 넘기는지(반대 방향, 너무 짧은 것, 다른 자리는 안 넘긴다).
// 끝의 봇 둘은 실제 장과 붓으로, 화면에 보이는 것(느낌표 자리, 방향, 길이)만 받아 빗어 정리 끝까지 빗질이 몇 번 들고 체력이 얼마 남는지 잰다. 하나는 그대로, 하나는 사람 손만큼의 오차를 넣는다.
using System.Collections.Generic;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class ExclaimGuideTests
{
    static readonly Vector3 Tail = new Vector3(0f, -0.2f, -1f).normalized;
    const float Radius = 0.35f;
    const float StartDegrees = 14f, AngleDegrees = 35f, LengthShare = 0.6f;

    [Test]
    public void Path_StartsFarFromTail_AndEveryStrokeHeadsTowardTail()
    {
        List<GuideStroke> path = ExclaimGuideLogic.Path(Tail, Radius);
        // 봇 대본과 같은 수: 띠마다 ceil(360 * sin(theta) / 붓 반지름 도).
        float bandStep = Radius * Mathf.Rad2Deg;
        int want = 0;
        for (float theta = 180f - bandStep; theta > bandStep * 0.5f; theta -= bandStep)
            want += Mathf.Max(1, Mathf.CeilToInt(360f * Mathf.Sin(theta * Mathf.Deg2Rad) / bandStep));
        Assert.AreEqual(want, path.Count);
        Assert.Greater(path.Count, 20);
        float firstFar = Vector3.Angle(path[0].from, Tail);
        Assert.Greater(firstFar, 150f, "first stroke starts " + firstFar + " degrees from the tail");
        float lastBand = 181f;
        for (int i = 0; i < path.Count; i++)
        {
            GuideStroke s = path[i];
            Assert.AreEqual(1f, s.from.magnitude, 0.0001f);
            Assert.AreEqual(1f, s.to.magnitude, 0.0001f);
            float far = Vector3.Angle(s.from, Tail);
            Assert.Less(Vector3.Angle(s.to, Tail), far, "stroke " + i + " heads toward the tail");
            Assert.LessOrEqual(far, firstFar + 0.01f, "stroke " + i);
            // 띠는 꼬리에서 먼 것부터 차례다.
            Assert.LessOrEqual(far, lastBand + 0.01f, "stroke " + i + " band order");
            lastBand = far;
            // 화면에 보이는 것(시작, 방향, 길이)으로 끝을 다시 낼 수 있다.
            Assert.Less(Vector3.Angle(ExclaimGuideLogic.End(s.from, s.Direction, s.LengthDegrees), s.to), 0.05f, "stroke " + i);
        }
    }

    [Test]
    public void Matches_OnlyAStrokeInTheGuidedPlaceDirectionAndLength()
    {
        List<GuideStroke> path = ExclaimGuideLogic.Path(Tail, Radius);
        GuideStroke g = path[path.Count / 2];
        Vector3 dir = g.Direction;
        float length = g.LengthDegrees;
        Assert.IsTrue(ExclaimGuideLogic.Matches(g.from, g.to, g.from, g.to, StartDegrees, AngleDegrees, LengthShare));
        // 조금 비킨 자리, 조금 틀어진 방향, 조금 짧거나 긴 길이는 맞는다.
        Vector3 near = ExclaimGuideLogic.End(g.from, Quaternion.AngleAxis(90f, g.from) * dir, 8f);
        Vector3 nearDir = Quaternion.AngleAxis(15f, near) * Vector3.ProjectOnPlane(dir, near).normalized;
        Assert.IsTrue(ExclaimGuideLogic.Matches(g.from, g.to, near, ExclaimGuideLogic.End(near, nearDir, length * 0.8f), StartDegrees, AngleDegrees, LengthShare));
        Assert.IsTrue(ExclaimGuideLogic.Matches(g.from, g.to, near, ExclaimGuideLogic.End(near, nearDir, length * 1.2f), StartDegrees, AngleDegrees, LengthShare));
        // 반대 방향.
        Assert.IsFalse(ExclaimGuideLogic.Matches(g.from, g.to, g.from, ExclaimGuideLogic.End(g.from, -dir, length), StartDegrees, AngleDegrees, LengthShare));
        Assert.IsFalse(ExclaimGuideLogic.Matches(g.from, g.to, g.to, g.from, StartDegrees, AngleDegrees, LengthShare));
        // 옆으로.
        Assert.IsFalse(ExclaimGuideLogic.Matches(g.from, g.to, g.from, ExclaimGuideLogic.End(g.from, Quaternion.AngleAxis(60f, g.from) * dir, length), StartDegrees, AngleDegrees, LengthShare));
        // 너무 짧다.
        Assert.IsFalse(ExclaimGuideLogic.Matches(g.from, g.to, g.from, ExclaimGuideLogic.End(g.from, dir, length * 0.3f), StartDegrees, AngleDegrees, LengthShare));
        // 다른 자리.
        Vector3 away = ExclaimGuideLogic.End(g.from, Quaternion.AngleAxis(90f, g.from) * dir, 40f);
        Vector3 awayDir = Vector3.ProjectOnPlane(dir, away).normalized;
        Assert.IsFalse(ExclaimGuideLogic.Matches(g.from, g.to, away, ExclaimGuideLogic.End(away, awayDir, length), StartDegrees, AngleDegrees, LengthShare));
    }

    [Test]
    public void Feed_AdvancesOnlyWhenTheDragCombsTheGuidedStroke()
    {
        List<GuideStroke> path = ExclaimGuideLogic.Path(Tail, Radius);
        GuideStroke g = path[3];
        Vector3 dir = g.Direction;
        Vector3 across = Quaternion.AngleAxis(90f, g.from) * dir;

        // 시작 자리를 옆으로 스치고 지나간다: 넘어가지 않는다.
        var follow = new GuideFollow();
        bool advanced = false;
        for (int i = -10; i <= 10; i++)
            advanced |= ExclaimGuideLogic.Feed(ref follow, g, true, ExclaimGuideLogic.End(g.from, across, i * 3f), StartDegrees, AngleDegrees, LengthShare);
        Assert.IsFalse(advanced, "a graze across the start");

        // 시작 자리에서 짧게 긋고 뗀다: 넘어가지 않는다.
        ExclaimGuideLogic.Feed(ref follow, g, false, Vector3.zero, StartDegrees, AngleDegrees, LengthShare);
        advanced = false;
        for (int i = 0; i <= 3; i++)
            advanced |= ExclaimGuideLogic.Feed(ref follow, g, true, ExclaimGuideLogic.End(g.from, dir, i * 2f), StartDegrees, AngleDegrees, LengthShare);
        Assert.IsFalse(advanced, "a short stroke");
        ExclaimGuideLogic.Feed(ref follow, g, false, Vector3.zero, StartDegrees, AngleDegrees, LengthShare);
        Assert.IsFalse(follow.anchored);

        // 시작 자리 조금 앞에서 눌러 시작 자리를 지나 끝까지 긋는다: 넘어간다.
        advanced = false;
        for (int i = -4; i <= 15 && !advanced; i++)
            advanced = ExclaimGuideLogic.Feed(ref follow, g, true, ExclaimGuideLogic.End(g.from, dir, i * 2f), StartDegrees, AngleDegrees, LengthShare);
        Assert.IsTrue(advanced, "a drag through the start to the end");

        // 끝에서 시작으로 거꾸로 긋는다: 넘어가지 않는다.
        follow = new GuideFollow();
        advanced = false;
        for (int i = 15; i >= -8; i--)
            advanced |= ExclaimGuideLogic.Feed(ref follow, g, true, ExclaimGuideLogic.End(g.from, dir, i * 2f), StartDegrees, AngleDegrees, LengthShare);
        Assert.IsFalse(advanced, "a backward drag");
    }

    [Test]
    public void Settings_GuideIsOnWithGenerousTolerances()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        Assert.IsTrue(settings.exclaimGuide);
        Assert.AreEqual(StartDegrees, settings.exclaimGuideStartDegrees, 0.0001f);
        Assert.AreEqual(AngleDegrees, settings.exclaimGuideAngleDegrees, 0.0001f);
        Assert.AreEqual(LengthShare, settings.exclaimGuideLengthShare, 0.0001f);
        Object.DestroyImmediate(settings);
    }

    // ---- 봇: 화면에 보이는 것(느낌표 자리, 방향, 길이)만 받아 빗는다 ----

    const int BotDragLimit = 1200;
    const float BotDragSeconds = 0.5f;
    // 사람 손의 오차: 자리(공 겉 각도) 8도까지, 방향 15도까지, 길이 20%까지. 고르게 뽑는다.
    const float HandPlaceDegrees = 8f, HandAngleDegrees = 15f, HandLengthShare = 0.2f;
    const int HandSeed = 278;

    struct BotResult
    {
        public int drags, strokes, misses, laps, pathCount, deadAt;
        public bool cleared;
        public float achievement, raw, health;
        public override string ToString() =>
            (cleared ? "클리어" : "클리어 못 함") + ", 빗질 " + drags + "번(Stroke " + strokes + "번), 안내와 안 맞아 안 넘어간 빗질 " + misses + "번, 길 " + pathCount + "획을 다 돌고 처음으로 돌아간 횟수 " + laps
            + ", 보이는 진행률 " + achievement.ToString("0.000") + ", 날것 " + raw.ToString("0.000") + ", 남는 체력 " + health.ToString("0.0")
            + (deadAt > 0 ? "(빗질 " + deadAt + "번째에 체력 0)" : "");
    }

    static float Between(System.Random random, float low, float high) => low + (high - low) * (float)random.NextDouble();

    static BotResult RunBot(bool hand)
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var ball = new GameObject("ExclaimGuideTests Bot Ball");
        var result = new BotResult();
        result.health = settings.playerHealthTotal;
        try
        {
            var field = ball.AddComponent<SphereField>();
            var brush = ball.AddComponent<HairyBallBrush>();
            var goal = ball.AddComponent<HairyBallGoal>();
            field.Init(settings);
            brush.Init(field, settings, null, null);
            goal.Init(field, null, null, settings);
            List<GuideStroke> path = ExclaimGuideLogic.Path(goal.TailDirection, settings.brushRadius);
            result.pathCount = path.Count;
            var random = new System.Random(HandSeed);
            var follow = new GuideFollow();
            int index = 0;
            while (!goal.IsCleared && result.drags < BotDragLimit && path.Count > 0)
            {
                GuideStroke guide = path[index];
                // 화면에 보이는 것: 느낌표 자리, 선의 방향, 선의 길이.
                Vector3 start = guide.from;
                Vector3 direction = guide.Direction;
                float length = guide.LengthDegrees;
                if (hand)
                {
                    Vector3 off = Quaternion.AngleAxis(Between(random, 0f, 360f), start) * direction;
                    Vector3 moved = ExclaimGuideLogic.End(start, off, Between(random, 0f, HandPlaceDegrees));
                    direction = Quaternion.AngleAxis(Between(random, -HandAngleDegrees, HandAngleDegrees), moved) * Vector3.ProjectOnPlane(direction, moved).normalized;
                    length *= Between(random, 1f - HandLengthShare, 1f + HandLengthShare);
                    start = moved;
                }
                Vector3 end = ExclaimGuideLogic.End(start, direction, length);

                // 게임의 붓처럼 붓 반지름 절반 간격으로 Stroke를 부르고, 게임의 느낌표처럼 지나간 자리마다 판정에 넣는다.
                float angle = Vector3.Angle(start, end) * Mathf.Deg2Rad;
                int steps = Mathf.Max(1, Mathf.CeilToInt(angle / Mathf.Max(settings.brushRadius * 0.5f, 1e-3f)));
                bool advanced = ExclaimGuideLogic.Feed(ref follow, guide, true, start, settings.exclaimGuideStartDegrees, settings.exclaimGuideAngleDegrees, settings.exclaimGuideLengthShare);
                Vector3 previous = start;
                for (int i = 1; i <= steps; i++)
                {
                    Vector3 current = Vector3.Slerp(start, end, i / (float)steps).normalized;
                    brush.Stroke(previous, current);
                    previous = current;
                    if (!advanced)
                        advanced = ExclaimGuideLogic.Feed(ref follow, guide, true, current, settings.exclaimGuideStartDegrees, settings.exclaimGuideAngleDegrees, settings.exclaimGuideLengthShare);
                }
                ExclaimGuideLogic.Feed(ref follow, guide, false, Vector3.zero, 0f, 0f, 0f);
                goal.Recount();
                result.strokes += steps;
                result.drags++;
                if (advanced)
                {
                    index = (index + 1) % path.Count;
                    if (index == 0) result.laps++;
                }
                else result.misses++;

                // 빗질 한 번 뒤의 체력: 지금 보이는 진행률의 왜곡 정도로 BotDragSeconds 동안 깎는다(TailGatherTests의 봇과 같은 셈).
                float level = WarpLevelLogic.Raw(settings.warpByProgress, goal.Achievement, true, goal.IsCleared, settings.warpHealthEnabled);
                result.health = PlayerHealthLogic.Drain(result.health, level, settings.warpDrainPerSecond, BotDragSeconds);
                if (result.health <= 0f && result.deadAt == 0) result.deadAt = result.drags;
            }
            result.cleared = goal.IsCleared;
            result.achievement = goal.Achievement;
            result.raw = goal.RawAchievement;
        }
        finally
        {
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(settings);
        }
        return result;
    }

    [Test]
    public void Bots_FollowingOnlyWhatTheScreenShows_ClearTheStartField()
    {
        BotResult exact = RunBot(false);
        BotResult hand = RunBot(true);
        string report = "느낌표 길 안내 봇(기본값, 빗질 번짐 켬, 클리어는 진행률로만, 빗질 한 번은 0.5초, 한도 " + BotDragLimit + "번, 허용 오차: 시작 자리 " + StartDegrees + "도, 방향 " + AngleDegrees + "도, 길이 몫 " + LengthShare + ")\n"
            + "그대로 따르는 봇: " + exact + "\n"
            + "오차 넣은 봇(자리 " + HandPlaceDegrees + "도까지, 방향 " + HandAngleDegrees + "도까지, 길이 " + (HandLengthShare * 100f) + "%까지, 씨앗 " + HandSeed + "): " + hand + "\n";
        Debug.Log(report);
        try
        {
            string folder = System.IO.Path.Combine(Application.dataPath, "..", "Logs");
            System.IO.Directory.CreateDirectory(folder);
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "bot_exclaim_guide.txt"), report);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("봇 숫자를 파일로 남기지 못했다: " + e.Message);
        }
        // 일 기록 폴더가 있는 기계에서는 거기에도 남긴다. 없으면 넘어간다.
        try
        {
            const string orderFolder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
            if (System.IO.Directory.Exists(orderFolder))
                System.IO.File.WriteAllText(System.IO.Path.Combine(orderFolder, "봇_길안내.txt"), report);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("봇 숫자를 일 기록 폴더에 남기지 못했다: " + e.Message);
        }
        // 단언은 '클리어한다'까지다. 빗질 수와 체력은 재기만 한다.
        Assert.IsTrue(exact.cleared, report);
        Assert.IsTrue(hand.cleared, report);
    }
}
