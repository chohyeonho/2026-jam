// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/UI/WorldHealthBar.cs (MIT, Copyright (c) 2026 villesepp), 커밋 16aa09c3e52611fe6adddb87e8118a91aa6e2182
// 머리 위 체력 막대. 로직은 원본 그대로다.
// 원본과 다른 점: 우리 Health는 UnityEvent OnHealthChanged 대신 C# event HealthChanged를 두므로,
// AddListener/RemoveListener를 += / -= 로만 바꿨다.
using UnityEngine;

public class WorldHealthBar : MonoBehaviour
{
    [Header("Health Source")]
    [SerializeField] private Health health;

    [Header("Bar")]
    [SerializeField] private Transform fillPivot;
    [SerializeField] private GameObject barRoot;

    [Header("Visibility")]
    [SerializeField] private bool hideWhenFull = false;
    [SerializeField] private bool hideWhenDead = true;

    private void Start()
    {
        if (health == null)
        {
            health = GetComponentInParent<Health>();
        }

        if (barRoot == null)
        {
            barRoot = gameObject;
        }

        if (health == null)
        {
            Debug.LogWarning($"{nameof(WorldHealthBar)} could not find Health.");
            return;
        }

        health.HealthChanged += HandleHealthChanged;

        UpdateBar(health.CurrentHealth, health.MaxHealth);
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.HealthChanged -= HandleHealthChanged;
        }
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth)
    {
        UpdateBar(currentHealth, maxHealth);
    }

    private void UpdateBar(int currentHealth, int maxHealth)
    {
        if (fillPivot == null)
            return;

        float fillAmount = 0f;

        if (maxHealth > 0)
        {
            fillAmount = Mathf.Clamp01((float)currentHealth / maxHealth);
        }

        Vector3 scale = fillPivot.localScale;
        scale.x = fillAmount;
        fillPivot.localScale = scale;

        UpdateVisibility(currentHealth, maxHealth);
    }

    private void UpdateVisibility(int currentHealth, int maxHealth)
    {
        if (barRoot == null)
            return;

        bool shouldShow = true;

        if (hideWhenDead && currentHealth <= 0)
        {
            shouldShow = false;
        }

        if (hideWhenFull && currentHealth >= maxHealth)
        {
            shouldShow = false;
        }

        barRoot.SetActive(shouldShow);
    }
}
