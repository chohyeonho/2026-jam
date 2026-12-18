using UnityEngine;

// 적 갈래의 값(ChaserEnemy와 DamageZone이 읽는다). 숫자는 모두 원본 villesepp/UnityGameJamTemplate @16aa09c에 직렬화된 값 그대로다.
[CreateAssetMenu(menuName = "Settings/Chaser Settings", fileName = "ChaserSettings")]
public class ChaserSettings : ScriptableObject
{
    // 원본 Assets/_TopDownStarter/Prefabs/Gameplay/ChaserEnemy.prefab:185 (코드 기본값 Scripts/Gameplay/ChaserEnemy.cs:11도 2)
    [Tooltip("적이 쫓는 빠르기(초당 유닛). 원본 2.")]
    [SerializeField] private float moveSpeed = 2f;

    // 원본 Assets/_TopDownStarter/Prefabs/Gameplay/ChaserEnemy.prefab:186 (코드 기본값 Scripts/Gameplay/ChaserEnemy.cs:12도 0.1)
    [Tooltip("대상과 이만큼 가까우면 멈춘다(유닛). 원본 0.1.")]
    [SerializeField] private float stoppingDistance = 0.1f;

    // 원본 Assets/_TopDownStarter/Prefabs/Gameplay/ChaserEnemy.prefab:199 (코드 기본값 Scripts/Gameplay/DamageZone.cs:8도 1)
    [Tooltip("플레이어가 닿으면 주는 피해. 원본 1.")]
    [SerializeField] private int damageAmount = 1;

    // 원본 Assets/_TopDownStarter/Prefabs/Gameplay/ChaserEnemy.prefab:200 (코드 기본값 Scripts/Gameplay/DamageZone.cs:9도 1)
    [Tooltip("닿아 있는 동안 다시 피해를 주기까지 기다리는 초. 원본 1.")]
    [SerializeField] private float damageCooldown = 1f;

    // 원본 Assets/_TopDownStarter/Prefabs/Gameplay/ChaserEnemy.prefab:201 (코드 기본값 Scripts/Gameplay/DamageZone.cs:10도 켬)
    [Tooltip("닿아 있는 동안 쿨다운마다 거듭 피해를 줄지. 원본 켬.")]
    [SerializeField] private bool damageRepeatedly = true;

    // 원본 Assets/_TopDownStarter/Prefabs/Gameplay/ChaserEnemy.prefab:202 (코드 기본값 Scripts/Gameplay/DamageZone.cs:11도 켬)
    [Tooltip("닿는 순간 바로 피해를 줄지. 원본 켬.")]
    [SerializeField] private bool damageImmediatelyOnEnter = true;

    public float MoveSpeed => moveSpeed;
    public float StoppingDistance => stoppingDistance;
    public int DamageAmount => damageAmount;
    public float DamageCooldown => damageCooldown;
    public bool DamageRepeatedly => damageRepeatedly;
    public bool DamageImmediatelyOnEnter => damageImmediatelyOnEnter;
}
