using System;
using UnityEngine;

// 판 전체 값을 담는 에셋이다. Project 창에서 Create > Game > Game Rules로 만든다.
// 값은 인스펙터에서 고친다. 컴포넌트는 이 에셋을 받아 읽기만 한다.
[CreateAssetMenu(menuName = "Game/Game Rules", fileName = "GameRules")]
public class GameRules : ScriptableObject
{
    // 출처: github.com/villesepp/UnityGameJamTemplate @16aa09c, Assets/_TopDownStarter/Scripts/Gameplay/GameTimer.cs:7 (startTime = 60f)
    [Tooltip("판이 시작될 때 타이머의 남은 시간(초)")]
    [SerializeField, Min(0f)] float startTime = 60f;

    // 출처: 같은 저장소, Assets/_TopDownStarter/Scripts/Gameplay/GameTimer.cs:9 (gameOverWhenTimeRunsOut = true)
    [Tooltip("켜면 시간이 0이 될 때 진다")]
    [SerializeField] bool loseWhenTimeRunsOut = true;

    public float StartTime => startTime;
    public bool LoseWhenTimeRunsOut => loseWhenTimeRunsOut;
}

public enum GameState { Playing, Won, Lost }

// 판이 진행 중인지, 이겼는지, 졌는지를 들고 있는 일반 C# 클래스다. 씬에 붙이지 않고 TopDownBootstrap이 만든다.
public class GameSession
{
    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;

    // 판이 끝날 때 한 번 알린다(Won 또는 Lost).
    public event Action<GameState> Changed;

    public void Win() => End(GameState.Won);
    public void Lose() => End(GameState.Lost);

    void End(GameState state)
    {
        if (State != GameState.Playing) return;
        State = state;
        Changed?.Invoke(State);
    }
}
