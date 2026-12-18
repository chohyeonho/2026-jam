// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Player/PauseInput.cs (MIT, Copyright (c) 2026 villesepp)
using UnityEngine;
using UnityEngine.InputSystem;

// Pause 입력(TopDownControls.inputactions의 Player/Pause)이 오면 판을 멈추거나 다시 돌린다.
// 원본과 다른 점: 튜토리얼을 베끼지 않아 원본 PauseInput.cs:29-30의 TutorialManager.IsTutorialPanelOpen 검사를 뺐다.
public class PauseInput : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference pauseAction;

    private void OnEnable()
    {
        if (pauseAction != null)
        {
            pauseAction.action.Enable();
            pauseAction.action.performed += OnPausePerformed;
        }
    }

    private void OnDisable()
    {
        if (pauseAction != null)
        {
            pauseAction.action.performed -= OnPausePerformed;
            pauseAction.action.Disable();
        }
    }

    private void OnPausePerformed(InputAction.CallbackContext context)
    {
        if (GameManager.Instance == null)
            return;

        if (GameManager.Instance.CurrentState == GameState.Playing)
        {
            GameManager.Instance.PauseGame();
        }
        else if (GameManager.Instance.CurrentState == GameState.Paused)
        {
            GameManager.Instance.ResumeGame();
        }
    }
}
