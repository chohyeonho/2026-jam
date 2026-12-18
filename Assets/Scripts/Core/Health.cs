// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Gameplay/Health.cs (MIT, Copyright (c) 2026 villesepp)
using System;
using UnityEngine;

// 체력. 맞으면 줄고 회복하면 늘며, 0이 되면 Died를 알린다.
// 원본과 다른 점: 인스펙터에서 잇던 UnityEvent OnHealthChanged, OnDied를 C# event HealthChanged, Died로 바꿨다.
// UI(HealthDisplay)와 PlayerDeathHandler가 코드에서 구독한다. 최대 체력은 숫자를 두지 않고 Init으로 받는다.
public class Health : MonoBehaviour
{
    [Header("Health")]
    [Tooltip("최대 체력. TopDownBootstrap이 PlayerMoveSettings.MaxHealth로 Init해 준다.")]
    [SerializeField] private int maxHealth;
    [SerializeField] private int currentHealth;

    // (지금 체력, 최대 체력)
    public event Action<int, int> HealthChanged;
    public event Action Died;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => currentHealth <= 0;

    public void Init(int max)
    {
        maxHealth = max;
        currentHealth = maxHealth;
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        if (IsDead)
            return;

        if (amount <= 0)
            return;

        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        HealthChanged?.Invoke(currentHealth, maxHealth);
        Debug.Log($"{gameObject.name} health: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void Heal(int amount)
    {
        if (IsDead)
            return;

        if (amount <= 0)
            return;

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        HealthChanged?.Invoke(currentHealth, maxHealth);
        Debug.Log($"{gameObject.name} health: {currentHealth}/{maxHealth}");
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Die()
    {
        Debug.Log($"{gameObject.name} died.");
        Died?.Invoke();
    }
}
