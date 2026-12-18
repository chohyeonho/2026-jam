// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Gameplay/HealthPickup.cs (MIT, Copyright (c) 2026 villesepp)
using UnityEngine;

// 플레이어가 닿으면 체력을 채우고 소리를 낸 뒤 사라진다.
// 원본과 다른 점: 회복량과 사라지는 방식을 PickupSettings 값 에셋에서 읽는다.
[RequireComponent(typeof(Collider2D))]
public class HealthPickup : MonoBehaviour
{
    [Header("값 에셋")]
    [Tooltip("회복량과 사라지는 방식을 담은 값 에셋. TopDownBootstrap이 Init으로 넘겨 주면 그것을 쓴다.")]
    [SerializeField] private PickupSettings settings;

    [Header("Audio")]
    [SerializeField] private AudioClip healSound;

    private bool hasBeenCollected;

    public void Init(PickupSettings pickupSettings)
    {
        settings = pickupSettings;
    }

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasBeenCollected)
            return;

        if (!other.CompareTag("Player"))
            return;

        Health health = other.GetComponent<Health>();

        if (health == null)
            return;

        Collect(health);
    }

    private void Collect(Health health)
    {
        hasBeenCollected = true;

        health.Heal(settings.HealAmount);

        if (AudioManager.Instance != null && healSound != null)
        {
            AudioManager.Instance.PlaySFX(healSound);
        }

        Debug.Log($"{gameObject.name} healed {health.gameObject.name} by {settings.HealAmount}.");

        if (settings.DestroyOnPickup)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
