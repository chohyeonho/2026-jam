// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/UI/ScoreDisplay.cs (MIT, Copyright (c) 2026 villesepp)
using TMPro;
using UnityEngine;

// ScoreManager의 점수를 0을 채운 자리 수로 보이고, 오를 때는 굴려 올린다.
// 원본과 다른 점: 앞글, 자리 수, 굴리는 빠르기, 내려갈 때 바로 보일지를 CoreSettings 값 에셋에서 읽고,
// UnityEvent OnScoreChanged 대신 C# event ScoreManager.ScoreChanged를 구독한다.
public class ScoreDisplay : MonoBehaviour
{
    [Header("값 에셋")]
    [Tooltip("점수 표시 값을 담은 값 에셋. TopDownBootstrap이 Init으로 넘겨 주면 그것을 쓴다.")]
    [SerializeField] private CoreSettings settings;

    [Header("Score Source")]
    [SerializeField] private ScoreManager scoreManager;

    [Header("UI")]
    [SerializeField] private TMP_Text scoreText;

    private int targetScore;
    private float displayedScore;

    public void Init(CoreSettings coreSettings)
    {
        settings = coreSettings;
    }

    private void Start()
    {
        if (scoreText == null)
        {
            scoreText = GetComponent<TMP_Text>();
        }

        if (scoreManager == null)
        {
            scoreManager = ScoreManager.Instance;
        }

        if (scoreManager == null)
        {
            Debug.LogWarning($"{nameof(ScoreDisplay)} could not find ScoreManager.");
            return;
        }

        scoreManager.ScoreChanged += HandleScoreChanged;

        targetScore = scoreManager.Score;
        displayedScore = targetScore;

        UpdateText();
    }

    private void Update()
    {
        if (Mathf.RoundToInt(displayedScore) == targetScore)
            return;

        displayedScore = Mathf.MoveTowards(
            displayedScore,
            targetScore,
            settings.ScorePointsPerSecond * Time.unscaledDeltaTime
        );

        UpdateText();
    }

    private void OnDestroy()
    {
        if (scoreManager != null)
        {
            scoreManager.ScoreChanged -= HandleScoreChanged;
        }
    }

    private void HandleScoreChanged(int newScore)
    {
        if (settings.ScoreSnapDownwardChanges && newScore < targetScore)
        {
            displayedScore = newScore;
        }

        targetScore = newScore;

        UpdateText();
    }

    private void UpdateText()
    {
        if (scoreText == null)
            return;

        int roundedScore = Mathf.RoundToInt(displayedScore);
        roundedScore = Mathf.Max(0, roundedScore);

        scoreText.text = settings.ScorePrefix + roundedScore.ToString($"D{settings.ScoreMinimumDigits}");
    }
}
