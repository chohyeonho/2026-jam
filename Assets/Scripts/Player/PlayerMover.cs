using System;
using UnityEngine;

// 달리기, 점프(코요테 타임, 점프 버퍼, 2단 점프), 벽 점프.
// 동작은 원본 Game-Side-Mobile Assets/Scripts/Player/PlayerMovement.cs(커밋 5ae801e)의 Update:87-115, HandleCollision:118-135,
// HandleJump:137-176, HandleFlip:200-221, HandleMovement:223-233을 따라 새로 짰다. 값은 PlayerMoveStats에 있다.
// UI를 직접 부르지 않고 event로 알린다.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerInputReader))]
public class PlayerMover : MonoBehaviour
{
    [SerializeField] PlayerMoveStats stats;

    public event Action Jumped;
    public event Action WallJumped;
    public event Action Landed;

    public PlayerMoveStats Stats => stats;
    public bool IsGrounded { get; private set; }
    public bool IsOnWall { get; private set; }
    public bool FacingRight => faceDir > 0f;
    public int RemainingJumps => jumpsLeft;

    Rigidbody2D body;
    PlayerInputReader input;
    Collider2D self;
    SpriteRenderer sprite;
    float coyoteCounter;
    float bufferCounter;
    float wallLockCounter;
    int jumpsLeft;
    float faceDir = 1f;
    readonly RaycastHit2D[] hits = new RaycastHit2D[8];

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        input = GetComponent<PlayerInputReader>();
        self = GetComponent<Collider2D>();
        sprite = GetComponent<SpriteRenderer>();
        body.gravityScale = stats.gravityScale;
        jumpsLeft = stats.maxJumpCount;
    }

    void Update()
    {
        // 원본 PlayerMovement.cs:96-103: 누른 순간 버퍼를 채우고, 아니면 줄인다.
        if (input.JumpPressed) bufferCounter = stats.jumpBufferTime;
        else bufferCounter -= Time.deltaTime;

        // 원본 :105: 벽에 붙으면 감속.
        body.linearDamping = IsOnWall ? stats.wallSlideDamping : 0f;

        if (wallLockCounter > 0f) wallLockCounter -= Time.deltaTime;

        CheckCollision();
        Move();
        Flip();
        Jump();
    }

    // 되살릴 때 쓴다.
    public void Teleport(Vector2 position)
    {
        transform.position = position;
        body.linearVelocity = Vector2.zero;
        wallLockCounter = 0f;
    }

    void CheckCollision()
    {
        bool wasGrounded = IsGrounded;
        IsGrounded = Cast(Vector2.down, stats.groundCheckDistance);
        IsOnWall = Cast(new Vector2(faceDir, 0f), stats.wallCheckDistance);

        // 원본 :126-134: 땅에 있으면 코요테와 점프 수를 채우고, 아니면 코요테를 줄인다.
        if (IsGrounded)
        {
            coyoteCounter = stats.coyoteTime;
            jumpsLeft = stats.maxJumpCount;
            if (!wasGrounded) Landed?.Invoke();
        }
        else
        {
            coyoteCounter -= Time.deltaTime;
        }
    }

    void Move()
    {
        // 원본 :225-232: 벽에 붙었거나 벽 점프 직후에는 좌우 속도를 건드리지 않는다.
        if (IsOnWall || wallLockCounter > 0f) return;
        body.linearVelocity = new Vector2(input.Horizontal * stats.moveSpeed, body.linearVelocity.y);
    }

    void Flip()
    {
        // 원본 :202-220
        if (wallLockCounter > 0f) return;
        if (input.Horizontal < 0f) faceDir = -1f;
        else if (input.Horizontal > 0f) faceDir = 1f;
        if (sprite != null) sprite.flipX = faceDir < 0f;
    }

    void Jump()
    {
        // 원본 :139-164: 공중에서 벽에 붙어 점프를 누르면 벽 반대쪽으로 튄다.
        if (!IsGrounded && IsOnWall && input.JumpPressed)
        {
            faceDir = -faceDir;
            if (sprite != null) sprite.flipX = faceDir < 0f;
            body.linearVelocity = new Vector2(faceDir * stats.wallJumpHorizontal, stats.jumpVelocity);
            wallLockCounter = stats.wallJumpLockTime;
            jumpsLeft = 0;
            bufferCounter = 0f;
            WallJumped?.Invoke();
            return;
        }

        // 원본 :166-175: 버퍼가 남았고 코요테가 남았거나 점프 수가 남으면 뛴다.
        if (bufferCounter > 0f && (coyoteCounter > 0f || jumpsLeft > 0))
        {
            body.linearVelocity = new Vector2(body.linearVelocity.x, stats.jumpVelocity);
            jumpsLeft--;
            bufferCounter = 0f;
            Jumped?.Invoke();
        }
    }

    bool Cast(Vector2 direction, float distance)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(stats.groundLayers);
        int count = Physics2D.Raycast(transform.position, direction, filter, hits, distance);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].collider != self) return true;
        }
        return false;
    }
}
