/// <summary>
/// 점수를 모으는 작은 순수 C# 클래스. Unity에 기대지 않아 EditMode 시험으로 바로 확인할 수 있다.
/// </summary>
public class Score
{
    public int Total { get; private set; }

    /// <summary>점수를 더한다. 0보다 작은 값은 받지 않는다.</summary>
    public void Add(int points)
    {
        if (points < 0)
        {
            throw new System.ArgumentOutOfRangeException(nameof(points), points, "더할 점수는 0 이상이어야 한다.");
        }

        Total += points;
    }

    /// <summary>점수를 0으로 되돌린다.</summary>
    public void Reset()
    {
        Total = 0;
    }
}
