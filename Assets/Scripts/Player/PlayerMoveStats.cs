using UnityEngine;

// 횡스크롤 플레이어의 이동 값. 값은 모두 원본 그대로다.
// 원본: https://github.com/taha-heidaryfard/Game-Side-Mobile (MIT, Copyright (c) 2025 Taxtander), 커밋 5ae801ef7176cc48e72f9df7b8d648fe05afdca4.
// 프리팹에 직렬화된 값이 코드 기본값을 덮으면 프리팹 값이 원본 값이다.
[CreateAssetMenu(menuName = "Player/Player Move Stats", fileName = "PlayerMoveStats")]
public class PlayerMoveStats : ScriptableObject
{
    // 출처: Game-Side-Mobile, Assets/Game Objects/Player/Virtual Guy/Player.prefab:139 (Speed: 10). 코드 기본값 Assets/Scripts/Player/PlayerMovement.cs:43의 6을 덮는다.
    [Tooltip("좌우 이동 속도(유닛/초). 입력을 놓으면 바로 멈춘다.")]
    public float moveSpeed = 10f;

    // 출처: Game-Side-Mobile, Player.prefab:140 (Jump: 14). 코드 기본값 PlayerMovement.cs:44의 12를 덮는다.
    [Tooltip("점프할 때 위로 주는 속도(유닛/초). 벽 점프의 위 속도도 이 값이다.")]
    public float jumpVelocity = 14f;

    // 출처: Game-Side-Mobile, Player.prefab:141, PlayerMovement.cs:45 (maxJumpCount = 2).
    [Tooltip("땅에 닿지 않고 할 수 있는 점프 수. 2면 2단 점프.")]
    public int maxJumpCount = 2;

    // 출처: Game-Side-Mobile, Player.prefab:148, PlayerMovement.cs:54 (coyoteTime = 0.15f).
    [Tooltip("발판 끝을 떠난 뒤에도 점프가 되는 시간(초). 코요테 타임.")]
    public float coyoteTime = 0.15f;

    // 출처: Game-Side-Mobile, Player.prefab:149, PlayerMovement.cs:55 (jumpBufferTime = 0.2f).
    [Tooltip("땅에 닿기 전에 누른 점프를 기억해 두는 시간(초). 점프 버퍼.")]
    public float jumpBufferTime = 0.2f;

    // 출처: Game-Side-Mobile, PlayerMovement.cs:146, 153 (new Vector2(-6f, Jump), new Vector2(6f, Jump)).
    [Tooltip("벽 점프할 때 벽 반대쪽으로 주는 속도(유닛/초).")]
    public float wallJumpHorizontal = 6f;

    // 출처: Game-Side-Mobile, PlayerMovement.cs:187 (WaitForSeconds(0.7f)).
    [Tooltip("벽 점프 뒤 좌우 입력과 방향 바꾸기를 막는 시간(초).")]
    public float wallJumpLockTime = 0.7f;

    // 출처: Game-Side-Mobile, PlayerMovement.cs:105 (rb.linearDamping = isWall ? 8 : 0).
    [Tooltip("벽에 붙어 있을 때 Rigidbody2D에 주는 감속(linearDamping). 클수록 천천히 미끄러진다.")]
    public float wallSlideDamping = 8f;

    // 출처: Game-Side-Mobile, Player.prefab:115 (m_GravityScale: 3).
    [Tooltip("Rigidbody2D의 중력 배수.")]
    public float gravityScale = 3f;

    // 출처: Game-Side-Mobile, Player.prefab:143 (GroundCheckDistance: 1.32). 몸 가운데에서 아래로 쏘는 거리다.
    [Tooltip("몸 가운데에서 아래로 땅을 찾는 거리(유닛). 몸 높이의 반보다 조금 길어야 한다.")]
    public float groundCheckDistance = 1.32f;

    // 출처: Game-Side-Mobile, Player.prefab:144 (WallCheckDistance: 0.65).
    [Tooltip("몸 가운데에서 보는 쪽으로 벽을 찾는 거리(유닛). 몸 너비의 반보다 조금 길어야 한다.")]
    public float wallCheckDistance = 0.65f;

    // 원본 Player.prefab:145-147은 Ground 층(m_Bits: 8)만 본다. 우리 샘플은 층을 새로 만들지 않아 모든 층을 보고, 자기 콜라이더는 PlayerMover가 건너뛴다.
    [Tooltip("땅과 벽으로 치는 층.")]
    public LayerMask groundLayers = ~0;
}
