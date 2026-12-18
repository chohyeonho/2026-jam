// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Gameplay/ScoreManager.cs (MIT, Copyright (c) 2026 villesepp)
using System;
using UnityEngine;

// 판의 점수를 하나 쥐고 더하거나 0으로 되돌린다. 원본은 Core 프리팹에 붙는다.
// 원본과 다른 점: 인스펙터에서 잇던 UnityEvent OnScoreChanged를 C# event ScoreChanged로 바꿨다(UI의 ScoreDisplay가 구독).
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [Header("Score")]
    [SerializeField] private int score;

    // (새 점수)
    public event Action<int> ScoreChanged;

    public int Score => score;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        ScoreChanged?.Invoke(score);
    }

    public void AddScore(int amount)
    {
        if (amount <= 0)
            return;

        score += amount;

        Debug.Log($"Score: {score}");
        ScoreChanged?.Invoke(score);
    }

    public void ResetScore()
    {
        score = 0;
        ScoreChanged?.Invoke(score);
    }
}
