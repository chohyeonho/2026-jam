using UnityEngine;

// 적 값을 담는 에셋이다. Project 창에서 Create > Game > Enemy Stats로 만든다.
// 값은 인스펙터에서 고친다. 컴포넌트는 이 에셋을 받아 읽기만 한다.
[CreateAssetMenu(menuName = "Game/Enemy Stats", fileName = "EnemyStats")]
public class EnemyStats : ScriptableObject
{
    // 출처: github.com/villesepp/UnityGameJamTemplate @16aa09c, Assets/_TopDownStarter/Prefabs/Gameplay/ChaserEnemy.prefab:185 (ChaserEnemy moveSpeed: 2)
    [Tooltip("플레이어에게 다가오는 속도(초당 칸 수)")]
    [SerializeField, Min(0f)] float moveSpeed = 2f;

    // 출처: 같은 저장소, ChaserEnemy.prefab:186 (stoppingDistance: 0.1)
    [Tooltip("플레이어와 이 거리(칸) 안이면 멈춘다")]
    [SerializeField, Min(0f)] float stoppingDistance = 0.1f;

    // 출처: 같은 저장소, ChaserEnemy.prefab:199 (DamageZone damageAmount: 1)
    [Tooltip("닿았을 때 한 번에 깎는 체력")]
    [SerializeField, Min(0)] int contactDamage = 1;

    // 출처: 같은 저장소, ChaserEnemy.prefab:200 (DamageZone damageCooldown: 1)
    [Tooltip("닿아 있는 동안 다시 깎기까지 기다리는 시간(초)")]
    [SerializeField, Min(0f)] float damageCooldown = 1f;

    public float MoveSpeed => moveSpeed;
    public float StoppingDistance => stoppingDistance;
    public int ContactDamage => contactDamage;
    public float DamageCooldown => damageCooldown;
}
