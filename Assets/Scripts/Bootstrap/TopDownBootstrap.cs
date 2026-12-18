// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Core/Bootstrapper.cs (MIT, Copyright (c) 2026 villesepp)
using UnityEngine;

// 탑다운 샘플 씬에 하나 둔다. 원본 Bootstrapper가 하던 일(Core 프리팹이 없으면 만들고, 씬이 시작할 판 상태를 정한다)에 더해,
// SceneBootstrap 본보기 꼴대로 부품마다 값 에셋을 Init으로 넘기고 서로의 event를 잇는다.
// 다른 스크립트의 Awake보다 먼저 돌도록 실행 순서를 앞당겨 둔다.
[DefaultExecutionOrder(-100)]
public class TopDownBootstrap : MonoBehaviour
{
    [Header("Core")]
    [Tooltip("GameManager, AudioManager, ScoreManager를 담은 Core 프리팹. 씬에 아직 GameManager가 없을 때만 만든다.")]
    [SerializeField] private GameObject corePrefab;

    [Header("Scene State")]
    [Tooltip("이 씬이 시작할 때의 판 상태.")]
    [SerializeField] private GameState sceneStartState = GameState.Playing;

    [Header("값 에셋")]
    [SerializeField] private TopDownMoveSettings playerSettings;
    [SerializeField] private ChaserSettings chaserSettings;
    [SerializeField] private PickupSettings pickupSettings;
    [SerializeField] private CoreSettings coreSettings;

    [Header("씬의 부품")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private TopDownPlayerController playerController;
    [SerializeField] private ChaserEnemy[] enemies;
    [SerializeField] private DamageZone[] damageZones;
    [SerializeField] private HealthPickup[] healthPickups;
    [SerializeField] private CoinPickup[] coinPickups;
    [SerializeField] private GameTimer timer;
    [SerializeField] private ScoreDisplay scoreDisplay;
    [SerializeField] private TimerDisplay timerDisplay;

    private void Awake()
    {
        // 원본 Bootstrapper.cs:11-30 그대로.
        if (GameManager.Instance == null)
        {
            if (corePrefab != null)
            {
                Instantiate(corePrefab);
                Debug.Log("Core prefab instantiated by Bootstrapper.");
            }
            else
            {
                Debug.LogWarning("Bootstrapper is missing a Core prefab reference.");
            }
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetState(sceneStartState);
        }

        // 부품마다 값 에셋을 넘겨 준다. 새 부품을 이을 때는 이 아래에 Init 한 줄을 더한다.
        playerHealth.Init(playerSettings.MaxHealth);
        playerController.Init(playerSettings);
        foreach (var enemy in enemies) enemy.Init(chaserSettings);
        foreach (var zone in damageZones) zone.Init(chaserSettings);
        foreach (var pickup in healthPickups) pickup.Init(pickupSettings);
        foreach (var coin in coinPickups) coin.Init(pickupSettings);
        timer.Init(coreSettings);
        scoreDisplay.Init(coreSettings);
        timerDisplay.Init(coreSettings);
    }
}
