// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/UI/HealthDisplay.cs (MIT, Copyright (c) 2026 villesepp)
using TMPro;
using UnityEngine;

// 대상 Health의 체력을 'Health: 지금 / 최대'로 보인다.
// 원본과 다른 점: UnityEvent OnHealthChanged 대신 C# event Health.HealthChanged를 구독한다.
public class HealthDisplay : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Health targetHealth;

    [Header("UI")]
    [SerializeField] private TMP_Text healthText;

    private void OnEnable()
    {
        if (targetHealth != null)
        {
            targetHealth.HealthChanged += UpdateDisplay;
        }
    }

    private void OnDisable()
    {
        if (targetHealth != null)
        {
            targetHealth.HealthChanged -= UpdateDisplay;
        }
    }

    private void Start()
    {
        if (targetHealth != null)
        {
            UpdateDisplay(targetHealth.CurrentHealth, targetHealth.MaxHealth);
        }
    }

    private void UpdateDisplay(int currentHealth, int maxHealth)
    {
        if (healthText != null)
        {
            healthText.text = $"Health: {currentHealth} / {maxHealth}";
        }
    }
}
