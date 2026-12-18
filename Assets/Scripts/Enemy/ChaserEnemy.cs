using UnityEngine;

// 플레이어를 따라가고, 닿아 있는 동안 쿨다운마다 체력을 깎는 적이다.
// 값은 EnemyStats 에셋, 쫓을 대상(플레이어의 Health)과 판 상태는 TopDownBootstrap이 Init으로 넘겨 준다.
// 태그나 FindGameObjectWithTag로 대상을 찾지 않는다.
// 참고: github.com/villesepp/UnityGameJamTemplate @16aa09c, Assets/_TopDownStarter/Scripts/Gameplay/ChaserEnemy.cs:61-75(따라가기)와
// Scripts/Gameplay/DamageZone.cs:24-60(닿으면 바로, 그 뒤 쿨다운마다 피해)의 동작을 읽고 새로 지었다.
[RequireComponent(typeof(Rigidbody2D))]
public class ChaserEnemy : MonoBehaviour
{
    Rigidbody2D body;
    EnemyStats stats;
    Health target;
    GameSession session;
    bool touching;
    float nextHitTime;

    public void Init(EnemyStats stats, Health target, GameSession session)
    {
        this.stats = stats;
        this.target = target;
        this.session = session;
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (stats == null || target == null || session == null || !session.IsPlaying)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 toTarget = (Vector2)target.transform.position - body.position;
        body.linearVelocity = toTarget.magnitude <= stats.StoppingDistance
            ? Vector2.zero
            : toTarget.normalized * stats.MoveSpeed;
    }

    void Update()
    {
        if (!touching || stats == null || session == null || !session.IsPlaying) return;
        if (Time.time < nextHitTime) return;

        target.Damage(stats.ContactDamage);
        nextHitTime = Time.time + stats.DamageCooldown;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (IsTarget(other)) touching = true;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (IsTarget(other)) touching = false;
    }

    bool IsTarget(Collider2D other)
    {
        return target != null && other.attachedRigidbody != null && other.attachedRigidbody.gameObject == target.gameObject;
    }
}
