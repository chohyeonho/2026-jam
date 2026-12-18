// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/UI/GameOverUI.cs (MIT, Copyright (c) 2026 villesepp)
using System.Collections;
using UnityEngine;

// 판 상태가 GameOver이면 게임 오버 판을 켜고, 아니면 끈다.
// 원본과 다른 점: UnityEvent OnGameStateChanged 대신 C# event GameManager.StateChanged를 구독한다.
// 원본의 OnRestartClicked, OnMainMenuClicked는 SceneLoader(와 그것이 부르는 SceneTransition)를 아직 베끼지 않아 빼 두었다. SceneLoader를 베낄 때 원본 GameOverUI.cs:87-101 그대로 되살린다.
public class GameOverUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject gameOverPanel;

    private bool isSubscribed;

    private void OnEnable()
    {
        StartCoroutine(SubscribeWhenReady());
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private IEnumerator SubscribeWhenReady()
    {
        while (GameManager.Instance == null)
        {
            yield return null;
        }

        Subscribe();
        Refresh(GameManager.Instance.CurrentState);
    }

    private void Subscribe()
    {
        if (isSubscribed)
            return;

        GameManager.Instance.StateChanged += HandleGameStateChanged;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed)
            return;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged -= HandleGameStateChanged;
        }

        isSubscribed = false;
    }

    private void HandleGameStateChanged(GameState oldState, GameState newState)
    {
        Refresh(newState);
    }

    private void Refresh(GameState state)
    {
        if (state == GameState.GameOver)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }

    public void Show()
    {
        if (gameOverPanel != null && !gameOverPanel.activeSelf)
        {
            gameOverPanel.SetActive(true);
        }
    }

    public void Hide()
    {
        if (gameOverPanel != null && gameOverPanel.activeSelf)
        {
            gameOverPanel.SetActive(false);
        }
    }
}
