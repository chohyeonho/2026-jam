using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BeforeJam.Samples.ChickxelHero
{
    /// <summary>
    /// 칙셀 규격 샘플 JamHero의 옆보기 조작. 루트의 Rigidbody2D를 움직이고,
    /// 자식 Visual의 SpriteRenderer.flipX와 Animator 파라미터(IsMoving, Grounded, Attack)를 맞춘다.
    /// 키보드 입력은 Inspector의 InputAction 셋으로, 봇 입력은 SetBotInput으로 같은 길에 넣는다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class ChickxelHeroController : MonoBehaviour
    {
        static readonly int IsMovingId = Animator.StringToHash("IsMoving");
        static readonly int GroundedId = Animator.StringToHash("Grounded");
        static readonly int AttackId = Animator.StringToHash("Attack");

        [Header("Input")]
        [SerializeField] InputAction move = new InputAction("Move", InputActionType.Value, expectedControlType: "Axis");
        [SerializeField] InputAction jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
        [SerializeField] InputAction attack = new InputAction("Attack", InputActionType.Button, "<Keyboard>/j");

        [Header("Movement")]
        [SerializeField] float moveSpeed = 4f;
        [SerializeField] float jumpSpeed = 10f;
        [SerializeField] LayerMask groundLayers = 1;
        [SerializeField] Vector2 groundCheckSize = new Vector2(0.4f, 0.1f);

        [Header("Attack")]
        [Tooltip("공격을 누른 뒤 타격 장(attack_2)이 나오기까지 초")]
        [SerializeField] float hitDelay = 0.2f;
        [SerializeField] float attackCooldown = 0.5f;
        [SerializeField] float attackRange = 1.0f;

        [Header("Parts")]
        [SerializeField] SpriteRenderer visual;
        [SerializeField] Animator animator;

        Rigidbody2D body;
        readonly List<Collider2D> hits = new List<Collider2D>();
        float moveInput;
        bool jumpQueued;
        bool attackQueued;
        bool botActive;
        float botMove;
        float nextAttackTime;

        public bool Grounded { get; private set; }
        public bool FacingLeft { get; private set; }
        public int AttackCount { get; private set; }

        void Reset() { ResetInputDefaults(); }

        /// <summary>Move: A/D 1D Axis, Jump: Space, Attack: J.</summary>
        public void ResetInputDefaults()
        {
            move = new InputAction("Move", InputActionType.Value, expectedControlType: "Axis");
            move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            attack = new InputAction("Attack", InputActionType.Button, "<Keyboard>/j");
        }

        public void SetParts(SpriteRenderer spriteRenderer, Animator anim)
        {
            visual = spriteRenderer;
            animator = anim;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        void OnEnable()
        {
            move.Enable();
            jump.Enable();
            attack.Enable();
        }

        void OnDisable()
        {
            move.Disable();
            jump.Disable();
            attack.Disable();
        }

        /// <summary>
        /// 봇이 키보드와 같은 입력을 넣는다. moveAxis는 -1..1, pressJump와 pressAttack은 이번에 한 번 누름.
        /// 한 번 부르면 ClearBotInput까지 키보드 대신 이 값을 쓴다.
        /// </summary>
        public void SetBotInput(float moveAxis, bool pressJump, bool pressAttack)
        {
            botActive = true;
            botMove = Mathf.Clamp(moveAxis, -1f, 1f);
            if (pressJump) jumpQueued = true;
            if (pressAttack) attackQueued = true;
        }

        public void ClearBotInput()
        {
            botActive = false;
            botMove = 0f;
        }

        void Update()
        {
            if (botActive)
            {
                moveInput = botMove;
            }
            else
            {
                moveInput = Mathf.Clamp(move.ReadValue<float>(), -1f, 1f);
                if (jump.WasPressedThisFrame()) jumpQueued = true;
                if (attack.WasPressedThisFrame()) attackQueued = true;
            }

            if (moveInput > 0.01f) FacingLeft = false;
            else if (moveInput < -0.01f) FacingLeft = true;

            if (attackQueued)
            {
                attackQueued = false;
                if (Grounded && Time.time >= nextAttackTime) StartAttack();
            }

            if (visual != null) visual.flipX = FacingLeft;
            if (animator != null)
            {
                animator.SetBool(IsMovingId, Mathf.Abs(body.linearVelocity.x) > 0.1f);
                animator.SetBool(GroundedId, Grounded);
            }
        }

        void FixedUpdate()
        {
            Grounded = CheckGround();
            var v = body.linearVelocity;
            v.x = moveInput * moveSpeed;
            if (jumpQueued)
            {
                jumpQueued = false;
                if (Grounded)
                {
                    v.y = jumpSpeed;
                    Grounded = false;
                }
            }
            body.linearVelocity = v;
        }

        bool CheckGround()
        {
            if (body.linearVelocity.y > 0.1f) return false;
            var center = (Vector2)transform.position + Vector2.down * (groundCheckSize.y * 0.5f - 0.02f);
            var filter = new ContactFilter2D();
            filter.SetLayerMask(groundLayers);
            filter.useTriggers = false;
            hits.Clear();
            Physics2D.OverlapBox(center, groundCheckSize, 0f, filter, hits);
            foreach (var h in hits)
            {
                if (h != null && h.attachedRigidbody != body) return true;
            }
            return false;
        }

        void StartAttack()
        {
            nextAttackTime = Time.time + attackCooldown;
            AttackCount++;
            if (animator != null) animator.SetTrigger(AttackId);
            StartCoroutine(StrikeAfterDelay(FacingLeft ? -1f : 1f));
        }

        IEnumerator StrikeAfterDelay(float facing)
        {
            yield return new WaitForSeconds(hitDelay);
            ChickxelTarget.Strike(transform.position, facing, attackRange);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            var center = transform.position + Vector3.down * (groundCheckSize.y * 0.5f - 0.02f);
            Gizmos.DrawWireCube(center, groundCheckSize);
        }
    }
}
