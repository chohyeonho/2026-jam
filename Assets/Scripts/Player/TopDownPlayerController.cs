// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Player/TopDownPlayerController.cs (MIT, Copyright (c) 2026 villesepp)
using UnityEngine;
using UnityEngine.InputSystem;

// Move 입력(TopDownControls.inputactions의 Player/Move)을 읽어 Rigidbody2D 속도로 옮긴다. 판이 Playing일 때만 움직인다.
// 원본과 다른 점: 빠르기를 TopDownMoveSettings 값 에셋에서 읽는다.
[RequireComponent(typeof(Rigidbody2D))]
public class TopDownPlayerController : MonoBehaviour
{
    [Header("값 에셋")]
    [Tooltip("빠르기를 담은 값 에셋. TopDownBootstrap이 Init으로 넘겨 주면 그것을 쓴다.")]
    [SerializeField] private TopDownMoveSettings settings;

    [Header("Input")]
    [SerializeField] private InputActionReference moveAction;

    private Rigidbody2D rb;
    private Vector2 moveInput;

    public void Init(TopDownMoveSettings playerSettings)
    {
        settings = playerSettings;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        if (moveAction != null)
        {
            moveAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (moveAction != null)
        {
            moveAction.action.Disable();
        }
    }

    private void Update()
    {
        ReadMovementInput();
    }

    private void FixedUpdate()
    {
        Move();
    }

    private void ReadMovementInput()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != GameState.Playing)
        {
            moveInput = Vector2.zero;
            return;
        }

        if (moveAction == null)
        {
            moveInput = Vector2.zero;
            return;
        }

        moveInput = moveAction.action.ReadValue<Vector2>();
    }

    private void Move()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != GameState.Playing)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = moveInput * settings.MoveSpeed;
    }
}
