// 원본: taha-heidaryfard/Game-Side-Mobile Assets/Scripts/Player/PlayerMovement.cs (MIT, Copyright (c) 2025 Taxtander)
// 원본 PlayerMovement 안의 숫자를 칸으로 뺀 값 에셋이다. 기본값은 원본 Player.prefab에 직렬화된 값(코드 기본값을 덮는 값)이고,
// 프리팹에 없던 숫자는 코드 안의 값이다. 원본 커밋 5ae801ef7176cc48e72f9df7b8d648fe05afdca4.
// Project 창에서 Create > Game > Player > Move Settings로 만든다.
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerMoveSettings", menuName = "Game/Player/Move Settings")]
public class PlayerMoveSettings : ScriptableObject
{
    [Header("Movement")]
    // 원본 PlayerMovement.cs:43 (코드 6), Player.prefab:139 (10)
    [Tooltip("좌우로 달리는 속도(초당 유닛). 원본 Player.prefab 값 10, 코드 기본값 6.")]
    public float speed = 10f;

    // 원본 PlayerMovement.cs:44 (코드 12), Player.prefab:140 (14)
    [Tooltip("점프할 때 넣는 위쪽 속도. 벽 점프의 위쪽 속도도 이 값이다. 원본 Player.prefab 값 14, 코드 기본값 12.")]
    public float jumpForce = 14f;

    // 원본 PlayerMovement.cs:45, Player.prefab:141
    [Tooltip("땅에 닿은 뒤 다시 땅에 닿을 때까지 뛸 수 있는 횟수. 2면 2단 점프.")]
    public int maxJumpCount = 2;

    [Header("Collision")]
    // 원본 PlayerMovement.cs:49 (코드 0), Player.prefab:143 (1.32)
    [Tooltip("몸 중심에서 아래로 땅을 찾는 광선 길이.")]
    public float groundCheckDistance = 1.32f;

    // 원본 PlayerMovement.cs:50 (코드 0), Player.prefab:144 (0.65)
    [Tooltip("몸 중심에서 바라보는 쪽으로 벽을 찾는 광선 길이.")]
    public float wallCheckDistance = 0.65f;

    // 원본 PlayerMovement.cs:51, Player.prefab:145-147 (m_Bits 8, 곧 레이어 3)
    [Tooltip("땅과 벽으로 치는 레이어. 원본은 레이어 3 하나(m_Bits 8).")]
    public LayerMask groundLayer = 8;

    [Header("Jump Settings")]
    // 원본 PlayerMovement.cs:54, Player.prefab:148
    [Tooltip("코요테 타임: 땅을 벗어난 뒤에도 점프를 받아 주는 시간(초).")]
    public float coyoteTime = 0.15f;

    // 원본 PlayerMovement.cs:55, Player.prefab:149
    [Tooltip("점프 버퍼: 땅에 닿기 전에 누른 점프를 기억해 두는 시간(초).")]
    public float jumpBufferTime = 0.2f;

    [Header("Wall")]
    // 원본 PlayerMovement.cs:105 (rb.linearDamping = isWall ? 8 : 0)
    [Tooltip("벽에 붙어 있을 때 Rigidbody2D의 linearDamping. 클수록 벽에서 천천히 미끄러진다. 벽이 아닐 때는 0.")]
    public float wallLinearDamping = 8f;

    // 원본 PlayerMovement.cs:146, 153 (-6f, 6f)
    [Tooltip("벽 점프 때 벽 반대쪽으로 넣는 옆 속도.")]
    public float wallJumpSideSpeed = 6f;

    // 원본 PlayerMovement.cs:187 (WaitForSeconds(0.7f))
    [Tooltip("벽 점프 뒤 입력으로 달리기와 방향 바꾸기를 막는 시간(초).")]
    public float wallJumpLockTime = 0.7f;
}
