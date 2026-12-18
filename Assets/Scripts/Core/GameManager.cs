// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Core/GameManager.cs (MIT, Copyright (c) 2026 villesepp)
using System;
using UnityEngine;

public enum GameState
{
    Booting,
    MainMenu,
    Playing,
    Paused,
    GameOver,
    Victory
}

// 판 상태(GameState)를 하나 쥐고 바꾼다. 멈춤, 게임 오버, 승리에서는 Time.timeScale을 0으로 둔다.
// 원본과 다른 점: 인스펙터에서 잇던 UnityEvent OnGameStateChanged를 C# event StateChanged로 바꿨다(UI의 GameOverUI, VictoryUI가 구독).
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public GameState CurrentState { get; private set; } = GameState.Booting;

    // (이전 상태, 새 상태)
    public event Action<GameState, GameState> StateChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SetState(GameState newState)
    {
        if (CurrentState == newState)
            return;

        GameState oldState = CurrentState;
        CurrentState = newState;

        Debug.Log($"Game state changed: {oldState} -> {CurrentState}");

        StateChanged?.Invoke(oldState, CurrentState);
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        SetState(GameState.Playing);
    }

    public void PauseGame()
    {
        if (CurrentState != GameState.Playing)
            return;

        Time.timeScale = 0f;
        SetState(GameState.Paused);
    }

    public void ResumeGame()
    {
        if (CurrentState != GameState.Paused)
            return;

        Time.timeScale = 1f;
        SetState(GameState.Playing);
    }

    public void GameOver()
    {
        Time.timeScale = 0f;
        SetState(GameState.GameOver);
    }

    public void Victory()
    {
        Time.timeScale = 0f;
        SetState(GameState.Victory);
    }
}
