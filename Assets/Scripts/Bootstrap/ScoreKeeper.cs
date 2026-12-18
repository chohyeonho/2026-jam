using System;

// 점수를 들고 있는 일반 C# 클래스다. 씬에 붙이지 않고 SceneBootstrap이 만든다.
public class ScoreKeeper
{
    public int Score { get; private set; }

    // 점수가 바뀔 때마다 새 점수를 알린다.
    public event Action<int> Changed;

    public void Add(int points)
    {
        Score += points;
        Changed?.Invoke(Score);
    }
}
