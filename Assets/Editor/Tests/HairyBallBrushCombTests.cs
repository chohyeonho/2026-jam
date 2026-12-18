// HairyBallBrush: 털이 뾰족하게 솟는 지점은 손으로 잡아 옮기지 않고, 빗질(Stroke)만으로 옮겨 간다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class HairyBallBrushCombTests
{
    GameObject ball;
    HairyBallSettings settings;
    SphereField field;
    ZeroFinder finder;
    HairyBallBrush brush;

    [SetUp]
    public void SetUp()
    {
        settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        ball = new GameObject("Ball For Test");
        field = ball.AddComponent<SphereField>();
        finder = ball.AddComponent<ZeroFinder>();
        brush = ball.AddComponent<HairyBallBrush>();
        field.Init(settings);
        finder.Init(field, settings);
        brush.Init(field, settings, null, null);
        finder.FindZeros();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(ball);
        Object.DestroyImmediate(settings);
    }

    // at에서 가장 가까운, 지수가 0이 아닌 영점까지의 각(도). 없으면 180.
    float NearestSpikeDegrees(Vector3 at)
    {
        float best = 180f;
        var zeros = finder.Zeros;
        for (int i = 0; i < zeros.Count; i++)
        {
            if (zeros[i].index == 0) continue;
            best = Mathf.Min(best, Vector3.Angle(at, zeros[i].position));
        }
        return best;
    }

    [Test]
    public void 처음에는_솟는_지점이_처음_장의_축_끝에_있다()
    {
        Vector3 pole = settings.fieldAxis.normalized;
        Assert.Less(NearestSpikeDegrees(pole), 5f);
    }

    [Test]
    public void 솟는_지점_위를_여러_번_빗으면_그_지점이_그_자리를_떠나_옮겨_간다()
    {
        Vector3 pole = settings.fieldAxis.normalized;
        // 축 끝의 접선 방향 하나를 빗는 쪽으로 잡는다.
        Vector3 side = Vector3.Cross(pole, Mathf.Abs(pole.x) < 0.9f ? Vector3.right : Vector3.up).normalized;

        // 지점을 가로질러 같은 쪽으로 여섯 번 빗는다(한 번에 0.1 라디안씩, -0.3에서 +0.3까지).
        for (int pass = 0; pass < 6; pass++)
        {
            Vector3 previous = (pole - 0.3f * side).normalized;
            for (int step = -2; step <= 3; step++)
            {
                Vector3 current = (pole + 0.1f * step * side).normalized;
                brush.Stroke(previous, current);
                previous = current;
            }
        }
        finder.FindZeros();

        // 빗은 자리의 털은 빗은 쪽으로 누워 0이 아니니, 지점은 처음 자리에 남지 않는다.
        Assert.Greater(field.Evaluate(pole).magnitude, 0.1f);
        float moved = NearestSpikeDegrees(pole);
        Assert.Greater(moved, 8f, "빗은 뒤에도 지점이 처음 자리에 있다");
        // 사라진 것이 아니라 붓이 닿은 둘레로 옮겨 간 것이다.
        Assert.Less(moved, 60f, "지점이 붓 둘레가 아닌 먼 곳에만 있다");
    }

    [Test]
    public void 지점에서_먼_곳을_빗으면_지점은_그_자리에_있다()
    {
        Vector3 pole = settings.fieldAxis.normalized;
        Vector3 side = Vector3.Cross(pole, Mathf.Abs(pole.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
        // 축 끝에서 90도 떨어진 적도 위를, 처음 털결(축 둘레로 도는 쪽)대로 짧게 빗는다.
        Vector3 from = side;
        Vector3 to = (side + 0.1f * Vector3.Cross(pole, side)).normalized;
        brush.Stroke(from, to);
        finder.FindZeros();
        Assert.Less(NearestSpikeDegrees(pole), 5f);
    }
}
