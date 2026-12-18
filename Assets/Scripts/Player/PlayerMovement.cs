// 원본: taha-heidaryfard/Game-Side-Mobile Assets/Scripts/Player/PlayerMovement.cs (MIT, Copyright (c) 2025 Taxtander)
// 원본 커밋 5ae801ef7176cc48e72f9df7b8d648fe05afdca4. 로직은 원본 그대로다. 바꾼 것은 이것뿐이다.
// - 숫자는 PlayerMoveSettings 값 에셋의 칸에서 읽는다(인스펙터로 받거나 SideScrollBootstrap이 Init으로 넘긴다).
// - 입력은 PlayerKeyboardInput(새 Input System)에서 읽는다.
// - 점프, 벽 점프, 착지를 C# event로 알린다(원본에는 없고, UI는 원본 PlayerVariables를 들여다보는 대신 이것을 구독한다).
// - Animator가 없으면 애니메이션 값을 쓰지 않는다(그림 없는 임시 플레이어로도 돌게).
using System;
using System.Collections;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    // 땅에서 뛰든 공중에서 뛰든 점프할 때마다 남은 점프 수를 알린다.
    public event Action<int> Jumped;
    // 벽 점프할 때 알린다.
    public event Action WallJumped;
    // 공중에 있다가 땅에 닿을 때 알린다.
    public event Action Landed;

    public bool IsJumping => isJumping;
    public bool IsGrounded => isGrounded;
    public bool IsWall => isWall;
    public bool IsWallJumping => isWallJumping;
    public int RemainingJumps => remainingJumps;
    public int MaxJumpCount => settings.maxJumpCount;

    [Tooltip("이동 값 에셋. SideScrollBootstrap이 Init으로 넘기면 그것을 쓴다.")]
    [SerializeField] private PlayerMoveSettings settings;

    private Rigidbody2D rb;
    private Animator anim;
    private PlayerHealthManager healthManager;
    private readonly PlayerKeyboardInput input = new PlayerKeyboardInput();

    private int remainingJumps;

    private bool isJumping;
    private bool isGrounded;
    private bool isWall;
    private bool isWallJumping;

    private float coyoteTimeCounter;
    private float jumpBufferCounter;

    private float xInput;
    private bool faceRight = true;
    private float faceDir = 1;

    private bool isHit;
    private bool DontHit;

    private float xScale;

    // 씬 시작 스크립트가 값 에셋을 넘긴다. Start보다 먼저 불린다.
    public void Init(PlayerMoveSettings moveSettings)
    {
        settings = moveSettings;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        healthManager = GetComponent<PlayerHealthManager>();

        xScale = transform.localScale.x;

        remainingJumps = settings.maxJumpCount;
    }

    void Update()
    {
        isJumping = false;

        isHit = healthManager.GetIsHit();
        DontHit = healthManager.GetDontHit();

        xInput = input.ReadHorizontal();

        if (input.JumpPressedThisFrame())
        {
            jumpBufferCounter = settings.jumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        rb.linearDamping = isWall ? settings.wallLinearDamping : 0;

        if (isHit)
            return;

        HandleCollision();
        HandleMovement();
        HandleFlip();
        HandleJump();
        HandleAnimation();
    }

    private void HandleCollision()
    {
        bool wasGrounded = isGrounded;

        isGrounded = Physics2D.Raycast(transform.position, Vector2.down,
            settings.groundCheckDistance, settings.groundLayer);

        isWall = Physics2D.Raycast(transform.position, Vector2.right * faceDir,
            settings.wallCheckDistance, settings.groundLayer);

        if (!wasGrounded && isGrounded)
            Landed?.Invoke();

        if (isGrounded && !isJumping)
        {
            coyoteTimeCounter = settings.coyoteTime;
            remainingJumps = settings.maxJumpCount;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }
    }

    private void HandleJump()
    {
        if (!isGrounded && isWall && input.JumpPressedThisFrame())
        {
            if (faceRight)
            {
                faceRight = false;
                faceDir = -1;
                transform.localScale = new Vector2(-xScale, transform.localScale.y);
                rb.linearVelocity = new Vector2(-settings.wallJumpSideSpeed, settings.jumpForce);
            }
            else if (!faceRight)
            {
                faceRight = true;
                faceDir = 1;
                transform.localScale = new Vector2(xScale, transform.localScale.y);
                rb.linearVelocity = new Vector2(settings.wallJumpSideSpeed, settings.jumpForce);
            }

            // 원본 그대로: 이 컴포넌트의 코루틴만 멈추고, DontHit는 이 컴포넌트의 사본만 바꾼다.
            StopAllCoroutines();
            GetComponent<SpriteRenderer>().enabled = true;
            DontHit = false;
            StartCoroutine(WallJumping());

            remainingJumps = 0;
            jumpBufferCounter = 0;
            WallJumped?.Invoke();
            return;
        }

        if (jumpBufferCounter > 0 && (coyoteTimeCounter > 0 || remainingJumps > 0))
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, settings.jumpForce);
            isJumping = true;

            remainingJumps--;

            jumpBufferCounter = 0;
            if (anim != null)
                anim.SetInteger("remainingJumps", remainingJumps);
            Jumped?.Invoke(remainingJumps);
        }
    }

    private IEnumerator WallJumping()
    {
        isWallJumping = true;
        yield return new WaitForSeconds(settings.wallJumpLockTime);
        isWallJumping = false;
    }

    private void HandleAnimation()
    {
        if (anim == null)
            return;
        // 원본의 Animator 값 이름을 그대로 쓴다(xVelacity, yVelacity의 철자도 원본 그대로).
        anim.SetBool("isGrounded", isGrounded);
        anim.SetBool("isWall", isWall);
        anim.SetFloat("xVelacity", rb.linearVelocity.x);
        anim.SetFloat("yVelacity", rb.linearVelocity.y);
    }

    private void HandleFlip()
    {
        if (isWallJumping)
            return;
        if (xInput == -1)
        {
            faceRight = false;
            faceDir = -1;

            transform.localScale = new Vector3(-xScale, transform.localScale.y,
                transform.localScale.z);
        }
        else if (xInput == 1)
        {
            faceRight = true;
            faceDir = 1;

            transform.localScale = new Vector3(xScale, transform.localScale.y,
                transform.localScale.z);
        }
    }

    private void HandleMovement()
    {
        if (isWall)
            return;
        if (isWallJumping)
            return;
        if (isHit)
            return;

        rb.linearVelocity = new Vector2(xInput * settings.speed, rb.linearVelocity.y);
    }

    public bool GetIsWallJumping()
    {
        return isWallJumping;
    }

    public bool GetFacingRight()
    {
        return faceRight;
    }

    private void OnDrawGizmos()
    {
        if (settings == null)
            return;

        Gizmos.DrawLine(transform.position, new Vector2(transform.position.x,
            transform.position.y - settings.groundCheckDistance));

        Gizmos.DrawLine(transform.position, new Vector2(transform.position.x
            + (settings.wallCheckDistance * faceDir), transform.position.y));
    }
}
