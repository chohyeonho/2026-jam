// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/UI/TimerDisplay.cs (MIT, Copyright (c) 2026 villesepp)
using TMPro;
using UnityEngine;

// GameTimer의 남은 시간을 'TIME 000'으로 보이고, 경고 초 이하이면 경고 색으로 바꾼다.
// 원본과 다른 점: 경고 초와 두 색을 CoreSettings 값 에셋에서 읽고,
// UnityEvent OnTimeChanged 대신 C# event GameTimer.TimeChanged를 구독한다.
public class TimerDisplay : MonoBehaviour
{
    [Header("값 에셋")]
    [Tooltip("시간 표시 값을 담은 값 에셋. TopDownBootstrap이 Init으로 넘겨 주면 그것을 쓴다.")]
    [SerializeField] private CoreSettings settings;

    [Header("Timer Source")]
    [SerializeField] private GameTimer gameTimer;

    [Header("UI")]
    [SerializeField] private TMP_Text timerText;

    public void Init(CoreSettings coreSettings)
    {
        settings = coreSettings;
    }

    private void Start()
    {
        if (timerText == null)
        {
            timerText = GetComponent<TMP_Text>();
        }

        if (gameTimer == null)
        {
            gameTimer = FindAnyObjectByType<GameTimer>();
        }

        if (gameTimer == null)
        {
            Debug.LogWarning($"{nameof(TimerDisplay)} could not find GameTimer.");
            return;
        }

        gameTimer.TimeChanged += HandleTimeChanged;
    }

    private void OnDestroy()
    {
        if (gameTimer != null)
        {
            gameTimer.TimeChanged -= HandleTimeChanged;
        }
    }

    private void HandleTimeChanged(float remainingTime)
    {
        UpdateDisplay(remainingTime);
    }

    private void UpdateDisplay(float remainingTime)
    {
        if (timerText == null)
            return;

        int seconds = Mathf.CeilToInt(Mathf.Max(0f, remainingTime));

        timerText.text = "TIME " + seconds.ToString("000");

        timerText.color = seconds <= settings.TimerWarningThresholdSeconds
            ? settings.TimerWarningColor
            : settings.TimerNormalColor;
    }
}
