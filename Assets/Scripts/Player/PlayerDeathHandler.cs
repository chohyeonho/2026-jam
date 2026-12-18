// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Player/PlayerDeathHandler.cs (MIT, Copyright (c) 2026 villesepp)
using UnityEngine;

// 플레이어의 Health가 Died를 알리면 게임 오버로 보낸다.
// 원본과 다른 점: UnityEvent OnDied.AddListener 대신 C# event Died를 구독한다.
[RequireComponent(typeof(Health))]
public class PlayerDeathHandler : MonoBehaviour
{
    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        health.Died += HandleDeath;
    }

    private void OnDisable()
    {
        health.Died -= HandleDeath;
    }

    private void HandleDeath()
    {
        Debug.Log("Player death handled.");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
        else
        {
            Debug.LogWarning("GameManager.Instance is missing.");
        }
    }
}
