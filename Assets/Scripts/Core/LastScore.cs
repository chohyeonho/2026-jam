using UnityEngine;

/// <summary>
/// 씬을 넘어 마지막 점수를 들고 가는 곳. 게임 씬이 끝날 때 Set으로 담고, 결과 씬이 Value로 읽는다.
/// 디스크에 저장하지 않는다. 게임을 끄면 사라진다.
/// </summary>
public static class LastScore
{
    public static int Value { get; private set; }

    public static void Set(int score) => Value = score;

    public static void Clear() => Value = 0;

    // 플레이를 새로 시작할 때 지난 플레이의 점수가 남지 않게 한다(도메인 다시 읽기를 끈 경우).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Clear();
}
