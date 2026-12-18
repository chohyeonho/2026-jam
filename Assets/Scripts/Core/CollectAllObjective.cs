// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Gameplay/CollectAllObjective.cs (MIT, Copyright (c) 2026 villesepp)
using UnityEngine;

// 씬의 동전을 모두 모으면 GameManager.Victory로 판을 이긴다. 동전 목록이 비어 있으면 씬에서 찾는다.
// 원본과 다른 점: 원본의 Pickup을 우리 CoinPickup으로 부른다.
public class CollectAllObjective : MonoBehaviour
{
    [Header("Objective")]
    [SerializeField] private CoinPickup[] pickups;

    [Header("Debug")]
    [SerializeField] private int remainingPickups;

    private bool objectiveCompleted;

    private void Start()
    {
        if (pickups == null || pickups.Length == 0)
        {
            pickups = FindObjectsByType<CoinPickup>(FindObjectsInactive.Exclude);
        }

        remainingPickups = pickups.Length;

        Debug.Log($"Objective started. Pickups remaining: {remainingPickups}");

        if (remainingPickups == 0)
        {
            CompleteObjective();
        }
    }

    public void RegisterPickupCollected()
    {
        if (objectiveCompleted)
            return;

        remainingPickups--;

        Debug.Log($"Pickups remaining: {remainingPickups}");

        if (remainingPickups <= 0)
        {
            CompleteObjective();
        }
    }

    private void CompleteObjective()
    {
        objectiveCompleted = true;

        Debug.Log("Objective complete.");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.Victory();
        }
        else
        {
            Debug.LogWarning("GameManager.Instance is missing.");
        }
    }
}
