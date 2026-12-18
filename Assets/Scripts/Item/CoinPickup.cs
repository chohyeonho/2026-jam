// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Gameplay/Pickup.cs (MIT, Copyright (c) 2026 villesepp)
using UnityEngine;

// 플레이어가 닿으면 점수를 더하고, 모두 모으기 목표에 알리고, 소리를 낸 뒤 사라진다. 원본은 CoinPickup 프리팹에 붙은 Pickup이다.
// 원본과 다른 점: 클래스 이름을 Pickup에서 CoinPickup으로 바꿨고, 점수와 사라지는 방식을 PickupSettings 값 에셋에서 읽는다.
[RequireComponent(typeof(Collider2D))]
public class CoinPickup : MonoBehaviour
{
    [Header("값 에셋")]
    [Tooltip("점수와 사라지는 방식을 담은 값 에셋. TopDownBootstrap이 Init으로 넘겨 주면 그것을 쓴다.")]
    [SerializeField] private PickupSettings settings;

    [Header("Objective")]
    [SerializeField] private CollectAllObjective collectAllObjective;

    [Header("Audio")]
    [SerializeField] private AudioClip pickupSound;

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

        Collect();
    }

    private void Collect()
    {
        hasBeenCollected = true;

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(settings.CoinScoreValue);
        }
        else
        {
            Debug.LogWarning("ScoreManager.Instance is missing.");
        }

        if (collectAllObjective != null)
        {
            collectAllObjective.RegisterPickupCollected();
        }

        if (AudioManager.Instance != null && pickupSound != null)
        {
            AudioManager.Instance.PlaySFX(pickupSound);
        }

        Debug.Log($"{gameObject.name} collected.");

        if (settings.CoinDestroyOnPickup)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
