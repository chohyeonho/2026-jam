// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Gameplay/DamageZone.cs (MIT, Copyright (c) 2026 villesepp)
using System.Collections.Generic;
using UnityEngine;

// 트리거에 들어온 플레이어의 Health에 피해를 주고, 머무는 동안 쿨다운마다 거듭 준다. 원본은 ChaserEnemy 프리팹에 붙어 닿으면 피해를 낸다.
// 원본과 다른 점: 피해량, 쿨다운, 두 스위치를 ChaserSettings 값 에셋에서 읽는다.
[RequireComponent(typeof(Collider2D))]
public class DamageZone : MonoBehaviour
{
    [Header("값 에셋")]
    [Tooltip("피해량과 쿨다운을 담은 값 에셋. TopDownBootstrap이 Init으로 넘겨 주면 그것을 쓴다.")]
    [SerializeField] private ChaserSettings settings;

    [Header("Audio")]
    [SerializeField] private AudioClip damageSound;

    private readonly Dictionary<Health, float> targetsInZone = new();

    public void Init(ChaserSettings chaserSettings)
    {
        settings = chaserSettings;
    }

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    private void Update()
    {
        if (!settings.DamageRepeatedly)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != GameState.Playing)
            return;

        List<Health> targets = new List<Health>(targetsInZone.Keys);

        foreach (Health health in targets)
        {
            if (health == null || health.IsDead)
            {
                targetsInZone.Remove(health);
                continue;
            }

            if (Time.time >= targetsInZone[health])
            {
                DamageTarget(health);
                targetsInZone[health] = Time.time + settings.DamageCooldown;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        Health health = other.GetComponent<Health>();

        if (health == null)
            return;

        if (!targetsInZone.ContainsKey(health))
        {
            targetsInZone.Add(health, Time.time + settings.DamageCooldown);
        }

        if (settings.DamageImmediatelyOnEnter)
        {
            DamageTarget(health);

            if (settings.DamageRepeatedly)
            {
                targetsInZone[health] = Time.time + settings.DamageCooldown;
            }
        }

        if (!settings.DamageRepeatedly)
        {
            targetsInZone.Remove(health);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        Health health = other.GetComponent<Health>();

        if (health != null && targetsInZone.ContainsKey(health))
        {
            targetsInZone.Remove(health);
        }
    }

    private void DamageTarget(Health health)
    {
        health.TakeDamage(settings.DamageAmount);

        if (AudioManager.Instance != null && damageSound != null)
        {
            AudioManager.Instance.PlaySFX(damageSound);
        }

        Debug.Log($"{gameObject.name} damaged {health.gameObject.name}.");
    }
}
