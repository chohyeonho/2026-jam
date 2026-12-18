// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Gameplay/ChaserEnemy.cs (MIT, Copyright (c) 2026 villesepp)
using UnityEngine;

// 태그로 찾은 대상(플레이어)을 향해 곧게 쫓는다. 판이 Playing일 때만 움직인다.
// 원본과 다른 점: 속도와 멈춤 거리를 ChaserSettings 값 에셋에서 읽는다.
[RequireComponent(typeof(Rigidbody2D))]
public class ChaserEnemy : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private string targetTag = "Player";

    [Header("값 에셋")]
    [Tooltip("속도와 멈춤 거리를 담은 값 에셋. TopDownBootstrap이 Init으로 넘겨 주면 그것을 쓴다.")]
    [SerializeField] private ChaserSettings settings;

    private Rigidbody2D rb;

    public void Init(ChaserSettings chaserSettings)
    {
        settings = chaserSettings;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        if (target == null)
        {
            GameObject targetObject = GameObject.FindGameObjectWithTag(targetTag);

            if (targetObject != null)
            {
                target = targetObject.transform;
            }
            else
            {
                Debug.LogWarning($"{gameObject.name} could not find target with tag {targetTag}.");
            }
        }
    }

    private void FixedUpdate()
    {
        if (!CanMove())
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        MoveTowardTarget();
    }

    private bool CanMove()
    {
        if (target == null || settings == null)
            return false;

        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != GameState.Playing)
            return false;

        return true;
    }

    private void MoveTowardTarget()
    {
        Vector2 currentPosition = rb.position;
        Vector2 targetPosition = target.position;

        Vector2 direction = targetPosition - currentPosition;

        if (direction.magnitude <= settings.StoppingDistance)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = direction.normalized * settings.MoveSpeed;
    }
}
