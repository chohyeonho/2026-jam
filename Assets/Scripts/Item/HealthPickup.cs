using System;
using UnityEngine;

// 플레이어가 닿으면 체력을 채우고 사라지는 아이템이다. 주워지면 Collected로 알린다.
// 값은 ItemStats 에셋, 주울 수 있는 대상(플레이어의 Health)은 TopDownBootstrap이 Init으로 넘겨 준다.
// 참고: github.com/villesepp/UnityGameJamTemplate @16aa09c, Assets/_TopDownStarter/Scripts/Gameplay/HealthPickup.cs와 Pickup.cs의 동작을 읽고 새로 지었다.
public class HealthPickup : MonoBehaviour
{
    ItemStats stats;
    Health picker;

    public event Action<HealthPickup> Collected;

    public void Init(ItemStats stats, Health picker)
    {
        this.stats = stats;
        this.picker = picker;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (stats == null || picker == null) return;
        if (other.attachedRigidbody == null || other.attachedRigidbody.gameObject != picker.gameObject) return;

        picker.Heal(stats.HealAmount);
        Collected?.Invoke(this);
        gameObject.SetActive(false);
    }
}
