using UnityEngine;

// 플레이어 값을 담는 에셋의 본보기다. Project 창에서 Create > Game > Player Stats로 만든다.
// 값은 인스펙터에서 고친다. 컴포넌트는 이 에셋을 받아 읽기만 하고, 플레이 중에 코드로 바꾸지 않는다.
[CreateAssetMenu(menuName = "Game/Player Stats", fileName = "PlayerStats")]
public class PlayerStats : ScriptableObject
{
    [Tooltip("최대 체력")]
    [SerializeField, Min(1)] int maxHealth = 5;

    [Tooltip("이동 속도(초당 칸 수)")]
    [SerializeField, Min(0f)] float moveSpeed = 5f;

    // 읽기만 하도록 값은 속성으로만 내준다.
    public int MaxHealth => maxHealth;
    public float MoveSpeed => moveSpeed;
}
