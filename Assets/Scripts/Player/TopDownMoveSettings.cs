using UnityEngine;

// 플레이어 갈래의 값. 숫자는 모두 원본 villesepp/UnityGameJamTemplate @16aa09c에 직렬화된 값 그대로다.
[CreateAssetMenu(menuName = "Settings/Top Down Move Settings", fileName = "TopDownMoveSettings")]
public class TopDownMoveSettings : ScriptableObject
{
    // 원본 Assets/_TopDownStarter/Prefabs/Player/Player.prefab:218 (코드 기본값 Scripts/Player/TopDownPlayerController.cs:8도 5)
    [Tooltip("플레이어가 움직이는 빠르기(초당 유닛). 원본 5.")]
    [SerializeField] private float moveSpeed = 5f;

    // 원본 Assets/_TopDownStarter/Prefabs/Player/Player.prefab:232 (코드 기본값 Scripts/Gameplay/Health.cs:7도 3)
    [Tooltip("플레이어의 최대 체력. 원본 3.")]
    [SerializeField] private int maxHealth = 3;

    public float MoveSpeed => moveSpeed;
    public int MaxHealth => maxHealth;
}
