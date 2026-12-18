// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Gameplay/GameTimer.cs (MIT, Copyright (c) 2026 villesepp)
using System;
using UnityEngine;

// 거꾸로 세는 시계. 판이 Playing일 때만 줄고, 0이 되면 Finished를 알리고 설정에 따라 게임 오버로 보낸다.
// 원본과 다른 점: 시작 시간과 두 스위치를 CoreSettings 값 에셋에서 읽고,
// 인스펙터에서 잇던 UnityEvent OnTimeChanged, OnTimerFinished를 C# event TimeChanged, Finished로 바꿨다(UI의 TimerDisplay가 구독).
public class GameTimer : MonoBehaviour
{
    [Header("값 에셋")]
    [Tooltip("시작 시간과 시계 스위치를 담은 값 에셋. TopDownBootstrap이 Init으로 넘겨 주면 그것을 쓴다.")]
    [SerializeField] private CoreSettings settings;

    // 남은 시간(초)
    public event Action<float> TimeChanged;
    public event Action Finished;

    private float currentTime;
    private bool isRunning;
    private bool hasFinished;

    public float CurrentTime => currentTime;
    public bool IsRunning => isRunning;

    public void Init(CoreSettings coreSettings)
    {
        settings = coreSettings;
    }

    private void Awake()
    {
        currentTime = settings.StartTime;
    }

    private void Start()
    {
        TimeChanged?.Invoke(currentTime);

        if (settings.StartTimerAutomatically)
        {
            StartTimer();
        }
    }

    private void Update()
    {
        if (!isRunning)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != GameState.Playing)
            return;

        currentTime -= Time.deltaTime;
        currentTime = Mathf.Max(currentTime, 0f);

        TimeChanged?.Invoke(currentTime);

        if (currentTime <= 0f && !hasFinished)
        {
            FinishTimer();
        }
    }

    public void StartTimer()
    {
        if (hasFinished)
            return;

        isRunning = true;
    }

    public void StopTimer()
    {
        isRunning = false;
    }

    public void ResetTimer()
    {
        currentTime = settings.StartTime;
        hasFinished = false;
        isRunning = false;

        TimeChanged?.Invoke(currentTime);
    }

    private void FinishTimer()
    {
        hasFinished = true;
        isRunning = false;

        Debug.Log("Timer finished.");
        Finished?.Invoke();

        if (settings.GameOverWhenTimeRunsOut && GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }
}
