using UnityEngine;

// 플레이어 값을 담는 에셋이다. Project 창에서 Create > Game > Player Stats로 만든다.
// 값은 인스펙터에서 고친다. 컴포넌트는 이 에셋을 받아 읽기만 하고, 플레이 중에 코드로 바꾸지 않는다.
[CreateAssetMenu(menuName = "Game/Player Stats", fileName = "PlayerStats")]
public class PlayerStats : ScriptableObject
{
    // 출처: github.com/villesepp/UnityGameJamTemplate @16aa09c, Assets/_TopDownStarter/Prefabs/Player/Player.prefab:232 (Health maxHealth: 3)
    [Tooltip("최대 체력")]
    [SerializeField, Min(1)] int maxHealth = 3;

    // 출처: 같은 저장소, Assets/_TopDownStarter/Prefabs/Player/Player.prefab:218 (TopDownPlayerController moveSpeed: 5), 코드 기본값 Scripts/Player/TopDownPlayerController.cs:8
    [Tooltip("이동 속도(초당 칸 수). 여덟 방향 모두 이 빠르기로 움직인다")]
    [SerializeField, Min(0f)] float moveSpeed = 5f;

    // 읽기만 하도록 값은 속성으로만 내준다.
    public int MaxHealth => maxHealth;
    public float MoveSpeed => moveSpeed;
}
