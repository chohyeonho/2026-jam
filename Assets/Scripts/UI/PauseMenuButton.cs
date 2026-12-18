// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/UI/PauseMenuButton.cs (MIT, Copyright (c) 2026 villesepp)
using UnityEngine;

// 화면의 멈춤 단추가 누르면 판이 Playing일 때 GameManager.PauseGame을 부른다. 원본 그대로다.
public class PauseMenuButton : MonoBehaviour
{
    public void OnPauseButtonClicked()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is missing");
            return;
        }

        if (GameManager.Instance.CurrentState == GameState.Playing)
        {
            GameManager.Instance.PauseGame();
        }
    }
}
