// 원본: taha-heidaryfard/Game-Side-Mobile Assets/Scripts/Player/PlayerHealthManager.cs (MIT, Copyright (c) 2025 Taxtander)
// 원본 커밋 5ae801ef7176cc48e72f9df7b8d648fe05afdca4. 로직은 원본 그대로다. 바꾼 것은 이것뿐이다.
// - 숫자는 PlayerHealthSettings 값 에셋의 칸에서 읽는다.
// - 끄고 켜기를 다섯 번 적은 깜빡임은 같은 순서를 blinkCount번 도는 반복으로 적었다.
// - 맞음과 죽음을 C# event로 알린다(원본에는 없고, UI는 원본 PlayerVariables를 들여다보는 대신 이것을 구독한다).
// - Animator가 없으면 isHit 트리거를 쓰지 않는다. 죽을 때의 효과 프리팹이 비어 있으면 만들지 않는다.
// 원본에서 쓰지 않던 Waite 코루틴과 Health1 속성은 옮기지 않았다.
using System;
using System.Collections;
using UnityEngine;

public class PlayerHealthManager : MonoBehaviour
{
    // 맞을 때마다 남은 체력을 알린다.
    public event Action<int> Hit;
    // 체력이 0이 되어 사라지기 직전에 한 번 알린다.
    public event Action Died;

    public bool IsHit => isHit;
    public bool IsDead => isDead;
    public int Health => health;

    [Tooltip("체력 값 에셋. SideScrollBootstrap이 Init으로 넘기면 그것을 쓴다.")]
    [SerializeField] private PlayerHealthSettings settings;

    [Header("Prefab")]
    [SerializeField] private GameObject DieEffect;

    private Rigidbody2D rb;
    private Animator anim;

    private int health;
    private bool isHit;
    private bool isDead = false;
    private bool DontHit;

    private bool isWallJumping;
    private bool faceRight = true;

    // 씬 시작 스크립트가 값 에셋을 넘긴다. Start보다 먼저 불린다.
    public void Init(PlayerHealthSettings healthSettings)
    {
        settings = healthSettings;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        health = settings.health;
    }

    void Update()
    {
        HandlePlayerHealth();
    }

    private void HandlePlayerHealth()
    {
        isWallJumping = gameObject.GetComponent<PlayerMovement>().GetIsWallJumping();
        faceRight = gameObject.GetComponent<PlayerMovement>().GetFacingRight();

        if (health <= 0)
        {
            isDead = true;
            Died?.Invoke();

            if (DieEffect != null)
                Instantiate(DieEffect, transform.position, Quaternion.identity);

            Destroy(gameObject);
        }
    }

    // 함정이나 적이 플레이어에 닿으면 부른다.
    public void TakeHit()
    {
        if (isHit)
            return;
        if (DontHit)
            return;

        health -= 1;
        if (anim != null)
            anim.SetTrigger("isHit");

        isWallJumping = false;

        rb.linearVelocity = new Vector2(faceRight ? -settings.hitKnockbackSpeed : settings.hitKnockbackSpeed, rb.linearVelocity.y);

        StopAllCoroutines();
        StartCoroutine(Hiting());
        Hit?.Invoke(health);
    }

    private IEnumerator Hiting()
    {
        isHit = true;
        yield return new WaitForSeconds(settings.hitStunTime);
        isHit = false;

        StartCoroutine(HitingAnimation());
    }

    private IEnumerator HitingAnimation()
    {
        DontHit = true;

        var sprite = GetComponent<SpriteRenderer>();
        for (int i = 0; i < settings.blinkCount; i++)
        {
            sprite.enabled = false;
            yield return new WaitForSeconds(settings.blinkInterval);
            sprite.enabled = true;
            yield return new WaitForSeconds(settings.blinkInterval);
        }

        DontHit = false;
    }

    // 떨어지는 구역 같은 곳에서 바로 죽게 할 때 부른다(원본 dead).
    public void Kill()
    {
        health = 0;
    }

    public bool GetDontHit()
    {
        return DontHit;
    }

    public bool GetIsHit()
    {
        return isHit;
    }
}
