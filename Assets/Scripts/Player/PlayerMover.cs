using UnityEngine;
using UnityEngine.InputSystem;

// 플레이어를 여덟 방향으로 움직인다. 입력은 저장소의 Assets/InputSystem_Actions의 Player/Move를 쓴다.
// 값은 PlayerStats 에셋, 판 상태는 GameSession으로 TopDownBootstrap이 Init으로 넘겨 준다.
// 참고: github.com/villesepp/UnityGameJamTemplate @16aa09c, Assets/_TopDownStarter/Scripts/Player/TopDownPlayerController.cs:37-75의 동작(입력은 Update, 속도는 FixedUpdate)을 읽고 새로 지었다.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMover : MonoBehaviour
{
    [Tooltip("이동 입력. Assets/InputSystem_Actions의 Player/Move를 넣는다")]
    [SerializeField] InputActionReference move;

    Rigidbody2D body;
    PlayerStats stats;
    GameSession session;
    Vector2 input;

    public void Init(PlayerStats stats, GameSession session)
    {
        this.stats = stats;
        this.session = session;
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    void OnEnable()
    {
        if (move != null) move.action.Enable();
    }

    void OnDisable()
    {
        if (move != null) move.action.Disable();
    }

    void Update()
    {
        bool canMove = move != null && session != null && session.IsPlaying;
        input = canMove ? move.action.ReadValue<Vector2>() : Vector2.zero;
    }

    void FixedUpdate()
    {
        body.linearVelocity = stats == null ? Vector2.zero : input * stats.MoveSpeed;
    }
}
