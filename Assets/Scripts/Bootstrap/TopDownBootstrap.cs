using UnityEngine;

// 탑다운 샘플 씬에 하나 둔다. 게임이 시작될 때 판 상태(GameSession)를 만들고, 부품마다 쓸 것을 Init으로 넘기고, 서로의 event를 잇는다.
// 부품끼리는 FindObjectOfType이나 싱글턴으로 서로를 찾지 않는다. 다른 스크립트의 Awake보다 먼저 돌도록 실행 순서를 앞당겨 둔다.
// 이기는 규칙(씬의 아이템을 모두 주우면 승리)은 우리 샘플이 정한 것이다. 지는 규칙(체력 0, 시간 0)은 원본
// github.com/villesepp/UnityGameJamTemplate @16aa09c의 PlayerDeathHandler와 GameTimer.cs:87-90을 따른다.
[DefaultExecutionOrder(-100)]
public class TopDownBootstrap : MonoBehaviour
{
    [Header("값 에셋")]
    [SerializeField] GameRules rules;
    [SerializeField] PlayerStats playerStats;
    [SerializeField] EnemyStats enemyStats;
    [SerializeField] ItemStats itemStats;

    [Header("씬의 부품")]
    [SerializeField] PlayerMover player;
    [SerializeField] Health playerHealth;
    [SerializeField] ChaserEnemy[] enemies;
    [SerializeField] HealthPickup[] items;
    [SerializeField] GameTimer timer;
    [SerializeField] HudView hud;

    GameSession session;
    int itemsLeft;

    void Awake()
    {
        // 씬에 붙지 않는 부품(일반 C# 클래스)은 여기서 만든다.
        session = new GameSession();

        // 부품마다 쓸 것을 넘겨 준다. 새 부품을 이을 때는 이 아래에 Init 한 줄을 더한다.
        playerHealth.Init(playerStats.MaxHealth);
        player.Init(playerStats, session);
        foreach (var enemy in enemies) enemy.Init(enemyStats, playerHealth, session);
        foreach (var item in items)
        {
            item.Init(itemStats, playerHealth);
            item.Collected += OnItemCollected;
        }
        itemsLeft = items.Length;
        timer.Init(rules.StartTime, session);
        hud.Init(playerHealth, timer, session);

        // 승패를 잇는다.
        playerHealth.Died += session.Lose;
        timer.Finished += OnTimeUp;
    }

    void OnItemCollected(HealthPickup item)
    {
        item.Collected -= OnItemCollected;
        itemsLeft--;
        if (itemsLeft <= 0) session.Win();
    }

    void OnTimeUp()
    {
        if (rules.LoseWhenTimeRunsOut) session.Lose();
    }
}
